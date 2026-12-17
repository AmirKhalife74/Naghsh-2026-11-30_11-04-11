using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Naghsh.Tests
{
    public sealed class PhysicsFoundationTests
    {
        private readonly List<GameSession> sessions=new List<GameSession>();
        [UnitySetUp]public IEnumerator Setup()
        {foreach(var c in UnityEngine.Object.FindObjectsByType<GameplayController>()){c.enabled=false;c.Session.Unload();}yield return null;}
        [UnityTearDown]public IEnumerator Cleanup(){foreach(var s in sessions)s.Dispose();sessions.Clear();yield return null;yield return null;}
        private static EntityDefinition Body(string id,float x,float y,PhysicsBodyMode mode=PhysicsBodyMode.Dynamic,float width=20,float height=20,bool circle=true,bool trigger=false,float mass=1,bool drag=false,bool rotation=false,bool snap=false,bool enabled=true,bool interpolate=false,float velocityX=0,uint mask=uint.MaxValue,PhysicsPoint[] polygon=null)
        {
            var collider=new PhysicsColliderDefinition("shape",polygon!=null?PhysicsColliderKind.Polygon:circle?PhysicsColliderKind.Circle:PhysicsColliderKind.Box,width,height,width/2,points:polygon,isTrigger:trigger,enabled:enabled,collisionMask:mask);
            return new EntityDefinition(id,"piece",x,y,width:width,height:height,interactions:new InteractionDefinition(tap:new TapCapability(),drag:drag?new DragCapability(returnOnInvalidDrop:snap):null,rotation:rotation?new RotationCapability(true,false,45):null,snap:snap?new SnapCapability(new[]{"socket"}):null),
                physics:new PhysicsBodyDefinition(mode,"stone",new[]{collider},mass,gravityScale:mode==PhysicsBodyMode.Dynamic?1:0,gravityEnabled:mode==PhysicsBodyMode.Dynamic,velocityX:velocityX,interpolate:interpolate));
        }
        private GameSession Open(EntityDefinition[] entities,out PuzzlePhysicsAdapter adapter,RuleDefinition[] rules=null,float gravity=-981,PhysicalMaterialDefinition[] materials=null)
        {
            var definition=new LevelDefinition("native-physics",1,1,"Native Physics",entities,new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),
                snapTargets:new[]{new SnapTargetDefinition("socket",50,0,15,lockOnSnap:true)},rules:rules,physicalMaterials:materials??new[]{new PhysicalMaterialDefinition("stone",.6f,0,3)},physicsWorld:new PhysicsWorldDefinition(gravityY:gravity));
            var s=new GameSession();s.Initialize();s.Load(definition);adapter=new PuzzlePhysicsAdapter(s.Physics);s.Start();sessions.Add(s);return s;
        }
        private static void Steps(GameSession s,PuzzlePhysicsAdapter adapter,int count)
        {for(var i=0;i<count;i++){adapter.Step(s.Definition.PhysicsWorld.TimeStep);((ManualGameplayClock)s.Clock).Advance(s.Definition.PhysicsWorld.TimeStep);s.Interactions.EvaluateOverlaps();s.ProcessRules();}}
        [UnityTest]public IEnumerator GravityCollidesWithFloorAndCommitsStateBeforeQueries()
        {
            var original=Physics2D.gravity;
            var s=Open(new[]{Body("ball",0,30,drag:true),Body("floor",0,-100,PhysicsBodyMode.Static,400,20,false)},out var adapter);
            var events=new List<PhysicsContactEvent>();s.EventRaised+=e=>{if(e is PhysicsContactEvent p)events.Add(p);};Steps(s,adapter,120);
            Assert.That(s.State.Entities["ball"].Y,Is.EqualTo(-80).Within(2));Assert.IsTrue(s.Physics.Contacts.Touching("ball","floor"));
            Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.CollisionStarted));Assert.AreEqual(original,Physics2D.gravity);
            Assert.That(adapter.GetBody("ball").position.y*100,Is.EqualTo(s.State.Entities["ball"].Y).Within(.001));
            Assert.IsTrue(s.Interactions.MoveEntity("ball",0,100));Assert.IsFalse(s.Physics.Touching("ball","floor"));Steps(s,adapter,1);Assert.IsFalse(s.Physics.Contacts.Touching("ball","floor"));Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.CollisionEnded));yield return null;
        }
        [UnityTest]public IEnumerator ExactShapeTriggerEntryAndExitUseCommittedPairState()
        {
            var s=Open(new[]{Body("ball",0,100,drag:true),Body("zone",0,0,PhysicsBodyMode.Static,100,50,false,true)},out var adapter,gravity:0);
            var events=new List<PhysicsContactEvent>();s.EventRaised+=e=>{if(e is PhysicsContactEvent p)events.Add(p);};
            s.Interactions.MoveEntity("ball",0,0);Steps(s,adapter,1);Assert.IsTrue(s.Physics.Contacts.Inside("ball","zone"));Assert.IsFalse(s.Physics.Contacts.Touching("ball","zone"));
            s.Interactions.MoveEntity("ball",0,100);Steps(s,adapter,1);Assert.IsFalse(s.Physics.Contacts.Inside("ball","zone"));
            Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.TriggerEntered));Assert.AreEqual(1,events.Count(e=>e.Kind==PuzzleEventKind.TriggerExited));yield return null;
        }
        [UnityTest]public IEnumerator SweptDraggingStopsAtSolidWallAndReleasesWithoutThrowing()
        {
            var s=Open(new[]{Body("ball",0,0,drag:true),Body("wall",100,0,PhysicsBodyMode.Static,20,300,false)},out var adapter,gravity:0);
            s.Interactions.PointerDown("ball",new PointerSample(7,5,0,0));Assert.AreEqual(RigidbodyType2D.Kinematic,adapter.GetBody("ball").bodyType);
            s.Interactions.PointerMove(new PointerSample(7,205,40,.1));Assert.LessOrEqual(s.State.Entities["ball"].X,80.5f);Assert.Greater(s.State.Entities["ball"].X,70);
            var heldY=s.State.Entities["ball"].Y;Steps(s,adapter,30);Assert.That(s.State.Entities["ball"].Y,Is.EqualTo(heldY).Within(.01));
            s.Interactions.PointerUp(new PointerSample(7,205,40,.2));Assert.AreEqual(RigidbodyType2D.Dynamic,adapter.GetBody("ball").bodyType);Assert.Less(s.State.PhysicsBodies["ball"].Speed,.001f);yield return null;
        }
        [UnityTest]public IEnumerator PhysicalRotationSnapLockAndResetRestoreNativeConfiguration()
        {
            var s=Open(new[]{Body("ball",0,0,drag:true,rotation:true,snap:true,velocityX:20)},out var adapter,gravity:0);
            s.Interactions.PointerDown("ball",new PointerSample(1,0,0,0));s.Interactions.PointerUp(new PointerSample(1,0,0,.1));Assert.That(adapter.GetBody("ball").rotation,Is.EqualTo(45).Within(.01));
            s.Interactions.PointerDown("ball",new PointerSample(1,0,0,.2));s.Interactions.PointerUp(new PointerSample(1,50,0,.4));
            Assert.IsTrue(s.State.Entities["ball"].Locked);Assert.AreEqual("socket",s.State.Entities["ball"].SnapTargetId);Assert.AreEqual(RigidbodyType2D.Static,adapter.GetBody("ball").bodyType);
            var old=adapter;var oldBody=adapter.GetBody("ball");s.Reset();adapter=new PuzzlePhysicsAdapter(s.Physics);
            Assert.IsFalse(oldBody.simulated);Assert.AreEqual(0,old.BodyCount);Assert.AreEqual(PhysicsBodyMode.Dynamic,s.State.PhysicsBodies["ball"].Mode);
            Assert.AreEqual(20,s.State.PhysicsBodies["ball"].VelocityX);Assert.IsNull(s.State.Entities["ball"].SnapTargetId);Assert.IsTrue(adapter.GetCollider("ball","shape").enabled);yield return null;
        }
        [UnityTest]public IEnumerator PhysicalInvalidDropAndCancellationRestoreSafeOrigin()
        {
            var s=Open(new[]{Body("ball",0,0,drag:true,snap:true)},out var adapter,gravity:0);
            s.Interactions.PointerDown("ball",new PointerSample(1,0,0,0));s.Interactions.PointerUp(new PointerSample(1,100,0,.2));Assert.That(s.State.Entities["ball"].X,Is.EqualTo(0).Within(.01));
            s.Interactions.PointerDown("ball",new PointerSample(1,0,0,.3));s.Interactions.PointerMove(new PointerSample(1,100,0,.4));s.Interactions.Cancel("Focus lost");
            Assert.That(adapter.GetBody("ball").position.x,Is.EqualTo(0).Within(.001));Assert.IsFalse(s.State.PhysicsBodies["ball"].Held);Assert.AreEqual(PhysicsBodyMode.Dynamic,s.State.PhysicsBodies["ball"].Mode);yield return null;
        }
        [UnityTest]public IEnumerator ColliderFiltersDisabledStateAndMaterialsAreAppliedAndReset()
        {
            var s=Open(new[]{Body("ball",0,0,mask:0),Body("floor",0,-100,PhysicsBodyMode.Static,400,20,false,mask:0)},out var adapter);
            Steps(s,adapter,60);Assert.Less(s.State.Entities["ball"].Y,-200);Assert.IsFalse(s.Physics.Contacts.Touching("ball","floor"));
            Assert.AreEqual(.6f,adapter.GetCollider("ball","shape").sharedMaterial.friction);
            Assert.IsTrue(s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.DisableCollider,"ball",colliderId:"shape")));Assert.IsFalse(adapter.GetCollider("ball","shape").enabled);
            s.Reset();adapter=new PuzzlePhysicsAdapter(s.Physics);Assert.IsTrue(adapter.GetCollider("ball","shape").enabled);Assert.That(adapter.GetBody("ball").mass,Is.EqualTo(1).Within(.001));yield return null;
        }
        [UnityTest]public IEnumerator PolygonGeometryUsesNativePolygonCollider()
        {
            var polygon=new[]{new PhysicsPoint(-80,-10),new PhysicsPoint(80,-10),new PhysicsPoint(0,30)};
            var s=Open(new[]{Body("ball",0,80),Body("polygon",0,0,PhysicsBodyMode.Static,160,40,false,polygon:polygon)},out var adapter);
            Assert.IsInstanceOf<PolygonCollider2D>(adapter.GetCollider("polygon","shape"));var contacts=0;s.EventRaised+=e=>{if(e.Kind==PuzzleEventKind.CollisionStarted)contacts++;};Steps(s,adapter,100);Assert.Greater(contacts,0);yield return null;
        }
        [UnityTest]public IEnumerator PauseCompletionAndCatchupBudgetBoundSimulation()
        {
            var s=Open(new[]{Body("ball",0,0,drag:true)},out var adapter);var y=s.State.Entities["ball"].Y;
            s.Interactions.PointerDown("ball",new PointerSample(1,0,0,0));s.Interactions.PointerMove(new PointerSample(1,50,0,.1));
            s.SetPaused(true);Assert.AreEqual(ActiveGesture.None,s.Interactions.Gesture);Assert.That(s.State.Entities["ball"].X,Is.EqualTo(0).Within(.01));Assert.AreEqual(0,adapter.Advance(100,null));Assert.AreEqual(y,s.State.Entities["ball"].Y);s.SetPaused(false);
            var steps=adapter.Advance(10,null);Assert.LessOrEqual(steps,4);Assert.Greater(adapter.DroppedSeconds,9.8);Assert.Greater(s.State.Entities["ball"].Y,-10);
            s.Complete();var end=s.State.Entities["ball"].Y;adapter.Advance(10,null);Assert.AreEqual(end,s.State.Entities["ball"].Y);yield return null;
        }
        [UnityTest]public IEnumerator InterpolationOnlyChangesPresentationNotCommittedPhysics()
        {
            var s=Open(new[]{Body("ball",0,0,interpolate:true)},out var adapter);
            adapter.Advance(s.Definition.PhysicsWorld.TimeStep*1.5,null);var pose=adapter.RenderPose("ball");Assert.IsTrue(pose.HasValue);
            Assert.Greater(pose.Value.Y,s.State.Entities["ball"].Y);Assert.Less(pose.Value.Y,0);Assert.That(adapter.GetBody("ball").position.y*100,Is.EqualTo(s.State.Entities["ball"].Y).Within(.001));yield return null;
        }
        [UnityTest]public IEnumerator PhysicalContactsCanTriggerAuthoredImpulseRulesAtSafeBoundary()
        {
            var rule=new RuleDefinition("collision-impulse",new EventTriggerDefinition(PuzzleEventKind.CollisionStarted,"ball",otherEntityId:"floor"),new[]{new ActionDefinition(ActionKind.ApplyImpulse,"ball",y:1)});
            var s=Open(new[]{Body("ball",0,0),Body("floor",0,-100,PhysicsBodyMode.Static,400,20,false)},out var adapter,new[]{rule});
            Steps(s,adapter,35);Assert.AreEqual(1,s.State.Rules["collision-impulse"].ExecutionCount);Assert.Greater(s.State.Entities["ball"].Y,-80.5);yield return null;
        }
        [UnityTest]public IEnumerator LevelTransitionDisposesNativeWorldAndRejectsStalePhysicsEvents()
        {
            var s=Open(new[]{Body("ball",0,0)},out var adapter);Steps(s,adapter,5);var generation=s.Generation;var oldPhysics=s.Physics;var body=adapter.GetBody("ball");
            s.Unload();Assert.IsFalse(body.simulated);Assert.AreEqual(0,adapter.BodyCount);Assert.IsTrue(oldPhysics.Disposed);Assert.IsFalse(s.Publish(new PhysicsBodyModeChangedEvent("native-physics","ball",PhysicsBodyMode.Dynamic,PhysicsBodyMode.Static),generation));
            adapter.Advance(1,null);yield return null;yield return null;Assert.IsTrue(body==null);
        }
        [TestCase(10)] [TestCase(25)] [TestCase(50)]
        public void MeasureNativePhysicsWorkloads(int count)
        {
            var entities=new List<EntityDefinition>();entities.Add(Body("floor",0,-100,PhysicsBodyMode.Static,600,20,false));
            for(var i=0;i<count;i++)entities.Add(Body("b"+i,(i%10-4.5f)*24,30+(i/10)*24,width:14,height:14));
            var s=Open(entities.ToArray(),out var adapter);Steps(s,adapter,120);var watch=Stopwatch.StartNew();Steps(s,adapter,300);watch.Stop();
            Assert.IsFalse(s.Physics.Faulted);TestContext.Out.WriteLine($"PHYSICS_WORKLOAD bodies={count} steps=300 timestep={s.Definition.PhysicsWorld.TimeStep:F8} elapsed_ms={watch.Elapsed.TotalMilliseconds:F3} ms_per_step={watch.Elapsed.TotalMilliseconds/300:F4} logical_pairs={s.Physics.Contacts.LogicalPairCount}");
        }
    }
}
