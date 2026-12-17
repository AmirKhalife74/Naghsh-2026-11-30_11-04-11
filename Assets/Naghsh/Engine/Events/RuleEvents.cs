namespace Naghsh.Engine
{
    public sealed class LevelStartedEvent : PuzzleEvent
    { public bool IsReset { get; } public LevelStartedEvent(string level, bool reset = false) : base(PuzzleEventKind.Started,level) { IsReset = reset; } }
    public sealed class VariableChangedEvent : PuzzleEvent
    {
        public string VariableId { get; } public VariableValue PreviousValue { get; } public VariableValue Value { get; }
        public VariableChangedEvent(string level,string id,VariableValue before,VariableValue value) : base(PuzzleEventKind.VariableChanged,level)
        { VariableId = id; PreviousValue = before; Value = value; }
    }
    public sealed class TimerElapsedEvent : PuzzleEvent
    { public string TimerId { get; } public TimerElapsedEvent(string level,string id) : base(PuzzleEventKind.TimerElapsed,level) { TimerId = id; } }
    public sealed class EntityVisibilityChangedEvent : EntityInteractionEvent
    { public bool Visible { get; } public EntityVisibilityChangedEvent(string level,string id,bool visible) : base(PuzzleEventKind.EntityVisibilityChanged,level,id) { Visible = visible; } }
    public sealed class EntityLockChangedEvent : EntityInteractionEvent
    { public bool Locked { get; } public EntityLockChangedEvent(string level,string id,bool locked) : base(PuzzleEventKind.EntityLockChanged,level,id) { Locked = locked; } }
    public sealed class EntityInteractionEnabledChangedEvent : EntityInteractionEvent
    { public bool Enabled { get; } public EntityInteractionEnabledChangedEvent(string level,string id,bool enabled) : base(PuzzleEventKind.EntityInteractionEnabledChanged,level,id) { Enabled = enabled; } }
    public sealed class SymbolRevealedEvent : PuzzleEvent
    { public string SymbolId { get; } public SymbolRevealedEvent(string level,string id) : base(PuzzleEventKind.SymbolRevealed,level) { SymbolId = id; } }
    public sealed class RuleExecutedEvent : PuzzleEvent
    {
        public string RuleId { get; } public bool Succeeded { get; } public int ExecutionCount { get; }
        public RuleExecutedEvent(string level,string id,bool succeeded,int count) : base(PuzzleEventKind.RuleExecuted,level)
        { RuleId = id; Succeeded = succeeded; ExecutionCount = count; }
    }
    public sealed class RuleDiagnosticEvent : PuzzleEvent
    {
        public string RuleId { get; } public string Message { get; } public bool ChainStopped { get; }
        public RuleDiagnosticEvent(string level,string rule,string message,bool stopped = false) : base(PuzzleEventKind.RuleDiagnostic,level)
        { RuleId = rule; Message = message; ChainStopped = stopped; }
    }
    public enum PresentationRequestKind { Sound, Visual }
    public sealed class PresentationRequestEvent : PuzzleEvent
    {
        public PresentationRequestKind RequestKind { get; } public string RequestId { get; } public string EntityId { get; }
        public PresentationRequestEvent(string level,PresentationRequestKind kind,string requestId,string entityId = null) : base(PuzzleEventKind.PresentationRequested,level)
        { RequestKind = kind; RequestId = requestId; EntityId = entityId; }
    }
}
