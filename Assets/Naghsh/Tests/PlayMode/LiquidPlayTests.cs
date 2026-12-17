using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Naghsh.Engine;
using Naghsh.Content;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Naghsh.Tests
{
    public sealed class LiquidFixtureTests
    {
        private GameplayController c;
        [UnitySetUp]public IEnumerator Setup(){yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single);yield return null;c=UnityEngine.Object.FindAnyObjectByType<GameplayController>();c.SendMessage("OnApplicationFocus",true);c.SendMessage("OnApplicationPause",false);c.enabled=false;}
        private void Tick(){c.Session.ProcessRules();c.RefreshEntities();}
        private void Steps(int n){for(var i=0;i<n;i++){var s=c.Session;var dt=s.Definition.PhysicsWorld.TimeStep;if(c.PhysicsAdapter!=null)c.PhysicsAdapter.Step(dt);else s.Liquids.Step(dt);((ManualGameplayClock)s.Clock).Advance(dt);Tick();}Assert.IsFalse(c.Session.Liquids.Faulted,c.Session.Liquids.Diagnostic);}
        private void Tap(string id){var s=c.Session;var p=s.State.Entities[id];s.Interactions.PointerDown(id,new PointerSample(1,p.X,p.Y,0));s.Interactions.PointerUp(new PointerSample(1,p.X,p.Y,.1));Tick();Tick();}
        [UnityTest]public IEnumerator MeasuringSelectionAndDeclarativeTransfersMakeExactlyFour()
        {c.LoadLevel(20);Tick();foreach(var pair in new[]{new[]{"A","B"},new[]{"B","C"},new[]{"C","A"},new[]{"B","C"},new[]{"A","B"},new[]{"B","C"}}){Tap(pair[0]);Tap(pair[1]);Assert.That(c.Session.Liquids.TotalStored(),Is.EqualTo(8).Within(1e-9));}Assert.That(c.Session.Liquids.Containers["B"].Volume,Is.EqualTo(4).Within(1e-9));Assert.Contains("P",c.Session.State.RevealedSymbols);c.ResetLevel();Tick();Assert.AreEqual(8,c.Session.Liquids.Containers["A"].Volume);Assert.AreEqual(0,c.Session.Liquids.Containers["B"].Volume);Assert.IsEmpty(c.Session.State.RevealedSymbols);yield return null;}
        [UnityTest]public IEnumerator FiniteReservoirAndValveConfigurationGateTargetReveal()
        {c.LoadLevel(21);Tick();Tap("waste-valve");Steps(60);Assert.IsEmpty(c.Session.State.RevealedSymbols);c.ResetLevel();Tap("good-valve");Steps(600);Assert.Contains("Q",c.Session.State.RevealedSymbols);Assert.That(c.Session.Liquids.Containers["target"].Volume,Is.EqualTo(4).Within(1e-7));Assert.That(c.Session.Liquids.ConservationError,Is.EqualTo(0).Within(1e-7));Assert.That(c.Session.Liquids.Sources["finite-supply"].Remaining,Is.EqualTo(0).Within(1e-7));yield return null;}
        [UnityTest]public IEnumerator ActualNativeBodiesFloatAndSinkAsWaterRises()
        {c.LoadLevel(22);Tick();Tap("switch");Steps(600);Assert.Contains("R",c.Session.State.RevealedSymbols);Assert.Greater(c.Session.State.Entities["float"].Y,0);Assert.Less(c.Session.State.Entities["sink"].Y,-160);Assert.That(c.PhysicsAdapter.GetBody("float").position.y*100,Is.EqualTo(c.Session.State.Entities["float"].Y).Within(.01));Assert.That(c.Session.Liquids.ConservationError,Is.EqualTo(0).Within(1e-7));yield return null;}
        [UnityTest]public IEnumerator OverflowFlowReceiverRunsMechanismAndAccountsSpill()
        {c.LoadLevel(23);Tick();Tap("switch");Steps(300);Assert.Contains("S",c.Session.State.RevealedSymbols);Assert.AreEqual("running",c.Session.State.Entities["mechanism"].LogicalState);Assert.That(c.Session.Liquids.Spilled,Is.EqualTo(5).Within(1e-7));Assert.That(c.Session.Liquids.TotalStored(),Is.EqualTo(5).Within(1e-7));Assert.That(c.Session.Liquids.ConservationError,Is.EqualTo(0).Within(1e-7));yield return null;}
        [UnityTest]public IEnumerator WaterPhysicsTriggerAndOpticsFormRealEnvironmentalChain()
        {c.LoadLevel(24);Tick();Assert.IsFalse(c.Session.Optics.Sources["beam"].Enabled);Tap("switch");Steps(600);Assert.Contains("T",c.Session.State.RevealedSymbols);Assert.AreEqual(1,c.Session.State.Rules["water-to-light"].ExecutionCount);Assert.IsTrue(c.Session.Optics.Receivers["light-receiver"].Illuminated);yield return null;}
        [UnityTest]public IEnumerator ResetPauseTransitionsAndStaleWorkPreserveLifecycle()
        {c.LoadLevel(22);Tap("switch");Steps(30);var old=c.Session.Liquids;var generation=c.Session.Generation;var volume=old.Containers["tank"].Volume;c.SendMessage("OnApplicationPause",true);Steps(100);Assert.AreEqual(volume,old.Containers["tank"].Volume);c.SendMessage("OnApplicationPause",false);Steps(10);Assert.Greater(old.Containers["tank"].Volume,volume);c.ResetLevel();Tick();Assert.AreEqual(0,c.Session.Liquids.Containers["tank"].Volume);Assert.AreEqual(10,c.Session.Liquids.Sources["supply"].Remaining);Assert.IsFalse(old.Active);c.LoadLevel(0);Tick();yield return null;Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<LiquidPresentationAdapter>());Assert.IsFalse(c.Session.Publish(new LiquidEvent(PuzzleEventKind.LiquidContainerFilled,"dev-liquids-floating","tank"),generation));}
        [UnityTest]public IEnumerator LiquidCommandsAndResetDoNotMutatePriorOrNewAssets()
        {c.LoadLevel(22);var before=new Dictionary<UnityEngine.Object,string>();foreach(var x in Resources.FindObjectsOfTypeAll<LevelAsset>())before[x]=JsonUtility.ToJson(x);foreach(var x in Resources.FindObjectsOfTypeAll<PhysicalMaterialAsset>())before[x]=JsonUtility.ToJson(x);Tap("switch");Steps(60);c.ResetLevel();foreach(var pair in before)Assert.AreEqual(pair.Value,JsonUtility.ToJson(pair.Key));yield return null;}
        [UnityTest]public IEnumerator ActualTouchSelectsSourceAndDestinationThroughLiquidOverlay()
        {
            var update=InputSystem.settings.updateMode;var background=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;Touchscreen touch=null;
            try{InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;touch=InputSystem.AddDevice<Touchscreen>();c.LoadLevel(20);Tick();yield return null;
                foreach(var id in new[]{"A","B"}){Canvas.ForceUpdateCanvases();var p=RectTransformUtility.WorldToScreenPoint(null,c.GetEntityView(id).transform.position);InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,position=p,phase=UnityEngine.InputSystem.TouchPhase.Began});InputSystem.Update();yield return null;yield return null;InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,position=p,phase=UnityEngine.InputSystem.TouchPhase.Ended});InputSystem.Update();yield return null;yield return null;Tick();Tick();}
                Assert.AreEqual(5,c.Session.Liquids.Containers["B"].Volume);Assert.AreEqual(3,c.Session.Liquids.Containers["A"].Volume);}
            finally{if(touch!=null&&touch.added)InputSystem.RemoveDevice(touch);InputSystem.settings.updateMode=update;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editor;}
        }
        [UnityTest]public IEnumerator AllTwentyFiveFixturesAndHistoricalCountsRemainAvailable()
        {Assert.AreEqual(20,c.CompleteDevelopmentLevelCount);Assert.AreEqual(5,c.LiquidLevelCount);Assert.AreEqual(25,c.FullDevelopmentLevelCount);for(var i=0;i<25;i++){c.LoadLevel(i);Tick();Assert.IsFalse(c.Session.Rules.Faulted);Assert.IsFalse(c.Session.Liquids.Faulted);}yield return null;}
    }
    public sealed class LiquidNativeTests
    {
        private readonly List<GameSession> sessions=new List<GameSession>();
        [UnitySetUp]public IEnumerator Setup(){foreach(var c in UnityEngine.Object.FindObjectsByType<GameplayController>()){c.enabled=false;c.Session.Unload();}yield return null;}
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var s in sessions)s.Dispose();sessions.Clear();yield return null;yield return null;}
        private GameSession Open(LevelDefinition d,out PuzzlePhysicsAdapter adapter){var s=new GameSession();s.Initialize();s.Load(d);adapter=new PuzzlePhysicsAdapter(s.Physics);s.Start();sessions.Add(s);return s;}
        private static EntityDefinition Body(string id,float x,float y)=>new EntityDefinition(id,"piece",x,y,width:20,height:20,interactions:new InteractionDefinition(drag:new DragCapability(),snap:new SnapCapability(new[]{"socket"})),physics:new PhysicsBodyDefinition(PhysicsBodyMode.Dynamic,"wood",new[]{new PhysicsColliderDefinition("shape",PhysicsColliderKind.Circle,radius:10)},mass:.5f,freezeRotation:true,liquidResponse:new LiquidResponseDefinition(true,1,20,20,resistance:2)));
        [UnityTest]public IEnumerator HeldLockedSnappedFrozenBodiesReceiveNoBuoyancyAndReleaseResumes()
        {
            var d=new LevelDefinition("buoyancy",1,1,"Buoyancy",new[]{Body("body",0,0)},new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),snapTargets:new[]{new SnapTargetDefinition("socket",20,0,20,lockOnSnap:true)},physicalMaterials:new[]{new PhysicalMaterialDefinition("wood",0,0)},liquids:new LiquidSystemDefinition(new[]{new LiquidDefinition()},new[]{new LiquidContainerDefinition("tank",10,10,y:-100,width:300,height:200)}));
            var s=Open(d,out var a);Assert.Greater(s.Liquids.CalculateBuoyancy("body").Y,0);s.Interactions.PointerDown("body",new PointerSample(1,0,0,0));Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("body").Y);for(var i=0;i<30;i++)a.Step(d.PhysicsWorld.TimeStep);Assert.AreEqual(0,s.State.Entities["body"].Y);s.Interactions.Cancel("release");Assert.Greater(s.Liquids.CalculateBuoyancy("body").Y,0);s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.Freeze,"body"));Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("body").Y);s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.Unfreeze,"body"));s.Interactions.MoveEntity("body",20,0);Assert.IsTrue(s.Interactions.SnapEntity("body","socket"));Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("body").Y);yield return null;
        }
        [UnityTest]public IEnumerator MaterialDefaultsStaticKinematicAndZeroGravityPoliciesAreRespected()
        {
            var entities=new List<EntityDefinition>();foreach(var mode in new[]{PhysicsBodyMode.Dynamic,PhysicsBodyMode.Kinematic,PhysicsBodyMode.Static})entities.Add(new EntityDefinition(mode.ToString(),"piece",entities.Count*60,0,physics:new PhysicsBodyDefinition(mode,"wood",new[]{new PhysicsColliderDefinition("shape",PhysicsColliderKind.Circle,radius:10)},gravityEnabled:mode==PhysicsBodyMode.Dynamic,gravityScale:mode==PhysicsBodyMode.Dynamic?1:0)));
            var d=new LevelDefinition("liquid-modes",1,1,"Liquid modes",entities,new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),physicalMaterials:new[]{new PhysicalMaterialDefinition("wood",0,0,liquidResponse:new LiquidResponseDefinition(true,1,resistance:2))},liquids:new LiquidSystemDefinition(new[]{new LiquidDefinition()},new[]{new LiquidContainerDefinition("tank",10,10,y:-100,width:400,height:200)}));
            var s=Open(d,out var adapter);var entered=0;var exited=0;s.EventRaised+=e=>{if(e is LiquidEvent liquid&&liquid.EntityId=="Dynamic"){if(e.Kind==PuzzleEventKind.BodyEnteredLiquid)entered++;if(e.Kind==PuzzleEventKind.BodyExitedLiquid)exited++;}};s.ProcessRules();s.ProcessRules();Assert.AreEqual(1,entered);s.Interactions.SetVisible("Dynamic",false);s.ProcessRules();Assert.AreEqual(1,exited);s.Interactions.SetVisible("Dynamic",true);s.ProcessRules();Assert.AreEqual(2,entered);Assert.Greater(s.Liquids.CalculateBuoyancy("Dynamic").Y,0);Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("Kinematic").Y);Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("Static").Y);s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.DisableGravity,"Dynamic"));Assert.AreEqual(0,s.Liquids.CalculateBuoyancy("Dynamic").Y);s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.SetLinearVelocity,"Dynamic",x:100));Assert.Less(s.Liquids.CalculateBuoyancy("Dynamic").X,0);yield return null;
        }
        [TestCase(5,5,5)] [TestCase(15,20,15)] [TestCase(30,50,30)]
        public void SimultaneousCyclicFlowAndNativeBuoyancyWorkloads(int tankCount,int edgeCount,int bodyCount)
        {
            var tanks=new List<LiquidContainerDefinition>();var bodies=new List<EntityDefinition>();for(var i=0;i<tankCount;i++){var x=(i%10)*110;var y=(i/10)*220-100;tanks.Add(new LiquidContainerDefinition("tank"+i,100,20+i%3*10,x:x,y:y,width:80,height:120));bodies.Add(Body("body"+i,x,y+120*(float)tanks[i].InitialVolume/100));}
            var edges=new List<LiquidConnectionDefinition>();for(var i=0;i<edgeCount;i++)edges.Add(new LiquidConnectionDefinition("edge"+i,"tank"+(i%tankCount),"tank"+((i%tankCount+1+i/tankCount)%tankCount),rate:.2+i%3*.1));
            var d=new LevelDefinition("liquid-workload",1,1,"Liquid workload",bodies,new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),snapTargets:new[]{new SnapTargetDefinition("socket",0,0,10)},physicalMaterials:new[]{new PhysicalMaterialDefinition("wood",0,0)},liquids:new LiquidSystemDefinition(new[]{new LiquidDefinition()},tanks,connections:edges));var s=Open(d,out var a);var dt=d.PhysicsWorld.TimeStep;
            for(var i=0;i<120;i++){a.Step(dt);s.ProcessRules();}double total=0,worst=0,flow=0,buoyancy=0,flowWorst=0,buoyancyWorst=0;var before=GC.GetAllocatedBytesForCurrentThread();GC.KeepAlive(new byte[100000]);var probe=GC.GetAllocatedBytesForCurrentThread()-before;long allocation=0;
            for(var i=0;i<300;i++){before=GC.GetAllocatedBytesForCurrentThread();var start=Stopwatch.GetTimestamp();a.Step(dt);s.ProcessRules();var ms=1000.0*(Stopwatch.GetTimestamp()-start)/Stopwatch.Frequency;allocation+=Math.Max(0,GC.GetAllocatedBytesForCurrentThread()-before);total+=ms;worst=Math.Max(worst,ms);flow+=s.Liquids.LastFlowMilliseconds;buoyancy+=s.Liquids.LastBuoyancyMilliseconds;flowWorst=Math.Max(flowWorst,s.Liquids.LastFlowMilliseconds);buoyancyWorst=Math.Max(buoyancyWorst,s.Liquids.LastBuoyancyMilliseconds);}
            for(var i=0;i<6000;i++)s.Liquids.Step(dt);Assert.IsFalse(s.Liquids.Faulted,s.Liquids.Diagnostic);Assert.That(s.Liquids.ConservationError,Is.EqualTo(0).Within(1e-7));
            TestContext.Out.WriteLine($"LIQUID_WORKLOAD containers={tankCount} connections={edgeCount} bodies={bodyCount} timestep={dt:F8} warmup=120 measured_steps=300 extended_flow_steps=6000 total_mean_ms={total/300:F5} total_worst_ms={worst:F5} flow_mean_ms={flow/300:F5} buoyancy_mean_ms={buoyancy/300:F5} flow_worst_ms={flowWorst:F5} buoyancy_worst_ms={buoyancyWorst:F5} conservation_error={s.Liquids.ConservationError:G8} allocation_probe_bytes={probe} measured_allocated_bytes={allocation}");
        }
    }
}
