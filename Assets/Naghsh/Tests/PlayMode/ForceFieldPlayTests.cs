using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Naghsh.Tests
{
    public sealed class ForceFieldPlayTests
    {
        private readonly List<GameSession> sessions=new List<GameSession>();
        [UnitySetUp]public IEnumerator Setup(){foreach(var c in UnityEngine.Object.FindObjectsByType<GameplayController>()){c.enabled=false;c.Session.Unload();}yield return null;}
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var s in sessions)s.Dispose();sessions.Clear();yield return null;yield return null;}
        private static EntityDefinition E(string id,float x,float y,float mass=1,PhysicsBodyMode mode=PhysicsBodyMode.Dynamic,MagneticPolarity pole=MagneticPolarity.None,bool drag=false,bool snap=false)=>new EntityDefinition(id,"piece",x,y,width:20,height:20,
            interactions:new InteractionDefinition(drag:drag?new DragCapability():null,snap:snap?new SnapCapability(new[]{"socket"}):null),physics:new PhysicsBodyDefinition(mode,"wood",new[]{new PhysicsColliderDefinition("shape",PhysicsColliderKind.Circle,radius:10)},mass,gravityEnabled:false,gravityScale:0,magnetism:new MagneticResponseDefinition(pole,4,600,true)));
        private GameSession Open(EntityDefinition[] entities,out PuzzlePhysicsAdapter adapter,ForceFieldDefinition[] fields=null,float maximum=100)
        {var s=new GameSession();s.Initialize();s.Load(new LevelDefinition("force-native",1,1,"Forces",entities,new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),snapTargets:new[]{new SnapTargetDefinition("socket",100,100,20,lockOnSnap:true)},physicalMaterials:new[]{new PhysicalMaterialDefinition("wood",0,0)},forceFields:fields,maximumEnvironmentalForce:maximum));adapter=new PuzzlePhysicsAdapter(s.Physics);s.Start();sessions.Add(s);return s;}
        private static void Steps(GameSession s,PuzzlePhysicsAdapter adapter,int n){for(var i=0;i<n;i++){adapter.Step(s.Definition.PhysicsWorld.TimeStep);((ManualGameplayClock)s.Clock).Advance(s.Definition.PhysicsWorld.TimeStep);s.ProcessRules();}}
        [UnityTest]public IEnumerator WindUsesNativeMassAndMultipleFieldsAccumulate()
        {
            var s=Open(new[]{E("light",0,50,.5f),E("heavy",0,-50,4)},out var a,new[]{new ForceFieldDefinition("x",strength:1,range:10000),new ForceFieldDefinition("y",directionX:0,directionY:1,strength:.5f,range:10000)});
            Steps(s,a,30);Assert.Greater(s.State.Entities["light"].X,s.State.Entities["heavy"].X*7.9f);Assert.Greater(s.State.Entities["light"].Y,50);Assert.IsFalse(s.Physics.Faulted);yield return null;
        }
        [UnityTest]public IEnumerator OppositePolesAttractMatchingPolesRepelAndNonmagneticBodyStays()
        {
            var s=Open(new[]{E("anchor",150,0,mode:PhysicsBodyMode.Static,pole:MagneticPolarity.North),E("pole",-100,0,pole:MagneticPolarity.South),E("wood",-100,100)},out var a);
            Steps(s,a,20);Assert.Greater(s.State.Entities["pole"].X,-100);Assert.AreEqual(-100,s.State.Entities["wood"].X);
            s.Reset();a=new PuzzlePhysicsAdapter(s.Physics);s.Environment.Execute(new ActionDefinition(ActionKind.SetMagneticPolarity,"pole",text:"North"));Steps(s,a,20);Assert.Less(s.State.Entities["pole"].X,-100);yield return null;
        }
        [UnityTest]public IEnumerator AttachedFieldFollowsAuthoritativePoseAndHiddenOwnerStopsIt()
        {
            var s=Open(new[]{E("owner",0,100,mode:PhysicsBodyMode.Kinematic,drag:true),E("target",0,0)},out var a,new[]{new ForceFieldDefinition("f",ownerId:"owner",range:160,strength:1)});
            Assert.IsTrue(s.Environment.Inside("f","target"));s.Interactions.MoveEntity("owner",400,100);Assert.IsFalse(s.Environment.Inside("f","target"));Steps(s,a,10);Assert.AreEqual(0,s.State.Entities["target"].X);
            s.Interactions.MoveEntity("owner",0,100);s.Interactions.SetVisible("owner",false);Steps(s,a,10);Assert.AreEqual(0,s.State.Entities["target"].X);yield return null;
        }
        [UnityTest]public IEnumerator HeldLockedAndSnappedBodiesRejectEnvironmentAndReleaseResumes()
        {
            var s=Open(new[]{E("body",0,0,drag:true,snap:true)},out var a,new[]{new ForceFieldDefinition("f",strength:1,range:1000)});
            s.Interactions.PointerDown("body",new PointerSample(1,0,0,0));Steps(s,a,30);Assert.AreEqual(0,s.State.Entities["body"].X);s.Interactions.Cancel("release");Steps(s,a,30);Assert.Greater(s.State.Entities["body"].X,1);
            Assert.IsTrue(s.Interactions.MoveEntity("body",100,100));Assert.IsTrue(s.Interactions.SnapEntity("body","socket"));Steps(s,a,30);Assert.AreEqual(100,s.State.Entities["body"].X);Assert.AreEqual(PhysicsBodyMode.Static,s.State.PhysicsBodies["body"].Mode);yield return null;
        }
        [UnityTest]public IEnumerator PauseResetCompletionAndTransitionProtectGustsAndStaleEvents()
        {
            var s=Open(new[]{E("body",0,0)},out var a,new[]{new ForceFieldDefinition("f",gustAmplitude:1,gustPeriod:1)});Steps(s,a,15);var time=s.Environment.SimulationTime;var x=s.State.Entities["body"].X;
            s.SetPaused(true);Steps(s,a,120);Assert.AreEqual(time,s.Environment.SimulationTime);Assert.AreEqual(x,s.State.Entities["body"].X);s.SetPaused(false);Steps(s,a,5);Assert.Greater(s.Environment.SimulationTime,time);
            var old=s.Environment;var generation=s.Generation;s.Reset();a=new PuzzlePhysicsAdapter(s.Physics);Assert.AreEqual(0,s.Environment.SimulationTime);Assert.AreEqual(0,s.State.Entities["body"].X);Assert.IsFalse(old.Active);
            Steps(s,a,2);s.Complete();time=s.Environment.SimulationTime;Steps(s,a,20);Assert.AreEqual(time,s.Environment.SimulationTime);s.Unload();Assert.IsFalse(s.Publish(new ForceFieldEvent(PuzzleEventKind.ForceFieldEnabled,"force-native","f"),generation));yield return null;
        }
        [TestCase(10,2)] [TestCase(25,5)] [TestCase(50,10)]
        public void EnvironmentalAndMagneticWorkload(int count,int fieldCount)
        {
            var entities=new List<EntityDefinition>();for(var i=0;i<count;i++)entities.Add(E("b"+i,(i%10)*35,(i/10)*35,pole:i%3==0?MagneticPolarity.North:i%3==1?MagneticPolarity.South:MagneticPolarity.Attractable));
            var fields=new List<ForceFieldDefinition>();for(var i=0;i<fieldCount;i++)fields.Add(new ForceFieldDefinition("f"+i,directionX:i%2==0?1:-1,strength:.001f,range:2000));
            var s=Open(entities.ToArray(),out var a,fields.ToArray(),maximum:.1f);Steps(s,a,120);double total=0,worst=0,environment=0,environmentWorst=0;
            for(var i=0;i<300;i++){var start=Stopwatch.GetTimestamp();Steps(s,a,1);var ms=1000.0*(Stopwatch.GetTimestamp()-start)/Stopwatch.Frequency;total+=ms;worst=Math.Max(worst,ms);environment+=a.LastEnvironmentMilliseconds;environmentWorst=Math.Max(environmentWorst,a.LastEnvironmentMilliseconds);}
            Assert.IsFalse(s.Physics.Faulted);Assert.LessOrEqual(s.Environment.PairEvaluations,count*(count-1)/2);
            TestContext.Out.WriteLine($"ENVIRONMENT_WORKLOAD bodies={count} fields={fieldCount} warmup=120 steps=300 timestep={s.Definition.PhysicsWorld.TimeStep:F8} total_mean_ms={total/300:F5} total_worst_ms={worst:F5} environment_mean_ms={environment/300:F5} environment_worst_ms={environmentWorst:F5} magnetic_candidates={s.Environment.PairEvaluations}");
        }
    }
    public sealed class ForceFieldFixtureTests
    {
        private GameplayController c;
        [UnitySetUp]public IEnumerator Setup(){yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single);yield return null;c=UnityEngine.Object.FindAnyObjectByType<GameplayController>();c.SendMessage("OnApplicationFocus",true);c.SendMessage("OnApplicationPause",false);c.enabled=false;}
        private void Steps(int n){for(var i=0;i<n;i++){var s=c.Session;c.PhysicsAdapter.Step(s.Definition.PhysicsWorld.TimeStep);((ManualGameplayClock)s.Clock).Advance(s.Definition.PhysicsWorld.TimeStep);s.ProcessRules();}}
        private void Tap(){var s=c.Session;s.Publish(new EntityTappedEvent(s.State.LevelId,"switch"),s.Generation);s.ProcessRules();}
        [UnityTest]public IEnumerator WindAndWeightRevealsLightTargetThroughRules()
        {c.LoadLevel(11);Tap();Steps(150);Assert.Greater(c.Session.State.Entities["light"].X,c.Session.State.Entities["heavy"].X);Assert.Contains("G",c.Session.State.RevealedSymbols);yield return null;}
        [UnityTest]public IEnumerator MovableMagnetGuidesEnclosedKeyAndIgnoresWood()
        {c.LoadLevel(12);Assert.IsTrue(c.Session.Interactions.MoveEntity("magnet",220,110));Steps(360);Assert.Contains("H",c.Session.State.RevealedSymbols);Assert.AreEqual(-100,c.Session.State.Entities["nonmagnetic"].X);Assert.That(c.Session.State.Entities["key"].Y,Is.EqualTo(0).Within(.01));yield return null;}
        [UnityTest]public IEnumerator AuthoredPolaritySwitchRepelsToGoal()
        {c.LoadLevel(13);Steps(5);Assert.Greater(c.Session.State.Entities["pole"].X,-80);Tap();Steps(240);Assert.AreEqual(MagneticPolarity.North,c.Session.Environment.Polarities["pole"]);Assert.Contains("I",c.Session.State.RevealedSymbols);yield return null;}
        [UnityTest]public IEnumerator AuthoredWindMagneticChainRevealsAndResetsAllStages()
        {c.LoadLevel(14);Tap();Steps(240);Assert.Contains("J",c.Session.State.RevealedSymbols);Assert.AreEqual(1,c.Session.State.Rules["magnetic-relay"].ExecutionCount);c.ResetLevel();Assert.IsEmpty(c.Session.State.RevealedSymbols);Assert.IsFalse(c.Session.Environment.Fields["wind"].Enabled);Assert.IsFalse(c.Session.Environment.Fields["magnetic"].Enabled);Assert.AreEqual(0,c.Session.Environment.SimulationTime);yield return null;}
        [UnityTest]public IEnumerator AllFifteenFixturesLoadAndOldCatalogContractsRemain()
        {Assert.AreEqual(8,c.DevelopmentLevelCount);Assert.AreEqual(3,c.PhysicsLevelCount);Assert.AreEqual(4,c.EnvironmentalLevelCount);Assert.AreEqual(15,c.AllDevelopmentLevelCount);for(var i=0;i<15;i++){c.LoadLevel(i);Assert.Greater(c.EntityViewCount,0);Assert.IsFalse(c.Session.Rules.Faulted);}yield return null;}
    }
}
