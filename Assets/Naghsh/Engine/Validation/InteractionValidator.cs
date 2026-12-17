using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class InteractionValidator
    {
        public static IEnumerable<string> Validate(LevelDefinition level)
        {
            var errors = new List<string>();
            var entityIds = new HashSet<string>(level.Entities.Where(e => e != null).Select(e => e.Id));
            var categories = new HashSet<string>(level.Entities.Where(e => e != null && !string.IsNullOrWhiteSpace(e.Category)).Select(e => e.Category));
            var targets = new Dictionary<string, SnapTargetDefinition>(StringComparer.Ordinal);
            foreach (var t in level.SnapTargets)
            {
                if (t == null || string.IsNullOrWhiteSpace(t.Id)) { errors.Add("Snap target identifier is missing."); continue; }
                if (targets.ContainsKey(t.Id)) errors.Add($"Duplicate snap target identifier '{t.Id}'."); else targets.Add(t.Id, t);
                if (!Finite(t.X, t.Y, t.PositionTolerance, t.RotationTolerance) || t.PositionTolerance < 0 || t.RotationTolerance < 0 || t.RotationTolerance > 180 ||
                    (t.Rotation.HasValue && !InteractionMath.Finite(t.Rotation.Value))) errors.Add($"Snap target '{t.Id}': tolerances must be finite, position >= 0 and rotation in [0,180].");
                foreach (var id in t.EntityIds) if (id == null || !entityIds.Contains(id)) errors.Add($"Snap target '{t.Id}': unknown entity '{id}'.");
                foreach (var category in t.Categories) if (string.IsNullOrWhiteSpace(category) || !categories.Contains(category)) errors.Add($"Snap target '{t.Id}': unknown category '{category}'.");
            }
            var occupied = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in level.Entities)
            {
                if (e == null) continue;
                var c = e.Interactions; var prefix = $"Entity '{e.Id}': ";
                if (!Finite(e.Rotation, e.Width, e.Height) || e.Width <= 0 || e.Height <= 0) errors.Add(prefix + "rotation must be finite and size must be positive.");
                if (!Enum.IsDefined(typeof(GesturePreference), c.Gesture)) errors.Add(prefix + "unsupported gesture preference.");
                if (c.Tap != null && (!Finite(c.Tap.MovementThreshold) || c.Tap.MovementThreshold < 0 || double.IsNaN(c.Tap.DurationThreshold) || double.IsInfinity(c.Tap.DurationThreshold) || c.Tap.DurationThreshold <= 0))
                    errors.Add(prefix + "tap thresholds must be finite, movement >= 0 and duration > 0.");
                if (c.Drag != null)
                {
                    if (!Enum.IsDefined(typeof(MovementAxis), c.Drag.Axis)) errors.Add(prefix + "unsupported movement axis.");
                    if (!Finite(c.Drag.StartThreshold) || c.Drag.StartThreshold < 0) errors.Add(prefix + "drag threshold must be finite and >= 0.");
                    var b = c.Drag.Bounds;
                    if (b != null && (!Finite(b.MinX, b.MaxX, b.MinY, b.MaxY) || b.MinX > b.MaxX || b.MinY > b.MaxY)) errors.Add(prefix + "invalid movement bounds (min must not exceed max).");
                    else if (b != null && (e.X < b.MinX || e.X > b.MaxX || e.Y < b.MinY || e.Y > b.MaxY)) errors.Add(prefix + "initial position lies outside movement bounds.");
                    if (c.Drag.ReturnOnInvalidDrop && c.Snap == null) errors.Add(prefix + "return-on-invalid-drop requires Snappable.");
                }
                var r = c.Rotation;
                if (r != null)
                {
                    if (!r.OnTap && !r.Continuous) errors.Add(prefix + "rotation must enable tap or continuous input.");
                    if (!Finite(r.Increment, r.StartThreshold, r.MinAngle, r.MaxAngle, r.SnapIncrement) || r.StartThreshold < 0 || r.SnapIncrement < 0 || r.SnapIncrement > 360 || (r.OnTap && r.Increment == 0)) errors.Add(prefix + "invalid rotation increment, threshold or snapping interval.");
                    if (r.Constrained && (r.MinAngle < 0 || r.MaxAngle >= 360 || r.MinAngle > r.MaxAngle)) errors.Add(prefix + "rotation constraints require a non-wrapping arc 0 <= min <= max < 360.");
                    else if (r.Constrained && Math.Abs(InteractionMath.DeltaAngle(e.Rotation, InteractionMath.ConstrainAngle(e.Rotation, r))) > .001f) errors.Add(prefix + "initial rotation is outside its constraints.");
                    if (r.OnTap && c.Tap == null) errors.Add(prefix + "tap rotation requires Tappable.");
                }
                if (c.Drag != null && r?.Continuous == true && c.Gesture == GesturePreference.Automatic) errors.Add(prefix + "drag + continuous rotation requires explicit Drag or Rotate gesture preference.");
                if (c.Gesture == GesturePreference.Rotate && r?.Continuous != true) errors.Add(prefix + "Rotate gesture preference requires continuous rotation.");
                if (c.Gesture == GesturePreference.Drag && c.Drag == null) errors.Add(prefix + "Drag gesture preference requires Draggable.");
                if (c.Toggle != null)
                {
                    var states = c.Toggle.States;
                    if (states.Count < 2 || states.Any(string.IsNullOrWhiteSpace) || states.Distinct(StringComparer.Ordinal).Count() != states.Count) errors.Add(prefix + "toggle states require at least two distinct nonempty names.");
                    if (!states.Contains(e.InitialLogicalState)) errors.Add(prefix + "initial logical state must be one of the toggle states.");
                    if (c.Toggle.OnTap && c.Tap == null) errors.Add(prefix + "tap toggle requires Tappable.");
                }
                if (c.Overlap != null && (!Finite(c.Overlap.Threshold) || c.Overlap.Threshold < 0 || c.Overlap.Threshold > 1)) errors.Add(prefix + "overlap threshold must be in [0,1].");
                if (c.Snap != null)
                {
                    if (c.Snap.TargetIds.Count == 0 || c.Snap.TargetIds.Distinct().Count() != c.Snap.TargetIds.Count) errors.Add(prefix + "Snappable needs distinct target identifiers.");
                    foreach (var id in c.Snap.TargetIds)
                    {
                        if (id == null || !targets.TryGetValue(id, out var t)) { errors.Add(prefix + $"missing snap target '{id}'."); continue; }
                        if (!InteractionSystem.Compatible(e, t)) errors.Add(prefix + $"incompatible with snap target '{id}'; check entity/category filters.");
                        if (r?.Constrained == true && t.Rotation.HasValue && Math.Abs(InteractionMath.DeltaAngle(t.Rotation.Value, InteractionMath.ConstrainAngle(t.Rotation.Value, r))) > .001f) errors.Add(prefix + $"target '{id}' rotation is outside constraints.");
                        var b = c.Drag?.Bounds;
                        if (b != null && (t.X < b.MinX || t.X > b.MaxX || t.Y < b.MinY || t.Y > b.MaxY)) errors.Add(prefix + $"target '{id}' lies outside movement bounds.");
                        if ((c.Drag?.Axis == MovementAxis.Horizontal && t.Y != e.Y) || (c.Drag?.Axis == MovementAxis.Vertical && t.X != e.X)) errors.Add(prefix + $"target '{id}' conflicts with the movement axis.");
                    }
                }
                if (!string.IsNullOrEmpty(e.InitialSnapTargetId))
                {
                    if (c.Snap == null || !c.Snap.TargetIds.Contains(e.InitialSnapTargetId) || !targets.TryGetValue(e.InitialSnapTargetId, out var t)) errors.Add(prefix + "initial snap target must be a configured valid target.");
                    else if (t.Exclusive && !occupied.Add(t.Id)) errors.Add(prefix + $"exclusive initial snap target '{t.Id}' is already occupied.");
                }
            }
            return errors;
        }
        private static bool Finite(params float[] values) => values.All(InteractionMath.Finite);
    }
}
