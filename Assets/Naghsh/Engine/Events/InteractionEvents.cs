namespace Naghsh.Engine
{
    public abstract class EntityInteractionEvent : PuzzleEvent
    {
        public string EntityId { get; }
        protected EntityInteractionEvent(PuzzleEventKind kind, string levelId, string entityId) : base(kind, levelId) { EntityId = entityId; }
    }
    public sealed class EntityTappedEvent : EntityInteractionEvent
    { public EntityTappedEvent(string level, string id) : base(PuzzleEventKind.EntityTapped, level, id) { } }
    public sealed class DragStartedEvent : EntityInteractionEvent
    { public DragStartedEvent(string level, string id) : base(PuzzleEventKind.DragStarted, level, id) { } }
    public sealed class EntityMovedEvent : EntityInteractionEvent
    {
        public float X { get; } public float Y { get; }
        public EntityMovedEvent(string level, string id, float x, float y) : base(PuzzleEventKind.EntityMoved, level, id) { X = x; Y = y; }
    }
    public sealed class DragEndedEvent : EntityInteractionEvent
    {
        public bool DropAccepted { get; }
        public DragEndedEvent(string level, string id, bool accepted) : base(PuzzleEventKind.DragEnded, level, id) { DropAccepted = accepted; }
    }
    public sealed class EntityRotatedEvent : EntityInteractionEvent
    {
        public float Angle { get; } public float PreviousAngle { get; }
        public EntityRotatedEvent(string level, string id, float before, float angle) : base(PuzzleEventKind.EntityRotated, level, id) { PreviousAngle = before; Angle = angle; }
    }
    public sealed class EntitySnappedEvent : EntityInteractionEvent
    {
        public string TargetId { get; } public bool Locked { get; }
        public EntitySnappedEvent(string level, string id, string target, bool locked) : base(PuzzleEventKind.EntitySnapped, level, id) { TargetId = target; Locked = locked; }
    }
    public sealed class EntityUnsnappedEvent : EntityInteractionEvent
    {
        public string TargetId { get; }
        public EntityUnsnappedEvent(string level, string id, string target) : base(PuzzleEventKind.EntityUnsnapped, level, id) { TargetId = target; }
    }
    public sealed class EntityStateChangedEvent : EntityInteractionEvent
    {
        public string PreviousState { get; } public string State { get; }
        public EntityStateChangedEvent(string level, string id, string before, string state) : base(PuzzleEventKind.EntityStateChanged, level, id) { PreviousState = before; State = state; }
    }
    public sealed class OverlapChangedEvent : EntityInteractionEvent
    {
        public string OtherEntityId { get; } public float Ratio { get; }
        public OverlapChangedEvent(bool started, string level, string id, string other, float ratio)
            : base(started ? PuzzleEventKind.OverlapStarted : PuzzleEventKind.OverlapEnded, level, id) { OtherEntityId = other; Ratio = ratio; }
    }
    public sealed class InteractionCancelledEvent : EntityInteractionEvent
    {
        public string Reason { get; }
        public InteractionCancelledEvent(string level, string id, string reason) : base(PuzzleEventKind.InteractionCancelled, level, id) { Reason = reason; }
    }
}
