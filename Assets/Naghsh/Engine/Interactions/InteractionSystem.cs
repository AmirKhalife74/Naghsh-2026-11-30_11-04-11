using System;
using System.Collections.Generic;
using System.Linq;

namespace Naghsh.Engine
{
    public readonly struct PointerSample
    {
        public int Id { get; } public float X { get; } public float Y { get; } public double Time { get; }
        public PointerSample(int id, float x, float y, double time) { Id = id; X = x; Y = y; Time = time; }
    }
    public enum ActiveGesture { None, Pending, Dragging, Rotating }

    // Level-scoped domain service. All durable state lives in LevelState, including snap membership.
    public sealed class InteractionSystem
    {
        private readonly LevelDefinition definition;
        private readonly LevelState state;
        private readonly Action<PuzzleEvent> emit;
        private readonly Dictionary<string, EntityDefinition> entities;
        private readonly Dictionary<string, SnapTargetDefinition> targets;
        private readonly HashSet<string> overlapping = new HashSet<string>(StringComparer.Ordinal);
        private PointerGesture active;
        private bool disposed;
        private readonly PhysicsSystem physics;
        public ActiveGesture Gesture => active?.Kind ?? ActiveGesture.None;
        public string ActiveEntityId => active?.EntityId;
        public int? ActivePointerId => active?.Down.Id;
        private sealed class PointerGesture
        {
            public string EntityId;
            public PointerSample Down;
            public double LastTime;
            public float OriginX, OriginY, OriginAngle, LastPointerAngle, RotationIntent, MaxDistance;
            public string OriginTarget;
            public ActiveGesture Kind = ActiveGesture.Pending;
        }
        internal InteractionSystem(LevelDefinition definition, LevelState state, Action<PuzzleEvent> emit, PhysicsSystem physics = null)
        {
            this.definition = definition; this.state = state; this.emit = emit; this.physics = physics;
            entities = definition.Entities.ToDictionary(e => e.Id, StringComparer.Ordinal);
            targets = definition.SnapTargets.ToDictionary(t => t.Id, StringComparer.Ordinal);
        }
        public bool PointerDown(string entityId, PointerSample sample)
        {
            if (disposed || active != null || state.Status != LevelStatus.Started || !Valid(sample) ||
                !entities.TryGetValue(entityId, out var entity) || !entity.Interactions.IsInteractive) return false;
            var current = state.Entities[entityId];
            if (!current.Visible || current.Locked || !current.InteractionEnabled) return false;
            if (entity.Physics != null && (entity.Interactions.Drag != null || entity.Interactions.Rotation?.Continuous == true) && !physics.BeginHold(entityId)) return false;
            active = new PointerGesture { EntityId = entityId, Down = sample, LastTime = sample.Time,
                OriginX = current.X, OriginY = current.Y, OriginAngle = current.Rotation, OriginTarget = current.SnapTargetId,
                RotationIntent = current.Rotation,
                LastPointerAngle = InteractionMath.Distance(sample.X, sample.Y, current.X, current.Y) <= .001f ? float.NaN : InteractionMath.PointerAngle(sample.X, sample.Y, current.X, current.Y) };
            return true;
        }
        public bool PointerMove(PointerSample sample)
        {
            if (!Accept(sample)) return false;
            var g = active; var config = entities[g.EntityId].Interactions;
            g.LastTime = sample.Time;
            g.MaxDistance = Math.Max(g.MaxDistance, InteractionMath.Distance(sample.X, sample.Y, g.Down.X, g.Down.Y));
            var rotate = config.Rotation?.Continuous == true && (config.Drag == null || config.Gesture == GesturePreference.Rotate);
            var threshold = rotate ? config.Rotation.StartThreshold : config.Drag?.StartThreshold ?? float.MaxValue;
            if (g.Kind == ActiveGesture.Pending && g.MaxDistance > threshold)
            {
                g.Kind = rotate ? ActiveGesture.Rotating : ActiveGesture.Dragging;
                UnsnapEntity(g.EntityId);
                if (!rotate) emit(new DragStartedEvent(definition.Id, g.EntityId));
            }
            if (g.Kind == ActiveGesture.Dragging)
                MoveEntity(g.EntityId, g.OriginX + sample.X - g.Down.X, g.OriginY + sample.Y - g.Down.Y);
            else if (g.Kind == ActiveGesture.Rotating)
            {
                var current = state.Entities[g.EntityId];
                // Samples at the pivot have undefined angle; keep the last usable direction.
                if (InteractionMath.Distance(sample.X, sample.Y, current.X, current.Y) > .001f)
                {
                    var angle = InteractionMath.PointerAngle(sample.X, sample.Y, current.X, current.Y);
                    if (!float.IsNaN(g.LastPointerAngle)) g.RotationIntent += InteractionMath.DeltaAngle(g.LastPointerAngle, angle);
                    if (config.Rotation.Constrained)
                        g.RotationIntent = InteractionMath.Clamp(g.RotationIntent, config.Rotation.MinAngle, config.Rotation.MaxAngle);
                    g.LastPointerAngle = angle;
                    RotateEntity(g.EntityId, g.RotationIntent);
                    g.RotationIntent = current.Rotation; // Do not accumulate motion against a constraint.
                }
            }
            return true;
        }
        public bool PointerUp(PointerSample sample)
        {
            if (!Accept(sample)) return false;
            PointerMove(sample); var g = active; var entity = entities[g.EntityId]; var config = entity.Interactions;
            active = null; // Clear capture before emitting end/tap events.
            if (g.Kind == ActiveGesture.Dragging)
            {
                var target = FindSnapTarget(g.EntityId);
                var accepted = config.Snap == null || (target != null && SnapEntity(g.EntityId, target.Id));
                if (!accepted && config.Drag.ReturnOnInvalidDrop) Restore(g);
                physics?.EndHold(g.EntityId);
                emit(new DragEndedEvent(definition.Id, g.EntityId, accepted));
            }
            else if (g.Kind == ActiveGesture.Rotating)
            {
                RotateEntity(g.EntityId, state.Entities[g.EntityId].Rotation, true);
                var target = FindSnapTarget(g.EntityId); if (target != null) SnapEntity(g.EntityId, target.Id);
                physics?.EndHold(g.EntityId);
            }
            else
            {
                physics?.EndHold(g.EntityId);
                if (config.Tap != null && g.MaxDistance <= config.Tap.MovementThreshold && sample.Time - g.Down.Time <= config.Tap.DurationThreshold)
            {
                emit(new EntityTappedEvent(definition.Id, g.EntityId));
                if (config.Rotation?.OnTap == true) RotateEntity(g.EntityId, state.Entities[g.EntityId].Rotation + config.Rotation.Increment, true);
                if (config.Toggle?.OnTap == true) ToggleEntity(g.EntityId);
                }
            }
            return true;
        }
        public void Cancel(string reason = "Cancelled")
        {
            if (active == null) return;
            var g = active; active = null;
            if (g.Kind != ActiveGesture.Pending) Restore(g);
            physics?.EndHold(g.EntityId);
            emit(new InteractionCancelledEvent(definition.Id, g.EntityId, reason));
        }
        internal void Dispose(string reason) { Cancel(reason); disposed = true; overlapping.Clear(); }
        private bool Accept(PointerSample sample) => !disposed && active != null && sample.Id == active.Down.Id && Valid(sample) && sample.Time >= active.LastTime;
        private static bool Valid(PointerSample s) => InteractionMath.Finite(s.X) && InteractionMath.Finite(s.Y) && !double.IsNaN(s.Time) && !double.IsInfinity(s.Time);
        private bool CanChange(string id) => !disposed && state.Status == LevelStatus.Started && state.Entities.TryGetValue(id, out var s) && !s.Locked;

