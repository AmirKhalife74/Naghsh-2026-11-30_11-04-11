using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using NUnit.Framework;
namespace Naghsh.Tests
{
    public sealed class ForceFieldDomainTests
    {
        private static EntityDefinition E(string id="body",float x=100,float y=0,MagneticPolarity pole=MagneticPolarity.None,bool change=false,float response=1)=>new EntityDefinition(id,"piece",x,y,category:"test",physics:new PhysicsBodyDefinition(PhysicsBodyMode.Dynamic,"wood",new[]{new PhysicsColliderDefinition("shape",PhysicsColliderKind.Circle,radius:10)},gravityEnabled:false,gravityScale:0,windResponse:response,magnetism:new MagneticResponseDefinition(pole,2,500,change)));
        private static LevelDefinition L(ForceFieldDefinition[] fields=null,EntityDefinition[] entities=null,RuleDefinition[] rules=null,float maximum=100)=>new LevelDefinition("fields",1,1,"Fields",entities??new[]{E()},new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),rules:rules,physicalMaterials:new[]{new PhysicalMaterialDefinition("wood",0,0)},forceFields:fields??new[]{new ForceFieldDefinition("wind",strength:4)},maximumEnvironmentalForce:maximum);
        private static GameSession Open(LevelDefinition d=null){var s=new GameSession();s.Initialize();s.Load(d??L());s.Start();return s;}
        private sealed class Driver:IPhysicsDriver
        {public List<PhysicsCommand> Commands=new List<PhysicsCommand>();public bool SetMode(string id,PhysicsBodyMode mode,bool held)=>true;public bool QueryShapes(string a,string b,bool t)=>false;
         public bool TryPose(string id,float x,float y,float a,bool exact,out PhysicsSnapshot p){p=new PhysicsSnapshot(x,y,a);return true;}
         public bool Execute(PhysicsCommand c,out PhysicsSnapshot p){Commands.Add(c);p=new PhysicsSnapshot(c.EntityId=="a"?0:100,0,0);return true;}public void Dispose(){} }
        [TestCase(ForceFieldKind.Wind,4)] [TestCase(ForceFieldKind.Directional,4)] [TestCase(ForceFieldKind.RadialAttraction,-4)] [TestCase(ForceFieldKind.RadialRepulsion,4)]
        public void ForceDirectionAndMagnitude(ForceFieldKind kind,float x)
        {using(var s=Open(L(new[]{new ForceFieldDefinition("f",kind,strength:4)}))){var f=s.Environment.Calculate("f","body");Assert.That(f.X,Is.EqualTo(x).Within(.0001));Assert.AreEqual(0,f.Y);}}
        [TestCase(ForceFalloff.Constant,.5f,1)] [TestCase(ForceFalloff.Linear,.5f,.5f)] [TestCase(ForceFalloff.InverseSquare,.5f,.04f)] [TestCase(ForceFalloff.InverseSquare,0,1)] [TestCase(ForceFalloff.Linear,2,0)]
        public void FalloffIsClampedAndFinite(ForceFalloff kind,float distance,float expected)=>Assert.That(ForceMath.Falloff(kind,distance),Is.EqualTo(expected).Within(.00001));
        [Test]public void ZeroDistanceAndForceClampRemainFinite()
        {using(var s=Open(L(new[]{new ForceFieldDefinition("f",ForceFieldKind.RadialAttraction,strength:100,maximumForce:3)},new[]{E(x:0)})))Assert.AreEqual(0,s.Environment.Calculate("f","body").X);
         var f=ForceMath.Clamp(30,40,10);Assert.That(f.X,Is.EqualTo(6).Within(.00001));Assert.That(f.Y,Is.EqualTo(8).Within(.00001));}
        [TestCase(MagneticPolarity.North,MagneticPolarity.South,1)] [TestCase(MagneticPolarity.North,MagneticPolarity.North,-1)] [TestCase(MagneticPolarity.South,MagneticPolarity.South,-1)]
        [TestCase(MagneticPolarity.North,MagneticPolarity.Attractable,1)] [TestCase(MagneticPolarity.South,MagneticPolarity.Attractable,1)] [TestCase(MagneticPolarity.Attractable,MagneticPolarity.Attractable,0)] [TestCase(MagneticPolarity.North,MagneticPolarity.None,0)]
        public void PolePairPolicy(MagneticPolarity a,MagneticPolarity b,int sign)=>Assert.AreEqual(sign,ForceMath.MagneticSign(a,b));
        [TestCase("duplicate")] [TestCase("dimension")] [TestCase("number")] [TestCase("direction")] [TestCase("owner")] [TestCase("target")] [TestCase("material")] [TestCase("gust")] [TestCase("enum")] [TestCase("magnetic")] [TestCase("action")]
        public void InvalidFieldsAreRejectedBeforeReplacingState(string variant)
        {
            var f=new ForceFieldDefinition("f");var fields=new[]{f};RuleDefinition[] rules=null;
            switch(variant){case "duplicate":fields=new[]{f,f};break;case "dimension":fields=new[]{new ForceFieldDefinition("f",width:0)};break;
            case "number":fields=new[]{new ForceFieldDefinition("f",strength:float.NaN)};break;case "direction":fields=new[]{new ForceFieldDefinition("f",directionX:0)};break;
            case "owner":fields=new[]{new ForceFieldDefinition("f",ownerId:"missing")};break;case "target":fields=new[]{new ForceFieldDefinition("f",entityIds:new[]{"missing"})};break;
            case "material":fields=new[]{new ForceFieldDefinition("f",materialIds:new[]{"missing"})};break;case "gust":fields=new[]{new ForceFieldDefinition("f",ForceFieldKind.Directional,gustAmplitude:.2f)};break;
            case "enum":fields=new[]{new ForceFieldDefinition("f",(ForceFieldKind)99)};break;case "magnetic":fields=new[]{new ForceFieldDefinition("f",ForceFieldKind.Magnetic,pole:MagneticPolarity.None)};break;
            case "action":rules=new[]{new RuleDefinition("r",new EventTriggerDefinition(PuzzleEventKind.Started),new[]{new ActionDefinition(ActionKind.SetFieldPosition,referenceId:"unknown")})};break;}
            using(var s=Open()){var original=s.State;Assert.Throws<ArgumentException>(()=>s.Load(L(fields,rules:rules)));Assert.AreSame(original,s.State);}
        }
        [Test]public void FiltersAndWindResponseCombine()
        {var f=new ForceFieldDefinition("f",strength:3,entityIds:new[]{"body"},categories:new[]{"test"},materialIds:new[]{"wood"});using(var s=Open(L(new[]{f},new[]{E(response:2),E("other")}))){Assert.AreEqual(6,s.Environment.Calculate("f","body").X);Assert.AreEqual(0,s.Environment.Calculate("f","other").X);}}
        [Test]public void AccumulationCapsOnceAndMagneticPairsAreUnique()
        {
            using(var s=Open(L(new[]{new ForceFieldDefinition("f",strength:100),new ForceFieldDefinition("g",directionX:0,directionY:1,strength:100)},maximum:5)))
            {var d=new Driver();s.Physics.Attach(d);s.Environment.AccumulateAndApply();Assert.AreEqual(1,d.Commands.Count);var f=d.Commands[0];Assert.That(Math.Sqrt(f.X*f.X+f.Y*f.Y),Is.EqualTo(5).Within(.0001));}
            using(var s=Open(L(Array.Empty<ForceFieldDefinition>(),new[]{E("a",0,pole:MagneticPolarity.North),E("b",100,pole:MagneticPolarity.South)})))
            {var d=new Driver();s.Physics.Attach(d);s.Environment.AccumulateAndApply();Assert.AreEqual(1,s.Environment.PairEvaluations);Assert.AreEqual(2,d.Commands.Count);Assert.That(d.Commands[0].X,Is.EqualTo(-d.Commands[1].X).Within(.0001));Assert.Greater(d.Commands[0].X,0);}
        }
        [Test]public void MembershipInitialEnterDisableExitAndResetAreChangedOnly()
        {using(var s=Open()){var events=new List<PuzzleEvent>();s.EventRaised+=events.Add;s.Environment.CommitMembership(.02f);s.Environment.PublishMembership();s.Environment.CommitMembership(.02f);s.Environment.PublishMembership();Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.EntityEnteredForceField));
         s.Environment.Execute(new ActionDefinition(ActionKind.DisableField,referenceId:"wind"));s.Environment.CommitMembership(.02f);s.Environment.PublishMembership();Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.EntityExitedForceField));var old=s.Environment;s.Reset();Assert.IsTrue(s.Environment.Fields["wind"].Enabled);Assert.AreEqual(0,s.Environment.SimulationTime);old.CommitMembership(1);old.PublishMembership();Assert.IsFalse(old.Active);}}
        [Test]public void RuleFieldActionsAndConditionsUseGuardedPipeline()
        {var rule=new RuleDefinition("r",new EventTriggerDefinition(PuzzleEventKind.EntityEnteredForceField,entityId:"body",fieldId:"wind"),new[]{new ActionDefinition(ActionKind.SetFieldStrength,referenceId:"wind",physicsValue:8),new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S")},new ConditionDefinition(ConditionKind.FieldEnabled,referenceId:"wind"));
         using(var s=Open(L(rules:new[]{rule}))){s.Environment.CommitMembership(.02f);s.Environment.PublishMembership();Assert.IsEmpty(s.State.RevealedSymbols);s.ProcessRules();Assert.Contains("S",s.State.RevealedSymbols);Assert.AreEqual(8,s.Environment.Fields["wind"].Strength);}}
        [Test]public void StateIsolationPolarityPermissionAndGustReset()
        {var level=L(new[]{new ForceFieldDefinition("wind",strength:4,gustAmplitude:1,gustPeriod:1)},new[]{E(pole:MagneticPolarity.North,change:true)});
         using(var a=Open(level))using(var b=Open(level)){a.Environment.CommitMembership(.25f);Assert.That(a.Environment.Calculate("wind","body").X,Is.EqualTo(8).Within(.001));Assert.AreEqual(4,b.Environment.Calculate("wind","body").X);
          Assert.IsTrue(a.Environment.Execute(new ActionDefinition(ActionKind.SetMagneticPolarity,"body",text:"South")));Assert.AreEqual(MagneticPolarity.North,b.Environment.Polarities["body"]);a.Reset();Assert.AreEqual(MagneticPolarity.North,a.Environment.Polarities["body"]);Assert.AreEqual(0,a.Environment.SimulationTime);Assert.IsTrue(RuleConditions.Evaluate(new ConditionDefinition(ConditionKind.MagneticPolarity,"body",stateName:"2"),new RuleExecutionContext(a.Definition,a.State,a.Interactions,a.Generation,a.Physics,a.Environment)));}}
        [Test]public void ConfigurationCommandsValidateAndResetAllAuthoredValues()
        {using(var s=Open())
         {Assert.IsTrue(s.Environment.Execute(new ActionDefinition(ActionKind.SetFieldDirection,referenceId:"wind",y:1)));
          Assert.IsTrue(s.Environment.Execute(new ActionDefinition(ActionKind.SetFieldRange,referenceId:"wind",physicsValue:50)));
          Assert.IsTrue(s.Environment.Execute(new ActionDefinition(ActionKind.SetFieldPosition,referenceId:"wind",x:300,y:200)));
          Assert.IsFalse(s.Environment.Execute(new ActionDefinition(ActionKind.SetFieldStrength,referenceId:"wind",physicsValue:float.NaN)));
          Assert.IsFalse(s.Environment.Execute(new ActionDefinition(ActionKind.SetFieldDirection,referenceId:"wind")));
          Assert.IsFalse(s.Environment.Execute(new ActionDefinition(ActionKind.SetMagneticPolarity,"body",text:"North")));
          s.Reset();var f=s.Environment.Fields["wind"];Assert.AreEqual(1,f.DirectionX);Assert.AreEqual(0,f.DirectionY);Assert.AreEqual(300,f.Range);Assert.AreEqual(0,f.X);Assert.AreEqual(0,f.Y);Assert.AreEqual(4,f.Strength);
         }}
        [Test]public void RectangularMembershipFollowsOwnerAndHiddenOwnerDisablesField()
        {var f=new ForceFieldDefinition("f",ownerId:"owner",region:ForceRegion.Rectangle,width:300,height:50);using(var s=Open(L(new[]{f},new[]{E("owner",0),E()}))){Assert.IsTrue(s.Environment.Inside("f","body"));s.State.Entities["owner"].X=500;Assert.IsFalse(s.Environment.Inside("f","body"));s.State.Entities["owner"].X=0;s.State.Entities["owner"].Visible=false;Assert.IsFalse(s.Environment.Inside("f","body"));}}
    }
}
