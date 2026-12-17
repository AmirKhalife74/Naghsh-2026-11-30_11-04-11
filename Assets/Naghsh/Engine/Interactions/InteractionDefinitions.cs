using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Naghsh.Engine
{
    public enum MovementAxis { Free, Horizontal, Vertical }
    public enum GesturePreference { Automatic, Drag, Rotate }
    [Serializable]
    public sealed class MovementBounds
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float MinY { get; }
        public float MaxY { get; }
        public MovementBounds(float minX, float maxX, float minY, float maxY)
        { MinX = minX; MaxX = maxX; MinY = minY; MaxY = maxY; }
    }
    [Serializable]
    public sealed class TapCapability
    {
        public float MovementThreshold { get; }
        public double DurationThreshold { get; }
        public TapCapability(float movementThreshold = 12, double durationThreshold = .4)
        { MovementThreshold = movementThreshold; DurationThreshold = durationThreshold; }
    }
    [Serializable]
    public sealed class DragCapability
    {
        public MovementAxis Axis { get; }
        public MovementBounds Bounds { get; }
        public float StartThreshold { get; }
        public bool ReturnOnInvalidDrop { get; }
        public bool VisualFeedback { get; }
        public DragCapability(MovementAxis axis = MovementAxis.Free, MovementBounds bounds = null,
            float startThreshold = 12, bool returnOnInvalidDrop = false, bool visualFeedback = true)
        { Axis = axis; Bounds = bounds; StartThreshold = startThreshold; ReturnOnInvalidDrop = returnOnInvalidDrop; VisualFeedback = visualFeedback; }
    }
    [Serializable]
    public sealed class RotationCapability
    {
        public bool OnTap { get; }
        public bool Continuous { get; }
        public float Increment { get; }
        public float StartThreshold { get; }
        public bool Constrained { get; }
        // Constraints describe one non-wrapping arc in [0,360], e.g. [45,270].
        public float MinAngle { get; }
        public float MaxAngle { get; }
        public float SnapIncrement { get; }
        public RotationCapability(bool onTap = false, bool continuous = true, float increment = 45,
            float startThreshold = 12, bool constrained = false, float minAngle = 0, float maxAngle = 360, float snapIncrement = 0)
        { OnTap = onTap; Continuous = continuous; Increment = increment; StartThreshold = startThreshold;
          Constrained = constrained; MinAngle = minAngle; MaxAngle = maxAngle; SnapIncrement = snapIncrement; }
    }
    [Serializable]
    public sealed class SnapCapability
    {
        public ReadOnlyCollection<string> TargetIds { get; }
        public SnapCapability(IEnumerable<string> targetIds) { TargetIds = Array.AsReadOnly((targetIds ?? Array.Empty<string>()).ToArray()); }
    }
    [Serializable]
    public sealed class ToggleCapability
    {
        public ReadOnlyCollection<string> States { get; }
        public bool OnTap { get; }
        public ToggleCapability(IEnumerable<string> states, bool onTap = true)
        { States = Array.AsReadOnly((states ?? Array.Empty<string>()).ToArray()); OnTap = onTap; }
    }
    [Serializable]
    public sealed class OverlapCapability
    {
        public float Threshold { get; }
        public OverlapCapability(float threshold = .25f) { Threshold = threshold; }
    }
    [Serializable]
    public sealed class InteractionDefinition
    {
        public TapCapability Tap { get; }
        public DragCapability Drag { get; }
        public RotationCapability Rotation { get; }
        public SnapCapability Snap { get; }
        public ToggleCapability Toggle { get; }
        public OverlapCapability Overlap { get; }
        public GesturePreference Gesture { get; }
        public bool IsInteractive => Tap != null || Drag != null || Rotation != null || Toggle != null || Snap != null;
        public InteractionDefinition(TapCapability tap = null, DragCapability drag = null, RotationCapability rotation = null,
            SnapCapability snap = null, ToggleCapability toggle = null, OverlapCapability overlap = null,
            GesturePreference gesture = GesturePreference.Automatic)
        { Tap = tap; Drag = drag; Rotation = rotation; Snap = snap; Toggle = toggle; Overlap = overlap; Gesture = gesture; }
    }
    [Serializable]
    public sealed class SnapTargetDefinition
    {
        public string Id { get; }
        public float X { get; }
        public float Y { get; }
        public float? Rotation { get; }
        public float PositionTolerance { get; }
        public float RotationTolerance { get; }
        public ReadOnlyCollection<string> EntityIds { get; }
        public ReadOnlyCollection<string> Categories { get; }
        public bool Exclusive { get; }
        public bool LockOnSnap { get; }
        public SnapTargetDefinition(string id, float x, float y, float positionTolerance = 30, float? rotation = null,
            float rotationTolerance = 10, IEnumerable<string> entityIds = null, IEnumerable<string> categories = null,
            bool exclusive = true, bool lockOnSnap = false)
        { Id = id; X = x; Y = y; Rotation = rotation; PositionTolerance = positionTolerance; RotationTolerance = rotationTolerance;
          EntityIds = Array.AsReadOnly((entityIds ?? Array.Empty<string>()).ToArray());
          Categories = Array.AsReadOnly((categories ?? Array.Empty<string>()).ToArray()); Exclusive = exclusive; LockOnSnap = lockOnSnap; }
    }
}