        private bool Exists(string id) => !disposed && state.Status == LevelStatus.Started && id != null && state.Entities.ContainsKey(id);
        public bool SetVisible(string id, bool visible)
        {
            if (!Exists(id)) return false;
            if (state.Entities[id].Visible == visible) return true;
            if (!visible && ActiveEntityId == id) Cancel("Entity hidden");
            state.Entities[id].Visible = visible; emit(new EntityVisibilityChangedEvent(definition.Id,id,visible)); EvaluateOverlaps(); return true;
        }
        public bool SetLocked(string id, bool locked)
        {
            if (!Exists(id)) return false;
            if (state.Entities[id].Locked == locked) return true;
            if (locked && ActiveEntityId == id) Cancel("Entity locked");
            state.Entities[id].Locked = locked; physics?.SynchronizeOwnership(id); emit(new EntityLockChangedEvent(definition.Id,id,locked)); return true;
        }
        public bool SetInteractionEnabled(string id, bool enabled)
        {
            if (!Exists(id)) return false;
            if (state.Entities[id].InteractionEnabled == enabled) return true;
            if (!enabled && ActiveEntityId == id) Cancel("Interaction disabled");
            state.Entities[id].InteractionEnabled = enabled; emit(new EntityInteractionEnabledChangedEvent(definition.Id,id,enabled)); return true;
        }
        public bool MoveEntity(string id, float x, float y)
        {
            if (!CanChange(id) || !InteractionMath.Finite(x) || !InteractionMath.Finite(y)) return false;
            var config = entities[id].Interactions.Drag; if (config == null) return false;
            var s = state.Entities[id];
            if (config.Axis == MovementAxis.Horizontal) y = s.Y;
            if (config.Axis == MovementAxis.Vertical) x = s.X;
            if (config.Bounds != null)
            { x = InteractionMath.Clamp(x, config.Bounds.MinX, config.Bounds.MaxX); y = InteractionMath.Clamp(y, config.Bounds.MinY, config.Bounds.MaxY); }
            if (s.X == x && s.Y == y) return true;
            UnsnapEntity(id);
            if (physics?.IsPhysical(id) == true) { var moved=physics.TryPose(id,x,y,s.Rotation); if(moved)EvaluateOverlaps();return moved; }
            SetPosition(id, x, y); EvaluateOverlaps(); return true;
        }
        public bool RotateEntity(string id, float angle, bool snap = false)
        {
            if (!CanChange(id) || !InteractionMath.Finite(angle)) return false;
            var config = entities[id].Interactions.Rotation; if (config == null) return false;
            var value = InteractionMath.ConstrainAngle(angle, config, snap); var s = state.Entities[id];
            if (s.Rotation == value) return true;
            UnsnapEntity(id);
            if (physics?.IsPhysical(id) == true) { var rotated=physics.TryPose(id,s.X,s.Y,value);if(rotated)EvaluateOverlaps();return rotated; }
            SetRotation(id, value); EvaluateOverlaps(); return true;
        }
        public bool ChangeEntityState(string id, string value)
        {
            if (!CanChange(id)) return false;
            var config = entities[id].Interactions.Toggle;
            if (config == null || !config.States.Contains(value)) return false;
            var s = state.Entities[id]; if (s.LogicalState == value) return true;
            var previous = s.LogicalState; s.LogicalState = value;
            emit(new EntityStateChangedEvent(definition.Id, id, previous, value)); return true;
        }
        public bool ToggleEntity(string id)
        {
            if (!CanChange(id)) return false;
            var config = entities[id].Interactions.Toggle; if (config == null) return false;
            var index = config.States.IndexOf(state.Entities[id].LogicalState);
            return ChangeEntityState(id, config.States[(index + 1) % config.States.Count]);
        }
        public bool IsTargetOccupied(string targetId, string exceptEntity = null)
        {
            foreach (var entity in state.Entities.Values) if (entity.Id != exceptEntity && entity.SnapTargetId == targetId) return true;
            return false;
        }
        public SnapTargetDefinition FindSnapTarget(string id)
        {
            if (!CanChange(id) || entities[id].Interactions.Snap == null) return null;
            // Nearest eligible target wins; authored order breaks exact ties deterministically.
            SnapTargetDefinition best = null; var bestDistance = float.PositiveInfinity;
            foreach (var target in definition.SnapTargets)
            {
                if (!CanSnap(id,target)) continue;
                var distance = InteractionMath.Distance(state.Entities[id].X,state.Entities[id].Y,target.X,target.Y);
                if (distance < bestDistance) { best = target; bestDistance = distance; }
            }
            return best;
        }
        private bool CanSnap(string id, SnapTargetDefinition t)
        {
            var d = entities[id]; var s = state.Entities[id]; var snap = d.Interactions.Snap;
            return snap != null && snap.TargetIds.Contains(t.Id) && Compatible(d, t) &&
                (!t.Exclusive || !IsTargetOccupied(t.Id, id)) &&
                InteractionMath.Distance(s.X, s.Y, t.X, t.Y) <= t.PositionTolerance &&
                (!t.Rotation.HasValue || Math.Abs(InteractionMath.DeltaAngle(s.Rotation, t.Rotation.Value)) <= t.RotationTolerance);
        }
        public static bool Compatible(EntityDefinition e, SnapTargetDefinition t) =>
            (t.EntityIds.Count == 0 && t.Categories.Count == 0) || t.EntityIds.Contains(e.Id) || t.Categories.Contains(e.Category);
        public bool SnapEntity(string id, string targetId)
        {
            if (!CanChange(id) || !targets.TryGetValue(targetId, out var t) || !CanSnap(id, t)) return false;
            var s = state.Entities[id]; if (s.SnapTargetId == targetId) return true;
            if (physics?.IsPhysical(id) == true && !physics.TryPose(id,t.X,t.Y,t.Rotation ?? s.Rotation,true)) return false;
            UnsnapEntity(id); SetPosition(id, t.X, t.Y);
            if (t.Rotation.HasValue) SetRotation(id, InteractionMath.NormalizeAngle(t.Rotation.Value));
            s.SnapTargetId = t.Id; s.Locked = t.LockOnSnap; physics?.SynchronizeOwnership(id);
            emit(new EntitySnappedEvent(definition.Id, id, t.Id, s.Locked)); EvaluateOverlaps(); return true;
        }
        public bool UnsnapEntity(string id)
        {
            if (!CanChange(id)) return false;
            var s = state.Entities[id]; if (string.IsNullOrEmpty(s.SnapTargetId)) return true;
            var previous = s.SnapTargetId; s.SnapTargetId = null; physics?.SynchronizeOwnership(id);
            emit(new EntityUnsnappedEvent(definition.Id, id, previous)); return true;
        }
        private void Restore(PointerGesture g)
        {
            var s = state.Entities[g.EntityId];
            // Gestures cannot lock until release; cancellation restores the captured pose and membership.
            UnsnapEntity(g.EntityId);
            var restored = true;
            if (physics?.IsPhysical(g.EntityId) == true) restored = physics.TryPose(g.EntityId,g.OriginX,g.OriginY,g.OriginAngle,true);
            else { SetPosition(g.EntityId, g.OriginX, g.OriginY); SetRotation(g.EntityId, g.OriginAngle); }
            if (restored && !string.IsNullOrEmpty(g.OriginTarget) && (!targets[g.OriginTarget].Exclusive || !IsTargetOccupied(g.OriginTarget, g.EntityId)))
            {
                s.SnapTargetId = g.OriginTarget; physics?.SynchronizeOwnership(g.EntityId);
                emit(new EntitySnappedEvent(definition.Id, g.EntityId, g.OriginTarget, s.Locked));
            }
            EvaluateOverlaps();
        }
        private void SetPosition(string id, float x, float y)
        {
            var s = state.Entities[id]; if (s.X == x && s.Y == y) return;
            s.X = x; s.Y = y; emit(new EntityMovedEvent(definition.Id, id, x, y));
        }
        private void SetRotation(string id, float angle)
        {
            var s = state.Entities[id]; if (s.Rotation == angle) return;
            var previous = s.Rotation; s.Rotation = angle; emit(new EntityRotatedEvent(definition.Id, id, previous, angle));
        }
        public float QueryOverlap(string first, string second)
        {
            if (disposed || first == second || !entities.ContainsKey(first) || !entities.ContainsKey(second)) return 0;
            if (!state.Entities[first].Visible || !state.Entities[second].Visible) return 0;
            return InteractionMath.OverlapRatio(entities[first], state.Entities[first], entities[second], state.Entities[second]);
        }
        public void EvaluateOverlaps()
        {
            if (disposed) return;
            for (var i = 0; i < definition.Entities.Count; i++) for (var j = i + 1; j < definition.Entities.Count; j++)
            {
                var a = definition.Entities[i]; var b = definition.Entities[j];
                if (a.Interactions.Overlap == null && b.Interactions.Overlap == null) continue;
                var threshold = Math.Max(a.Interactions.Overlap?.Threshold ?? 0, b.Interactions.Overlap?.Threshold ?? 0);
                var ratio = QueryOverlap(a.Id, b.Id); var isOverlapping = ratio > 0 && ratio >= threshold;
                var key = i + ":" + j; var wasOverlapping = overlapping.Contains(key);
                if (wasOverlapping == isOverlapping) continue;
                if (isOverlapping) overlapping.Add(key); else overlapping.Remove(key);
                emit(new OverlapChangedEvent(isOverlapping, definition.Id, a.Id, b.Id, ratio));
            }
        }
    }
}
