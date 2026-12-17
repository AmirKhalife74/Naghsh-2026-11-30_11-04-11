using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using NUnit.Framework;
namespace Naghsh.Tests
{
    public sealed class OpticalDomainTests
    {
        private static readonly OpticalMaterialDefinition[] Materials={new OpticalMaterialDefinition("opaque"),new OpticalMaterialDefinition("mirror",OpticalMaterialKind.Mirror,reflectivity:.8f),new OpticalMaterialDefinition("red",OpticalMaterialKind.Transmissive,new OpticalColor(1,0,0),.5f),new OpticalMaterialDefinition("clear",OpticalMaterialKind.Transmissive)};
        private static LevelDefinition Level(OpticalDefinition optics,EntityDefinition[] entities=null,RuleDefinition[] rules=null)=>new LevelDefinition("optics",1,1,"Optics",entities??Array.Empty<EntityDefinition>(),new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),rules:rules,optics:optics);
        private static GameSession Open(OpticalDefinition optics,EntityDefinition[] entities=null,RuleDefinition[] rules=null)
        {var s=new GameSession();s.Initialize();s.Load(Level(optics,entities,rules));s.Start();return s;}
        private static OpticalDefinition Beam(OpticalSurfaceDefinition[] surfaces=null,OpticalMaterialDefinition[] materials=null,int bounces=4,float receiverX=200,float receiverY=0)=>new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam,x:-200,range:1000)},surfaces,materials??Materials,new[]{new LightReceiverDefinition("receiver",receiverX,receiverY,minimumIntensity:.1f)},maximumReflections:bounces);
        [TestCase(0,1,-1,0)] [TestCase(1,0,0,-1)]
        public void ReflectionUsesNormalizedVectors(double x,double y,double rx,double ry)
        {var r=OpticalGeometry.Reflect(new OpticalVector(x,y),new OpticalVector(1,1));Assert.That(r.X,Is.EqualTo(rx).Within(1e-9));Assert.That(r.Y,Is.EqualTo(ry).Within(1e-9));}
        [Test]public void RaySegmentsHandleParallelGrazingAndSurfaceOrigin()
        {Assert.IsTrue(OpticalGeometry.Segment(new OpticalVector(0,-10),new OpticalVector(0,1),new OpticalVector(-10,0),new OpticalVector(10,0),out var t,out var n));Assert.AreEqual(10,t);Assert.AreEqual(1,n.Y);
         Assert.IsFalse(OpticalGeometry.Segment(default,new OpticalVector(1,0),new OpticalVector(-10,0),new OpticalVector(10,0),out _,out _));Assert.IsFalse(OpticalGeometry.Segment(default,new OpticalVector(0,1),new OpticalVector(-10,0),new OpticalVector(10,0),out _,out _));
         Assert.IsTrue(OpticalGeometry.Segment(new OpticalVector(10,-10),new OpticalVector(0,1),new OpticalVector(-10,0),new OpticalVector(10,0),out _,out _));}
        [Test]public void CircleBoundarySupportsTangentAndInsideExit()
        {Assert.IsTrue(OpticalGeometry.Circle(new OpticalVector(-20,10),new OpticalVector(1,0),default,10,out var t,out _));Assert.That(t,Is.EqualTo(20).Within(1e-8));Assert.IsTrue(OpticalGeometry.Circle(default,new OpticalVector(1,0),default,10,out t,out _));Assert.AreEqual(10,t);}
        [TestCase(OpticalShape.Box)] [TestCase(OpticalShape.Circle)] [TestCase(OpticalShape.Polygon)]
        public void ExactAuthoredOccludersBlockBeam(OpticalShape shape)
        {var surface=new OpticalSurfaceDefinition("block","opaque",shape,width:30,height:50,radius:20,points:new[]{new OpticalVector(-20,-30),new OpticalVector(20,-30),new OpticalVector(0,30)});using(var s=Open(Beam(new[]{surface}))){s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Illuminated);Assert.That(s.Optics.Paths[0].End.X,Is.LessThan(1));}}
        [Test]public void RotatedBoxUsesPreciseBoundaryNotAabb()
        {var block=new OpticalSurfaceDefinition("block","opaque",OpticalShape.Box,y:50,angle:45,width:120,height:10);using(var s=Open(Beam(new[]{block}))){s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void TwoMirrorsCreateRealSequentialReflectionPath()
        {var surfaces=new[]{new OpticalSurfaceDefinition("a","mirror",x:-80,angle:45),new OpticalSurfaceDefinition("b","mirror",x:-80,y:150,angle:45)};
         using(var s=Open(Beam(surfaces,receiverX:160,receiverY:150))){s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);Assert.That(s.Optics.Receivers["receiver"].Intensity,Is.EqualTo(.64).Within(.00001));Assert.AreEqual(3,s.Optics.Paths.Count);Assert.AreEqual(2,s.Optics.Paths[2].Reflections);}}
        [TestCase(false,false)] [TestCase(true,true)]
        public void BacksideMirrorPolicyIsExplicit(bool twoSided,bool lit)
        {var m=new OpticalMaterialDefinition("mirror",OpticalMaterialKind.Mirror,twoSided:twoSided);var optics=new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam,y:-100,angle:90)},new[]{new OpticalSurfaceDefinition("surface","mirror",angle:45)},new[]{m},new[]{new LightReceiverDefinition("receiver",150,0)});
         using(var s=Open(optics)){s.ProcessRules();Assert.AreEqual(lit,s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void ClosedOneSidedMirrorUsesOutwardNormalsAndCoincidentReceiversAreFinite()
        {
            using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam,x:-100,range:200)},new[]{new OpticalSurfaceDefinition("box","mirror",OpticalShape.Box,width:20,height:80)},new[]{new OpticalMaterialDefinition("mirror",OpticalMaterialKind.Mirror,twoSided:false)},maximumReflections:1)))
            {s.ProcessRules();Assert.AreEqual(2,s.Optics.Paths.Count);Assert.AreEqual(1,s.Optics.Paths[1].Reflections);}
            using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source")},receivers:new[]{new LightReceiverDefinition("receiver")})))
            {s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);}
        }
        [Test]public void ReflectionLimitAndSelfIntersectionCannotLoop()
        {var surfaces=new[]{new OpticalSurfaceDefinition("a","mirror",x:0,angle:90,width:1000),new OpticalSurfaceDefinition("b","mirror",x:-100,angle:90,width:1000)};using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam,x:-50,range:10000)},surfaces,Materials,maximumReflections:8))){s.ProcessRules();Assert.IsFalse(s.Optics.Faulted);Assert.AreEqual(9,s.Optics.Paths.Count);Assert.That(s.Optics.Paths.Sum(p=>(p.End-p.Start).Length),Is.LessThanOrEqualTo(10000));}}
        [Test]public void TransmissionAttenuatesOncePerClosedVolumeAndOnEachNewPass()
        {using(var s=Open(Beam(new[]{new OpticalSurfaceDefinition("filter","red",OpticalShape.Box,width:20,height:80)}))){s.ProcessRules();var r=s.Optics.Receivers["receiver"];Assert.That(r.Intensity,Is.EqualTo(.5).Within(1e-8));Assert.AreEqual(0,r.Color.G);Assert.AreEqual(0,r.Color.B);}}
        [Test]public void StartingInsideOpaqueBlocksAndInsideGlassTransmits()
        {foreach(var material in new[]{"opaque","red"})using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam)},new[]{new OpticalSurfaceDefinition("surface",material,OpticalShape.Box,width:40,height:40)},Materials,new[]{new LightReceiverDefinition("receiver",100,0)}))){s.ProcessRules();Assert.AreEqual(material=="red",s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void StableTieBreakingUsesSurfaceIdAndLayerMask()
        {var surfaces=new[]{new OpticalSurfaceDefinition("z-mirror","mirror",angle:45),new OpticalSurfaceDefinition("a-opaque","opaque",angle:45)};using(var s=Open(Beam(surfaces,receiverX:0,receiverY:100))){s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Illuminated);}
         using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source",OpticalSourceKind.Beam,x:-100,visibilityMask:1)},new[]{new OpticalSurfaceDefinition("block","opaque",OpticalShape.Box,layer:1)},Materials,new[]{new LightReceiverDefinition("receiver",100,0)}))){s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void AdditiveLinearRgbAndSourceFilteringAreDistinctFromPigmentMixing()
        {var sources=new[]{new OpticalSourceDefinition("r",x:-100,color:new OpticalColor(1,0,0)),new OpticalSourceDefinition("g",x:-100,color:new OpticalColor(0,1,0))};var receivers=new[]{new LightReceiverDefinition("yellow",100,0,expectedColor:new OpticalColor(1,1,0)),new LightReceiverDefinition("red",100,0,sourceIds:new[]{"r"})};using(var s=Open(new OpticalDefinition(sources,receivers:receivers))){s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["yellow"].ColorMatched);Assert.AreEqual(1,s.Optics.Receivers["yellow"].Intensity);Assert.AreEqual(0,s.Optics.Receivers["red"].Color.G);Assert.IsTrue(s.Optics.IlluminatedBy("yellow","r"));Assert.IsFalse(s.Optics.IlluminatedBy("red","g"));}}
        [TestCase(OpticalSourceKind.Point,true)] [TestCase(OpticalSourceKind.Cone,false)] [TestCase(OpticalSourceKind.Directional,false)]
        public void DirectSourceKindsRespectAngleAndForwardHalfSpace(OpticalSourceKind kind,bool lit)
        {using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source",kind)},receivers:new[]{new LightReceiverDefinition("receiver",-100,0)}))){s.ProcessRules();Assert.AreEqual(lit,s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void ShadowPatternsRequireLitNegativeSamplesAndAnActiveBaseline()
        {var samples=new[]{new ShadowSample(100,0),new ShadowSample(100,100,false)};var source=new[]{new OpticalSourceDefinition("source",x:-100)};
         using(var s=Open(new OpticalDefinition(source,new[]{new OpticalSurfaceDefinition("block","opaque",OpticalShape.Box,width:20,height:40)},Materials,shadows:new[]{new ShadowReceiverDefinition("shadow",samples)}))){s.ProcessRules();Assert.IsTrue(s.Optics.Shadows["shadow"].PatternMatched);s.Optics.Execute(new ActionDefinition(ActionKind.DisableLightSource,referenceId:"source"));s.ProcessRules();Assert.IsFalse(s.Optics.Shadows["shadow"].PatternMatched);}
         using(var s=Open(new OpticalDefinition(source,new[]{new OpticalSurfaceDefinition("block","opaque",OpticalShape.Box,width:20,height:400)},Materials,shadows:new[]{new ShadowReceiverDefinition("shadow",samples)}))){s.ProcessRules();Assert.IsFalse(s.Optics.Shadows["shadow"].PatternMatched);Assert.AreEqual(1,s.Optics.Shadows["shadow"].Coverage);}}
        [Test]public void DurationUsesGameplayClockPauseResetAndChangedOnlyEvents()
        {using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source")},receivers:new[]{new LightReceiverDefinition("receiver",100,0,duration:1)}))){var events=new List<PuzzleEvent>();s.EventRaised+=events.Add;s.ProcessRules();((ManualGameplayClock)s.Clock).Advance(.5);s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Activated);s.SetPaused(true);((ManualGameplayClock)s.Clock).Advance(10);s.ProcessRules();s.SetPaused(false);((ManualGameplayClock)s.Clock).Advance(.5);s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Activated);s.ProcessRules();Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.LightReceiverActivated));s.Reset();s.ProcessRules();Assert.AreEqual(0,s.Optics.Receivers["receiver"].Duration);}}
        [Test]public void OpticalRulesUseCommittedQueriesAndNextBoundaryChanges()
        {var r=new RuleDefinition("r",new EventTriggerDefinition(PuzzleEventKind.LightReceiverActivated,receiverId:"receiver"),new[]{new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S"),new ActionDefinition(ActionKind.DisableLightSource,referenceId:"source")},new ConditionDefinition(ConditionKind.ReceiverIlluminated,referenceId:"receiver"));using(var s=Open(Beam(),rules:new[]{r})){s.ProcessRules();Assert.Contains("S",s.State.RevealedSymbols);Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Illuminated);}}
        [Test]public void OpticalObserversCannotReenterAndDropPendingTransitions()
        {
            using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source")},receivers:new[]{new LightReceiverDefinition("a",100,0),new LightReceiverDefinition("b",100,30)})))
            {var activated=0;s.EventRaised+=e=>{if(e.Kind!=PuzzleEventKind.LightReceiverActivated)return;activated++;if(activated==1){s.Optics.Execute(new ActionDefinition(ActionKind.DisableLightSource,referenceId:"source"));s.Optics.Evaluate();}};
             s.ProcessRules();Assert.AreEqual(2,activated);Assert.AreEqual(1,s.Optics.EvaluationCount);Assert.IsTrue(s.Optics.Receivers["b"].Illuminated);s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["b"].Illuminated);}
        }
        [Test]public void StaticSolutionsAreCachedAndRuntimeStateIsIsolated()
        {var d=Beam();using(var a=Open(d))using(var b=Open(d)){a.ProcessRules();b.ProcessRules();var count=a.Optics.EvaluationCount;for(var i=0;i<100;i++)a.ProcessRules();Assert.AreEqual(count,a.Optics.EvaluationCount);a.Optics.Execute(new ActionDefinition(ActionKind.SetLightIntensity,referenceId:"source",physicsValue:.2f));a.ProcessRules();Assert.AreEqual(1,b.Optics.Sources["source"].Intensity);a.Reset();Assert.AreEqual(1,a.Optics.Sources["source"].Intensity);}}
        [Test]public void MovingAndRotatingMirrorOwnerInvalidatesOnlyCommittedSolution()
        {
            var owner=new EntityDefinition("owner","piece",rotation:45,interactions:new InteractionDefinition(tap:new TapCapability(),drag:new DragCapability(),rotation:new RotationCapability(true,false)));
            using(var s=Open(Beam(new[]{new OpticalSurfaceDefinition("surface","mirror",ownerId:"owner")},receiverX:0,receiverY:100),new[]{owner}))
            {s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);s.Interactions.MoveEntity("owner",100,0);Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Illuminated);s.Reset();s.ProcessRules();Assert.IsTrue(s.Optics.Receivers["receiver"].Illuminated);s.Interactions.RotateEntity("owner",90);s.ProcessRules();Assert.IsFalse(s.Optics.Receivers["receiver"].Illuminated);}
        }
        [Test]public void ResetRestoresAllOpticalConfigurationAndSurfaceState()
        {
            using(var s=Open(Beam(new[]{new OpticalSurfaceDefinition("surface","red",OpticalShape.Box,width:20,height:40)})))
            {Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetLightColor,referenceId:"source",x:.2f,y:.3f,physicsValue:.4f)));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetLightDirection,referenceId:"source",angle:90)));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetLightRange,referenceId:"source",physicsValue:200)));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.DisableOpticalSurface,referenceId:"surface")));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetOpticalAttenuation,referenceId:"red",physicsValue:.2f)));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetOpticalTransmission,referenceId:"red",y:1)));Assert.IsTrue(s.Optics.Execute(new ActionDefinition(ActionKind.SetOpticalReflectivity,referenceId:"mirror",physicsValue:.2f)));s.Reset();var source=s.Optics.Sources["source"];Assert.AreEqual(1,source.Color.G);Assert.AreEqual(0,source.Angle);Assert.AreEqual(1000,source.Range);Assert.IsTrue(s.Optics.SurfaceEnabled("surface"));Assert.That(s.Optics.Materials["red"].Attenuation,Is.EqualTo(.5f));Assert.AreEqual(1,s.Optics.Materials["red"].Transmission.R);Assert.AreEqual(.8f,s.Optics.Materials["mirror"].Reflectivity);}
        }
        [Test]public void BudgetFaultFailsClosedUntilReset()
        {using(var s=Open(new OpticalDefinition(new[]{new OpticalSourceDefinition("source")},receivers:new[]{new LightReceiverDefinition("receiver",100,0)},maximumRays:1))){s.ProcessRules();Assert.IsTrue(s.Optics.Faulted);Assert.IsFalse(s.Optics.Receivers["receiver"].Activated);Assert.IsEmpty(s.Optics.Paths);}}
        [TestCase("duplicate")] [TestCase("nan")] [TestCase("polygon")] [TestCase("curved-mirror")] [TestCase("owner")] [TestCase("sample")] [TestCase("color")] [TestCase("limit")] [TestCase("action")]
        public void InvalidOpticsRejectBeforeReplacingLevel(string variant)
        {
            var d=Beam();RuleDefinition[] rules=null;switch(variant){case "duplicate":d=new OpticalDefinition(new[]{new OpticalSourceDefinition("same"),new OpticalSourceDefinition("same")});break;case "nan":d=new OpticalDefinition(new[]{new OpticalSourceDefinition("source",angle:float.NaN)});break;
            case "polygon":d=Beam(new[]{new OpticalSurfaceDefinition("bad","opaque",OpticalShape.Polygon)});break;case "curved-mirror":d=Beam(new[]{new OpticalSurfaceDefinition("bad","mirror",OpticalShape.Circle)});break;case "owner":d=new OpticalDefinition(new[]{new OpticalSourceDefinition("source",ownerId:"missing")});break;
            case "sample":d=new OpticalDefinition(shadows:new[]{new ShadowReceiverDefinition("shadow",new[]{new ShadowSample(0,0,false)})});break;case "color":d=new OpticalDefinition(new[]{new OpticalSourceDefinition("source",color:new OpticalColor(2,0,0))});break;case "limit":d=new OpticalDefinition(maximumReflections:100);break;
            case "action":rules=new[]{new RuleDefinition("r",new EventTriggerDefinition(PuzzleEventKind.Started),new[]{new ActionDefinition(ActionKind.SetLightColor,referenceId:"source",x:float.NaN)})};break;}
            using(var s=Open(Beam())){var previous=s.State;Assert.Throws<ArgumentException>(()=>s.Load(Level(d,rules:rules)));Assert.AreSame(previous,s.State);}
        }
    }
}
