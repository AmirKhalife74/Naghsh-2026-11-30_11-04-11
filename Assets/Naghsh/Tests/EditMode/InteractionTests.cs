using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using NUnit.Framework;
namespace Naghsh.Tests
{
    public sealed class InteractionTests
    {
        private static EntityDefinition Entity(string id = "e", InteractionDefinition config = null, float x = 0, float y = 0,
            float rotation = 0, string logical = "", string initialTarget = null, bool locked = false, float width = 100, float height = 100) =>
            new EntityDefinition(id, "piece", x, y, rotation: rotation, width: width, height: height,
                initialLogicalState: logical, initiallyLocked: locked, initialSnapTargetId: initialTarget, interactions: config);
        private static LevelDefinition Level(EntityDefinition[] entities, params SnapTargetDefinition[] targets) =>
            new LevelDefinition("test",1,1,"Test",entities,new[] { new SymbolDefinition("a","A") },new AnswerDefinition(new[] { "a" }),snapTargets:targets);
        private static GameSession Session(EntityDefinition[] entities, params SnapTargetDefinition[] targets)
        { var s = new GameSession(); s.Initialize(); s.Load(Level(entities,targets)); s.Start(); return s; }
        private static PointerSample P(float x, float y = 0, double time = 0, int id = 1) => new PointerSample(id,x,y,time);
        private static InteractionDefinition DragSnap(bool returnOnInvalid = false) => new InteractionDefinition(
            drag: new DragCapability(returnOnInvalidDrop:returnOnInvalid), rotation: new RotationCapability(onTap:true,continuous:false),
            tap:new TapCapability(), snap:new SnapCapability(new[] { "t" }));

