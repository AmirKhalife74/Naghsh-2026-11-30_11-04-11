using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using NUnit.Framework;
namespace Naghsh.Tests
{
    public sealed class PhysicsDomainTests
    {
        private static PhysicsBodyDefinition Body(PhysicsBodyMode mode=PhysicsBodyMode.Dynamic,float mass=1,bool materialMass=false,PhysicsColliderDefinition[] colliders=null,bool freezeRotation=false,float velocity=0)=>new PhysicsBodyDefinition(mode,"stone",colliders??new[]{new PhysicsColliderDefinition("shape",PhysicsColliderKind.Circle,radius:10)},mass,materialMass,gravityScale:mode==PhysicsBodyMode.Dynamic?1:0,gravityEnabled:mode==PhysicsBodyMode.Dynamic,freezeRotation:freezeRotation,velocityX:velocity);
        private static EntityDefinition E(string id="ball",PhysicsBodyDefinition body=null,bool drag=false,bool rotate=false)=>new EntityDefinition(id,"piece",interactions:new InteractionDefinition(tap:new TapCapability(),drag:drag?new DragCapability():null,rotation:rotate?new RotationCapability(true,false):null),physics:body??Body());
        private static LevelDefinition Level(EntityDefinition[] entities=null,RuleDefinition[] rules=null,PhysicalMaterialDefinition[] materials=null,PhysicsWorldDefinition world=null)=>new LevelDefinition("physics",1,1,"Physics",entities??new[]{E()},new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),rules:rules,physicalMaterials:materials??new[]{new PhysicalMaterialDefinition("stone",.6f,.1f,3)},physicsWorld:world);
        private static GameSession Session(LevelDefinition level=null){var s=new GameSession();s.Initialize();s.Load(level??Level());s.Start();return s;}
        private sealed class Driver:IPhysicsDriver
        {
            public bool Disposed;public int PoseCalls;public PhysicsBodyMode Mode;public PhysicsCommand LastCommand;public PhysicsSnapshot Pose;
            public bool QueryShapes(string first,string second,bool trigger)=>false;
            public bool SetMode(string id,PhysicsBodyMode mode,bool held){Mode=mode;return !Disposed;}
            public bool TryPose(string id,float x,float y,float angle,bool exact,out PhysicsSnapshot result){PoseCalls++;Pose=result=new PhysicsSnapshot(x,y,angle);return !Disposed;}
            public bool Execute(PhysicsCommand c,out PhysicsSnapshot result){LastCommand=c;result=Pose;return !Disposed;}
            public void Dispose()=>Disposed=true;
        }
        [TestCase("mass","mass")] [TestCase("numeric","finite")] [TestCase("material","missing physical material")]
        [TestCase("geometry","box dimensions")] [TestCase("polygon","malformed polygon")]
        [TestCase("filter","collision layer")] [TestCase("asymmetric","symmetric")] [TestCase("rotation","manual rotation")]
        [TestCase("drag","physics dragging")] [TestCase("velocity","zero initial velocity")] [TestCase("world","Physics world")]
        public void InvalidDefinitionsFailBeforeReplacingExistingState(string variant,string fragment)
        {
            var entities=new[]{E()};var world=new PhysicsWorldDefinition();
            switch(variant)
            {
                case "mass":entities=new[]{E(body:Body(mass:0))};break;
                case "numeric":entities=new[]{E(body:new PhysicsBodyDefinition(PhysicsBodyMode.Dynamic,"stone",new[]{new PhysicsColliderDefinition("s")},linearDamping:float.NaN))};break;
                case "material":entities=new[]{E(body:new PhysicsBodyDefinition(PhysicsBodyMode.Dynamic,"missing",new[]{new PhysicsColliderDefinition("s")}))};break;
                case "geometry":entities=new[]{E(body:Body(colliders:new[]{new PhysicsColliderDefinition("s",width:0)}))};break;
                case "polygon":entities=new[]{E(body:Body(colliders:new[]{new PhysicsColliderDefinition("s",PhysicsColliderKind.Polygon,points:new[]{new PhysicsPoint(-10,-10),new PhysicsPoint(10,10),new PhysicsPoint(-10,10),new PhysicsPoint(10,-10)})}))};break;
                case "filter":entities=new[]{E(body:Body(colliders:new[]{new PhysicsColliderDefinition("s",layer:32)}))};break;
                case "asymmetric":entities=new[]{E(body:Body(colliders:new[]{new PhysicsColliderDefinition("s",collisionMask:0)})),E("other")};break;
                case "rotation":entities=new[]{E(body:Body(colliders:new[]{new PhysicsColliderDefinition("s")}),rotate:true)};break;
                case "drag":entities=new[]{E(body:Body(PhysicsBodyMode.Static),drag:true)};break;
                case "velocity":entities=new[]{E(body:Body(PhysicsBodyMode.Static,velocity:10))};break;
                case "world":world=new PhysicsWorldDefinition(timeStep:1);break;
            }
            var invalid=Level(entities,world:world);Assert.That(LevelValidator.Validate(invalid),Has.Some.Contains(fragment));
            using(var s=Session()){var old=s.State;Assert.Throws<ArgumentException>(()=>s.Load(invalid));Assert.AreSame(old,s.State);}
        }
        [TestCase(-1,0,1)] [TestCase(.5f,2,1)] [TestCase(.5f,.5f,0)]
        public void MaterialPresetsValidateFrictionRestitutionAndDefaultMass(float friction,float restitution,float mass)
        {Assert.That(LevelValidator.Validate(Level(materials:new[]{new PhysicalMaterialDefinition("stone",friction,restitution,mass)})),Has.Some.Contains("Material"));}
        [Test] public void MaterialMassAndImmutableColliderGeometryAreIsolated()
        {
            var points=new[]{new PhysicsPoint(-10,-10),new PhysicsPoint(10,-10),new PhysicsPoint(0,10)};
            var collider=new PhysicsColliderDefinition("s",PhysicsColliderKind.Polygon,points:points);points[0]=new PhysicsPoint(999,999);
            Assert.AreEqual(-10,collider.Points[0].X);
            using(var s=Session(Level(new[]{E(body:Body(materialMass:true,colliders:new[]{collider}))})))Assert.AreEqual(3,s.State.PhysicsBodies["ball"].Mass);
        }
        [Test] public void ColliderPairsDeduplicateBothCallbacksAndMultipleShapes()
        {
            var tracker=new PhysicsContacts(8);var events=new List<PuzzleEvent>();tracker.BeginStep();
            tracker.Observe(new PhysicsContactObservation(1,2,"a","b",false,false));tracker.Observe(new PhysicsContactObservation(2,1,"b","a",false,false));
            tracker.Observe(new PhysicsContactObservation(3,2,"a","b",false,false));tracker.Commit("level",events.Add);
            Assert.AreEqual(2,tracker.ColliderPairCount);Assert.AreEqual(1,tracker.LogicalPairCount);Assert.AreEqual(1,events.Count);Assert.AreEqual(PuzzleEventKind.CollisionStarted,events[0].Kind);
            tracker.BeginStep();tracker.Observe(new PhysicsContactObservation(3,2,"a","b",false,false));tracker.Commit("level",events.Add);Assert.AreEqual(1,events.Count);
            tracker.BeginStep();tracker.Commit("level",events.Add);Assert.AreEqual(2,events.Count);Assert.AreEqual(PuzzleEventKind.CollisionEnded,events[1].Kind);
        }
        [Test] public void TriggerDirectionContactPayloadAndPairLimitAreExplicit()
        {
            var tracker=new PhysicsContacts(1);var events=new List<PuzzleEvent>();tracker.BeginStep();
            Assert.IsTrue(tracker.Observe(new PhysicsContactObservation(2,1,"zone","ball",true,false,12,34,1,0,10,20)));
            Assert.IsFalse(tracker.Observe(new PhysicsContactObservation(3,4,"a","b",false,false)));tracker.Commit("p",events.Add);
            Assert.IsTrue(tracker.Inside("ball","zone"));Assert.IsFalse(tracker.Inside("zone","ball"));Assert.IsFalse(tracker.Touching("ball","zone"));
            var e=(PhysicsContactEvent)events[0];Assert.AreEqual("ball",e.EntityId);Assert.AreEqual("zone",e.OtherEntityId);Assert.AreEqual(12,e.PointX);Assert.AreEqual(-10,e.RelativeVelocityX);
        }
        [Test] public void PointerAndRulePoseCommandsRouteThroughDriverAndNativeCommitsNeverRouteBack()
        {
            using(var s=Session(Level(new[]{E(drag:true)})))
            {
                var driver=new Driver();s.Physics.Attach(driver);s.Interactions.MoveEntity("ball",50,20);Assert.AreEqual(1,driver.PoseCalls);Assert.AreEqual(50,s.State.Entities["ball"].X);
                s.Physics.Contacts.BeginStep();s.Physics.CommitBody("ball",new PhysicsSnapshot(60,10,5,20,-10),true);s.Physics.FinishStep(s.Generation);
                Assert.AreEqual(1,driver.PoseCalls);Assert.AreEqual(60,s.State.Entities["ball"].X);Assert.AreEqual(20,s.State.PhysicsBodies["ball"].VelocityX);
            }
        }
        [Test] public void OwnershipChangesAndNoThrowReleaseAreConsistent()
        {
            using(var s=Session(Level(new[]{E(drag:true)})))
            {
                var driver=new Driver();s.Physics.Attach(driver);
                Assert.IsTrue(s.Interactions.PointerDown("ball",new PointerSample(1,5,0,0)));Assert.AreEqual(PhysicsBodyMode.Kinematic,s.State.PhysicsBodies["ball"].Mode);
                s.Interactions.PointerMove(new PointerSample(1,55,0,.1));Assert.AreEqual(50,s.State.Entities["ball"].X);
                Assert.IsFalse(s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.ApplyImpulse,"ball",1,0)));
                s.Interactions.PointerUp(new PointerSample(1,55,0,.2));Assert.AreEqual(PhysicsBodyMode.Dynamic,s.State.PhysicsBodies["ball"].Mode);Assert.AreEqual(0,s.State.PhysicsBodies["ball"].Speed);
                s.Interactions.SetLocked("ball",true);Assert.AreEqual(PhysicsBodyMode.Static,s.State.PhysicsBodies["ball"].Mode);s.Interactions.SetLocked("ball",false);Assert.AreEqual(PhysicsBodyMode.Dynamic,s.State.PhysicsBodies["ball"].Mode);
            }
        }
        [TestCase(PhysicsBodyMode.Static,PhysicsCommandKind.ApplyForce,false)] [TestCase(PhysicsBodyMode.Kinematic,PhysicsCommandKind.ApplyImpulse,false)]
        [TestCase(PhysicsBodyMode.Dynamic,PhysicsCommandKind.ApplyImpulse,true)] [TestCase(PhysicsBodyMode.Kinematic,PhysicsCommandKind.SetLinearVelocity,true)]
        [TestCase(PhysicsBodyMode.Static,PhysicsCommandKind.EnableGravity,false)] [TestCase(PhysicsBodyMode.Dynamic,PhysicsCommandKind.Sleep,true)]
        public void CommandCompatibilityIsValidated(PhysicsBodyMode mode,PhysicsCommandKind command,bool expected)
        {Assert.AreEqual(expected,PhysicsSystem.Compatible(Body(mode),command));}
        [Test] public void ResetDisposesDriverRestoresBodiesAndRejectsStaleWork()
        {
            using(var s=Session(Level(new[]{E(drag:true)})))
            {
                var old=s.Physics;var driver=new Driver();old.Attach(driver);old.Execute(new PhysicsCommand(PhysicsCommandKind.DisableGravity,"ball"));old.Execute(new PhysicsCommand(PhysicsCommandKind.DisableCollider,"ball",colliderId:"shape"));
                Assert.IsFalse(old.BeginHold("ball"));old.Execute(new PhysicsCommand(PhysicsCommandKind.EnableCollider,"ball",colliderId:"shape"));
                s.Interactions.PointerDown("ball",new PointerSample(1,0,0,0));s.Interactions.PointerMove(new PointerSample(1,30,0,.1));var generation=s.Generation;s.Reset();
                Assert.IsTrue(driver.Disposed);Assert.IsFalse(old.Execute(new PhysicsCommand(PhysicsCommandKind.Wake,"ball")));Assert.IsFalse(s.Publish(new PhysicsBodyModeChangedEvent("physics","ball",PhysicsBodyMode.Dynamic,PhysicsBodyMode.Static),generation));
                Assert.AreEqual(0,s.State.Entities["ball"].X);Assert.IsTrue(s.State.PhysicsBodies["ball"].GravityEnabled);Assert.IsTrue(s.State.PhysicsBodies["ball"].CollidersEnabled["shape"]);Assert.AreEqual(0,s.Physics.Contacts.LogicalPairCount);
            }
        }
        [Test] public void RulesQueryCommittedContactsModesMassSpeedAndMaterials()
        {
            var conditions=new ConditionDefinition(ConditionKind.All,children:new[]{new ConditionDefinition(ConditionKind.PhysicsTouching,"ball","floor"),new ConditionDefinition(ConditionKind.PhysicsMode,"ball",bodyMode:PhysicsBodyMode.Dynamic),new ConditionDefinition(ConditionKind.PhysicsMass,"ball",number:1),new ConditionDefinition(ConditionKind.PhysicsSpeed,"ball",number:10),new ConditionDefinition(ConditionKind.PhysicsMaterial,"ball",referenceId:"stone")});
            var rule=new RuleDefinition("reveal",new EventTriggerDefinition(PuzzleEventKind.CollisionStarted,"ball",otherEntityId:"floor"),new[]{new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S")},conditions);
            using(var s=Session(Level(new[]{E(),E("floor",Body(PhysicsBodyMode.Static))},new[]{rule})))
            {
                var observed=false;s.EventRaised+=e=>{if(e is EntityMovedEvent)observed=s.Physics.Contacts.Touching("ball","floor");};
                s.Physics.Contacts.BeginStep();s.Physics.Contacts.Observe(new PhysicsContactObservation(1,2,"ball","floor",false,false));
                s.Physics.CommitBody("ball",new PhysicsSnapshot(1,0,0,10,0),true);s.Physics.FinishStep(s.Generation);Assert.IsTrue(observed);
                s.ProcessRules();Assert.Contains("S",s.State.RevealedSymbols);
            }
        }
        [Test] public void PhysicsActionsUseExistingFailureSemantics()
        {
            var rule=new RuleDefinition("physics",new EventTriggerDefinition(PuzzleEventKind.EntityTapped,"ball"),new[]{new ActionDefinition(ActionKind.FreezeBody,"ball"),new ActionDefinition(ActionKind.ApplyImpulse,"ball",x:1),new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S")});
            using(var s=Session(Level(rules:new[]{rule})))
            {
                s.Physics.Attach(new Driver());s.Publish(new EntityTappedEvent("physics","ball"),s.Generation);s.ProcessRules();
                Assert.IsTrue(s.State.PhysicsBodies["ball"].Frozen);Assert.IsEmpty(s.State.RevealedSymbols);StringAssert.Contains("Action 1",s.Rules.LastDiagnostic);
            }
        }
        [Test] public void PhysicsEventFiltersUseStableIdsModesAndRelativeSpeed()
        {
            var mode=new PhysicsBodyModeChangedEvent("physics","ball",PhysicsBodyMode.Dynamic,PhysicsBodyMode.Kinematic);
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.PhysicsBodyModeChanged,entityId:"ball",bodyMode:PhysicsBodyMode.Kinematic),mode));
            Assert.IsFalse(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.PhysicsBodyModeChanged,entityId:"ball",bodyMode:PhysicsBodyMode.Static),mode));
            var contact=new PhysicsContactEvent(PuzzleEventKind.CollisionStarted,"physics","ball","floor",false,false,1,2,0,1,30,40);
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.CollisionStarted,entityId:"ball",otherEntityId:"floor",number:49,comparison:ComparisonOperator.Greater),contact));
        }
        [Test] public void FaultsRetainCommittedQueriesAndRejectNewCommandsUntilReset()
        {
            using(var s=Session(Level(new[]{E(),E("floor",Body(PhysicsBodyMode.Static))})))
            {
                s.Physics.Attach(new Driver());s.Physics.Contacts.BeginStep();s.Physics.Contacts.Observe(new PhysicsContactObservation(1,2,"ball","floor",false,false));s.Physics.Contacts.Commit(s.State.LevelId,_=>{});
                s.Physics.Fail("native query limit");Assert.IsTrue(s.Physics.Touching("ball","floor"));
                Assert.IsFalse(s.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.ApplyImpulse,"ball",1,0)));
                var x=s.State.Entities["ball"].X;s.Physics.CommitBody("ball",new PhysicsSnapshot(float.NaN,0,0),true);Assert.AreEqual(x,s.State.Entities["ball"].X);
                s.Physics.CommitBody("ball",new PhysicsSnapshot(100,100,0),true);Assert.AreEqual(x,s.State.Entities["ball"].X);
                s.Reset();Assert.IsFalse(s.Physics.Faulted);Assert.AreEqual(0,s.Physics.Contacts.LogicalPairCount);
            }
        }
        [Test] public void PhysicsDiagnosticsCannotTriggerRules()
        {Assert.IsFalse(RuleEventMatcher.IsTriggerable(PuzzleEventKind.PhysicsDiagnostic));}
    }
}