        [TestCase(5,.2,true,false)] [TestCase(20,.2,false,true)] [TestCase(5,1,false,false)] [TestCase(12,.2,true,false)]
        public void TapAndDragAreExclusive(float movement, double duration, bool tapped, bool dragged)
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(tap:new TapCapability(),drag:new DragCapability())) }))
            {
                var events = new List<PuzzleEvent>(); s.EventRaised += events.Add;
                s.Interactions.PointerDown("e",P(0)); s.Interactions.PointerUp(P(movement,time:duration));
                Assert.AreEqual(tapped,events.Any(e => e is EntityTappedEvent)); Assert.AreEqual(dragged,events.Any(e => e is DragStartedEvent));
                Assert.AreEqual(dragged,events.Any(e => e is DragEndedEvent));
            }
        }
        [Test] public void ReturningPointerDoesNotTurnDragIntoTap()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(tap:new TapCapability(),drag:new DragCapability())) }))
            {
                var taps = 0; s.EventRaised += e => { if (e is EntityTappedEvent) taps++; };
                s.Interactions.PointerDown("e",P(0)); s.Interactions.PointerMove(P(50,time:.1)); s.Interactions.PointerUp(P(0,time:.2)); Assert.AreEqual(0,taps);
            }
        }
        [TestCase(MovementAxis.Free,40,30)] [TestCase(MovementAxis.Horizontal,40,0)] [TestCase(MovementAxis.Vertical,0,30)]
        public void CommandsEnforceAxesAndBounds(MovementAxis axis, float expectedX, float expectedY)
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(axis,new MovementBounds(-40,40,-30,30)))) }))
            { Assert.IsTrue(s.Interactions.MoveEntity("e",100,100)); Assert.AreEqual(expectedX,s.State.Entities["e"].X); Assert.AreEqual(expectedY,s.State.Entities["e"].Y); }
        }
        [Test] public void DragPreservesPointerOffsetAndCapturesOnePointer()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(drag:new DragCapability()),x:50,y:20) }))
            {
                Assert.IsTrue(s.Interactions.PointerDown("e",P(60,30)));
                Assert.IsFalse(s.Interactions.PointerDown("e",P(70,30,id:2)));
                Assert.IsFalse(s.Interactions.PointerMove(P(100,50,time:.1,id:2)));
                s.Interactions.PointerMove(P(100,50,time:.1)); Assert.AreEqual(90,s.State.Entities["e"].X); Assert.AreEqual(40,s.State.Entities["e"].Y);
                Assert.IsFalse(s.Interactions.PointerUp(P(100,50,time:.2,id:2))); Assert.AreEqual(ActiveGesture.Dragging,s.Interactions.Gesture);
                s.Interactions.PointerUp(P(100,50,time:.2)); Assert.AreEqual(ActiveGesture.None,s.Interactions.Gesture);
            }
        }
        [TestCase(-10,350)] [TestCase(360,0)] [TestCase(725,5)] [TestCase(-725,355)]
        public void AnglesNormalize(float angle,float expected) => Assert.AreEqual(expected,InteractionMath.NormalizeAngle(angle));
        [TestCase(14,30,0)] [TestCase(16,30,30)] [TestCase(355,30,0)] [TestCase(-10,45,0)]
        public void AngleSnappingWraps(float angle,float step,float expected) => Assert.AreEqual(expected,InteractionMath.SnapAngle(angle,step));
        [Test] public void ContinuousRotationCrossesWrapWithoutJumpAndSnapsOnRelease()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(rotation:new RotationCapability(snapIncrement:30))) }))
            {
                var before = P(-98.4808f,17.3648f); var after = P(-98.4808f,-17.3648f,.1);
                s.Interactions.PointerDown("e",before); s.Interactions.PointerMove(after);
                Assert.That(s.State.Entities["e"].Rotation,Is.EqualTo(20).Within(.01));
                s.Interactions.PointerUp(P(after.X,after.Y,.2)); Assert.That(s.State.Entities["e"].Rotation,Is.EqualTo(30).Within(.01));
            }
        }
        [Test] public void RotationConstraintsDoNotWrapAcrossForbiddenArc()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(rotation:new RotationCapability(constrained:true,maxAngle:270)),rotation:270) }))
            {
                s.Interactions.PointerDown("e",P(100)); s.Interactions.PointerMove(P(0,100,.1));
                Assert.AreEqual(270,s.State.Entities["e"].Rotation);
                s.Interactions.RotateEntity("e",350); Assert.AreEqual(0,s.State.Entities["e"].Rotation);
            }
        }
        [Test] public void ExplicitPreferenceResolvesDragVersusRotation()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(),rotation:new RotationCapability(),gesture:GesturePreference.Rotate)) }))
            {
                s.Interactions.PointerDown("e",P(100)); s.Interactions.PointerUp(P(0,100,.2));
                Assert.AreEqual(90,s.State.Entities["e"].Rotation); Assert.AreEqual(0,s.State.Entities["e"].X);
            }
        }
        [Test] public void TapCanRotateAndToggleWithTypedPayloads()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(tap:new TapCapability(),rotation:new RotationCapability(true,false,90),toggle:new ToggleCapability(new[] { "off","on" })),logical:"off") }))
            {
                var events = new List<PuzzleEvent>(); s.EventRaised += events.Add;
                s.Interactions.PointerDown("e",P(0)); s.Interactions.PointerUp(P(0,time:.1));
                Assert.AreEqual(90,s.State.Entities["e"].Rotation); Assert.AreEqual("on",s.State.Entities["e"].LogicalState);
                var change = events.OfType<EntityStateChangedEvent>().Single(); Assert.AreEqual("off",change.PreviousState); Assert.AreEqual("on",change.State); Assert.AreEqual("e",change.EntityId); Assert.AreEqual("test",change.LevelId);
                Assert.AreEqual(0,events.OfType<EntityRotatedEvent>().Single().PreviousAngle);
                s.Interactions.ToggleEntity("e"); Assert.AreEqual("off",s.State.Entities["e"].LogicalState); Assert.IsFalse(s.Interactions.ChangeEntityState("e","unknown"));
            }
        }
        [TestCase(20,10,true)] [TestCase(20.01f,10,false)] [TestCase(20,10.01f,false)] [TestCase(0,350,true)]
        public void SnappingUsesInclusiveDistanceAndCircularAngleTolerances(float x,float angle,bool expected)
        {
            using (var s = Session(new[] { Entity(config:DragSnap(),x:x,rotation:angle) },new SnapTargetDefinition("t",0,0,20,0,10)))
            { Assert.AreEqual(expected,s.Interactions.SnapEntity("e","t")); if (expected) { Assert.AreEqual(0,s.State.Entities["e"].X); Assert.AreEqual(0,s.State.Entities["e"].Rotation); } }
        }
        [TestCase(true,false)] [TestCase(false,true)]
        public void SnapOccupancyIsDerivedFromRuntimeMembership(bool exclusive,bool secondAccepted)
        {
            using (var s = Session(new[] { Entity("one",DragSnap()), Entity("two",DragSnap()) },new SnapTargetDefinition("t",0,0,exclusive:exclusive)))
            {
                s.Interactions.SnapEntity("one","t"); Assert.IsTrue(s.Interactions.IsTargetOccupied("t"));
                Assert.AreEqual(secondAccepted,s.Interactions.SnapEntity("two","t"));
                s.Interactions.UnsnapEntity("one"); if (exclusive) Assert.IsFalse(s.Interactions.IsTargetOccupied("t"));
                Assert.IsTrue(s.Interactions.SnapEntity("two","t"));
            }
        }
        [Test] public void LockOnSnapBlocksAllInteractionCommands()
        {
            using (var s = Session(new[] { Entity(config:DragSnap()) },new SnapTargetDefinition("t",0,0,lockOnSnap:true)))
            {
                var events = new List<PuzzleEvent>(); s.EventRaised += events.Add;
                Assert.IsTrue(s.Interactions.SnapEntity("e","t")); Assert.IsTrue(s.State.Entities["e"].Locked);
                Assert.IsFalse(s.Interactions.MoveEntity("e",10,0)); Assert.IsFalse(s.Interactions.RotateEntity("e",90));
                Assert.IsFalse(s.Interactions.UnsnapEntity("e")); Assert.IsFalse(s.Interactions.PointerDown("e",P(0)));
                Assert.IsTrue(events.OfType<EntitySnappedEvent>().Single().Locked); Assert.AreEqual("t",events.OfType<EntitySnappedEvent>().Single().TargetId);
                s.Reset(); Assert.IsFalse(s.State.Entities["e"].Locked); Assert.IsFalse(s.Interactions.IsTargetOccupied("t"));
            }
        }
        [Test] public void InvalidDropReturnsToOriginWithoutTap()
        {
            using (var s = Session(new[] { Entity(config:DragSnap(true),x:80) },new SnapTargetDefinition("t",0,0,20)))
            {
                DragEndedEvent ended = null; s.EventRaised += e => { if (e is DragEndedEvent d) ended = d; };
                s.Interactions.PointerDown("e",P(80)); s.Interactions.PointerUp(P(150,time:.2));
                Assert.AreEqual(80,s.State.Entities["e"].X); Assert.IsFalse(ended.DropAccepted);
            }
        }
        [Test] public void CancelRestoresPoseAndOriginalSnapMembership()
        {
            using (var s = Session(new[] { Entity(config:DragSnap(),initialTarget:"t") },new SnapTargetDefinition("t",0,0)))
            {
                InteractionCancelledEvent cancelled = null; s.EventRaised += e => { if (e is InteractionCancelledEvent c) cancelled = c; };
                s.Interactions.PointerDown("e",P(0)); s.Interactions.PointerMove(P(100,time:.1)); Assert.IsNull(s.State.Entities["e"].SnapTargetId);
                s.Interactions.Cancel("Focus lost"); Assert.AreEqual(0,s.State.Entities["e"].X); Assert.AreEqual("t",s.State.Entities["e"].SnapTargetId);
                Assert.AreEqual("Focus lost",cancelled.Reason); Assert.AreEqual(ActiveGesture.None,s.Interactions.Gesture);
            }
        }
        [Test] public void ResetDisposesCaptureAndRestoresOriginalRotationLogicalLockAndOccupancy()
        {
            var config = new InteractionDefinition(drag:new DragCapability(),rotation:new RotationCapability(),toggle:new ToggleCapability(new[] { "off","on" },false),snap:new SnapCapability(new[] { "t" }),gesture:GesturePreference.Drag);
            using (var s = Session(new[] { Entity(config:config,rotation:30,logical:"off"),Entity("locked",locked:true) },new SnapTargetDefinition("t",0,0)))
            {
                var old = s.Interactions; var cancelled = 0; s.EventRaised += e => { if (e is InteractionCancelledEvent) cancelled++; };
                old.RotateEntity("e",90); old.ChangeEntityState("e","on"); old.SnapEntity("e","t");
                old.PointerDown("e",P(0)); old.PointerMove(P(100,time:.1)); s.Reset();
                Assert.AreEqual(1,cancelled); Assert.AreEqual(ActiveGesture.None,s.Interactions.Gesture); Assert.IsFalse(old.MoveEntity("e",999,0));
                var current = s.State.Entities["e"]; Assert.AreEqual(0,current.X); Assert.AreEqual(30,current.Rotation); Assert.AreEqual("off",current.LogicalState); Assert.IsNull(current.SnapTargetId);
                Assert.IsTrue(s.State.Entities["locked"].Locked); Assert.IsFalse(s.Interactions.IsTargetOccupied("t"));
            }
        }
        [Test] public void InitiallySnappedOccupancyAndLockAreRestored()
        {
            using (var s = Session(new[] { Entity(config:DragSnap(),initialTarget:"t") },new SnapTargetDefinition("t",10,20,rotation:45,lockOnSnap:true)))
            { s.Reset(); var e = s.State.Entities["e"]; Assert.AreEqual(10,e.X); Assert.AreEqual(20,e.Y); Assert.AreEqual(45,e.Rotation); Assert.IsTrue(e.Locked); Assert.IsTrue(s.Interactions.IsTargetOccupied("t")); }
        }
        [Test] public void OverlapUsesAabbAreaAndEmitsOnlyTransitions()
        {
            using (var s = Session(new[] { Entity("a",new InteractionDefinition(drag:new DragCapability(),overlap:new OverlapCapability(.5f))),Entity("b",x:50) }))
            {
                Assert.That(s.Interactions.QueryOverlap("a","b"),Is.EqualTo(.5f).Within(.001));
                var events = new List<OverlapChangedEvent>(); s.EventRaised += e => { if (e is OverlapChangedEvent o) events.Add(o); };
                s.Interactions.MoveEntity("a",-1,0); Assert.AreEqual(PuzzleEventKind.OverlapEnded,events.Single().Kind);
                s.Interactions.MoveEntity("a",0,0); Assert.AreEqual(2,events.Count); Assert.AreEqual("b",events[1].OtherEntityId); Assert.AreEqual(.5f,events[1].Ratio);
                s.Interactions.EvaluateOverlaps(); Assert.AreEqual(2,events.Count);
                s.State.Entities["a"].Visible = false; s.Interactions.EvaluateOverlaps(); Assert.AreEqual(3,events.Count);
            }
        }
        [Test] public void RotationReevaluatesRotatedBoundsOverlap()
        {
            using (var s = Session(new[] { Entity("a",new InteractionDefinition(rotation:new RotationCapability(),overlap:new OverlapCapability(.1f)),width:200,height:40),Entity("b",x:90,width:40,height:40) }))
            { Assert.Greater(s.Interactions.QueryOverlap("a","b"),0); s.Interactions.RotateEntity("a",90); Assert.AreEqual(0,s.Interactions.QueryOverlap("a","b")); }
        }
        [Test] public void CommandsRejectNonfiniteValuesAndUnknownEntities()
        {
            using (var s = Session(new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(),rotation:new RotationCapability(),gesture:GesturePreference.Drag)) }))
            { Assert.IsFalse(s.Interactions.MoveEntity("e",float.NaN,0)); Assert.IsFalse(s.Interactions.RotateEntity("e",float.PositiveInfinity)); Assert.IsFalse(s.Interactions.MoveEntity("missing",0,0)); }
        }
        [Test] public void AuthoredInteractionSnapshotCopiesCollections()
        {
            var authored = new AuthoredInteractions { toggleable = true, states = new List<string> { "a","b" },snappable = true,snapTargetIds = new List<string> { "t" } };
            var snapshot = authored.Snapshot(); authored.states[0] = "changed"; authored.snapTargetIds.Clear();
            Assert.AreEqual("a",snapshot.Toggle.States[0]); Assert.AreEqual("t",snapshot.Snap.TargetIds[0]);
        }
        [TestCase("bounds","bounds")] [TestCase("rotation","constraints")] [TestCase("tolerance","tolerances")]
        [TestCase("duplicate","Duplicate snap")] [TestCase("missing","missing snap target")] [TestCase("reference","unknown entity")]
        [TestCase("conflict","explicit Drag or Rotate")] [TestCase("toggle","toggle states")] [TestCase("overlap","overlap threshold")]
        [TestCase("occupancy","already occupied")] [TestCase("axis","movement axis")] [TestCase("unsupported","unsupported gesture")]
        public void InvalidConfigurationsProduceActionableErrors(string variant,string fragment)
        {
            var entities = new[] { Entity(config:DragSnap()) }; var targets = new[] { new SnapTargetDefinition("t",0,0) };
            switch (variant)
            {
                case "bounds": entities = new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(bounds:new MovementBounds(2,1,0,1)))) }; break;
                case "rotation": entities = new[] { Entity(config:new InteractionDefinition(rotation:new RotationCapability(constrained:true,minAngle:180,maxAngle:90))) }; break;
                case "tolerance": targets = new[] { new SnapTargetDefinition("t",0,0,-1) }; break;
                case "duplicate": targets = new[] { targets[0],targets[0] }; break;
                case "missing": targets = Array.Empty<SnapTargetDefinition>(); break;
                case "reference": targets = new[] { new SnapTargetDefinition("t",0,0,entityIds:new[] { "unknown" }) }; break;
                case "conflict": entities = new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(),rotation:new RotationCapability())) }; break;
                case "toggle": entities = new[] { Entity(config:new InteractionDefinition(toggle:new ToggleCapability(new[] { "a","a" },false)),logical:"a") }; break;
                case "overlap": entities = new[] { Entity(config:new InteractionDefinition(overlap:new OverlapCapability(2))) }; break;
                case "occupancy": entities = new[] { Entity("one",DragSnap(),initialTarget:"t"),Entity("two",DragSnap(),initialTarget:"t") }; break;
                case "axis": entities = new[] { Entity(config:new InteractionDefinition(drag:new DragCapability(MovementAxis.Horizontal),snap:new SnapCapability(new[] { "t" }))) }; targets = new[] { new SnapTargetDefinition("t",0,20) }; break;
                case "unsupported": entities = new[] { Entity(config:new InteractionDefinition(gesture:(GesturePreference)99)) }; break;
            }
            Assert.That(LevelValidator.Validate(Level(entities,targets)),Has.Some.Contains(fragment));
        }
    }
}
