using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public sealed class RuleEngine : IDisposable
    {
        private readonly RuleExecutionContext context;
        private readonly Action<PuzzleEvent> publish;
        private readonly Queue<PuzzleEvent> queue = new Queue<PuzzleEvent>();
        private readonly Dictionary<PuzzleEventKind,List<RuleDefinition>> rulesByEvent = new Dictionary<PuzzleEventKind,List<RuleDefinition>>();
        private readonly Dictionary<PuzzleEventKind,List<SequenceDefinition>> sequencesByEvent = new Dictionary<PuzzleEventKind,List<SequenceDefinition>>();
        private bool processing, disposed, paused;
        private readonly Func<bool> processingAllowed;
        public RuleScheduler Scheduler { get; }
        public bool Faulted { get; private set; }
        public string LastDiagnostic { get; private set; }
        public int QueuedEventCount => queue.Count;
        public int LastCycleExecutions { get; private set; }
        public long TotalCandidateEvaluations { get; private set; }
        public RuleExecutionContext Context => context;
        public RuleEngine(RuleExecutionContext context, IGameplayClock clock, Action<PuzzleEvent> publish, Func<bool> processingAllowed = null)
        {
            this.context = context; this.publish = publish; this.processingAllowed = processingAllowed;
            Scheduler = new RuleScheduler(clock,context.Definition.TimerIds);
            // Stable LINQ ordering retains authored order for equal priorities.
            foreach (var rule in context.Definition.Rules.OrderByDescending(r => r.Priority))
            {
                if (!rulesByEvent.TryGetValue(rule.Trigger.Kind,out var list)) rulesByEvent.Add(rule.Trigger.Kind,list = new List<RuleDefinition>());
                list.Add(rule);
            }
            foreach (var sequence in context.Definition.Sequences)
                foreach (var kind in sequence.Steps.Select(s => s.Kind).Distinct())
                {
                    if (!sequencesByEvent.TryGetValue(kind,out var list)) sequencesByEvent.Add(kind,list = new List<SequenceDefinition>());
                    list.Add(sequence);
                }
        }
        public bool Enqueue(PuzzleEvent e, long generation)
        {
            if (disposed || Faulted || generation != context.Generation || e == null || e.LevelId != context.Definition.Id || !RuleEventMatcher.IsTriggerable(e.Kind)) return false;
            if (!rulesByEvent.ContainsKey(e.Kind) && !sequencesByEvent.ContainsKey(e.Kind)) return false;
            if (queue.Count >= context.Definition.RuleLimits.MaximumQueuedEvents) { StopChain(null,"Maximum queued events exceeded."); return false; }
            queue.Enqueue(e); return true;
        }
        public void SetPaused(bool value) { if (disposed) return; Scheduler.SetPaused(value); paused = value; }
        public void Process()
        {
            if (disposed || paused || Faulted || processing || context.State.Status != LevelStatus.Started || processingAllowed?.Invoke() == false) return;
            processing = true; LastCycleExecutions = 0;
            try
            {
                Scheduler.Tick(id => publish(new TimerElapsedEvent(context.Definition.Id,id)));
                while (!disposed && !Faulted && queue.Count > 0)
                {
                    var e = queue.Dequeue(); UpdateSequences(e);
                    if (!rulesByEvent.TryGetValue(e.Kind,out var rules)) continue;
                    foreach (var rule in rules)
                    {
                        if (disposed || Faulted || context.State.Status != LevelStatus.Started) break;
                        var runtime = context.State.Rules[rule.Id]; TotalCandidateEvaluations++;
                        if (!runtime.Enabled || !Allowed(rule,runtime) || !RuleEventMatcher.Matches(rule.Trigger,e) || !RuleConditions.Evaluate(rule.Condition,context)) continue;
                        if (LastCycleExecutions >= context.Definition.RuleLimits.MaximumExecutionsPerCycle) { StopChain(rule.Id,"Maximum rule executions per processing cycle exceeded."); break; }
                        // Reserve execution before effects. Failed attempts consume the same policy budget.
                        LastCycleExecutions++; runtime.ExecutionCount++; runtime.LastExecutionTime = Scheduler.Time;
                        var succeeded = true;
                        for (var i = 0; i < rule.Actions.Count && !disposed && !Faulted; i++)
                        {
                            if (Execute(rule.Actions[i])) continue;
                            succeeded = false; Diagnostic(rule.Id,$"Action {i} ({rule.Actions[i].Kind}) failed; remaining actions stopped. Earlier effects are retained."); break;
                        }
                        if (!disposed && !Faulted) publish(new RuleExecutedEvent(context.Definition.Id,rule.Id,succeeded,runtime.ExecutionCount));
                    }
                }
            }
            finally { processing = false; }
        }
        private bool Allowed(RuleDefinition rule, RuleExecutionState state)
        {
            if (state.ExecutionCount == int.MaxValue) return false;
            if (rule.Policy == RulePolicy.Once && state.ExecutionCount > 0) return false;
            if (rule.Policy == RulePolicy.Bounded && state.ExecutionCount >= rule.MaximumExecutions) return false;
            return (rule.Cooldown <= 0 || Scheduler.Time - state.LastExecutionTime >= rule.Cooldown);
        }
        private void UpdateSequences(PuzzleEvent e)
        {
            if (!sequencesByEvent.TryGetValue(e.Kind,out var sequences)) return;
            foreach (var definition in sequences)
            {
                var state = context.State.Sequences[definition.Id]; if (state.Complete) continue;
                if (RuleEventMatcher.Matches(definition.Steps[state.Progress],e)) state.Progress++;
                else if (definition.ResetOnInvalid) state.Progress = 0;
                state.Complete = state.Progress == definition.Steps.Count;
            }
        }
        public bool SetVariable(string id, VariableValue value)
        {
            if (disposed || Faulted || context.State.Status != LevelStatus.Started || id == null || !value.IsValid ||
                !context.State.Variables.TryGetValue(id,out var previous) || previous.Type != value.Type) return false;
            if (context.State.SetVariable(id,value)) publish(new VariableChangedEvent(context.Definition.Id,id,previous,value)); return true;
        }
        private bool Execute(ActionDefinition action)
        {
            if(LiquidValidator.IsAction(action.Kind))return context.Liquids!=null&&context.Liquids.Execute(action);
            if(OpticalValidator.IsAction(action.Kind))return context.Optics!=null&&context.Optics.Execute(action);
            if(ForceFieldValidator.IsAction(action.Kind))return context.Environment!=null&&context.Environment.Execute(action);
            var state = context.State; var interactions = context.Interactions;
            switch (action.Kind)
            {
                case ActionKind.SetPosition: return interactions.MoveEntity(action.EntityId,action.X,action.Y);
                case ActionKind.SetRotation: return interactions.RotateEntity(action.EntityId,action.Angle);
                case ActionKind.SetState: return interactions.ChangeEntityState(action.EntityId,action.Text);
                case ActionKind.RevealEntity: return interactions.SetVisible(action.EntityId,true);
                case ActionKind.HideEntity: return interactions.SetVisible(action.EntityId,false);
                case ActionKind.LockEntity: return interactions.SetLocked(action.EntityId,true);
                case ActionKind.UnlockEntity: return interactions.SetLocked(action.EntityId,false);
                case ActionKind.EnableInteraction: return interactions.SetInteractionEnabled(action.EntityId,true);
                case ActionKind.DisableInteraction: return interactions.SetInteractionEnabled(action.EntityId,false);
                case ActionKind.SnapEntity: return interactions.SnapEntity(action.EntityId,action.ReferenceId);
                case ActionKind.UnsnapEntity: return interactions.UnsnapEntity(action.EntityId);
                case ActionKind.SetVariable: return SetVariable(action.ReferenceId,action.Value);
                case ActionKind.AddVariable:
                    var previous = state.Variables[action.ReferenceId];
                    if (previous.Type == VariableType.Integer)
                    { var sum = (long)previous.Integer + action.Value.Integer; return sum >= int.MinValue && sum <= int.MaxValue && SetVariable(action.ReferenceId,VariableValue.Int((int)sum)); }
                    return SetVariable(action.ReferenceId,VariableValue.Real(previous.Float + action.Value.Float));
                case ActionKind.ResetSequence: var sequence = state.Sequences[action.ReferenceId]; sequence.Progress = 0; sequence.Complete = false; return true;
                case ActionKind.RevealSymbol:
                    if (state.RevealSymbol(action.ReferenceId)) publish(new SymbolRevealedEvent(context.Definition.Id,action.ReferenceId)); return true;
                case ActionKind.RequestSound: case ActionKind.RequestFeedback:
                    publish(new PresentationRequestEvent(context.Definition.Id,action.Kind == ActionKind.RequestSound ? PresentationRequestKind.Sound : PresentationRequestKind.Visual,action.Text,action.EntityId)); return true;
                case ActionKind.StartTimer: return Scheduler.Start(action.ReferenceId,action.Duration);
                case ActionKind.CancelTimer: return Scheduler.Cancel(action.ReferenceId);
                case ActionKind.EnableRule: case ActionKind.DisableRule: state.Rules[action.ReferenceId].Enabled = action.Kind == ActionKind.EnableRule; return true;
                default:
                    if(PhysicsActionMap.TryGet(action.Kind,out var kind))
                        return context.Physics.Execute(new PhysicsCommand(kind,action.EntityId,action.X,action.Y,action.PhysicsValue,action.ReferenceId));
                    return false;
            }
        }
        private void Diagnostic(string rule,string message,bool stopped = false)
        { LastDiagnostic = message; publish(new RuleDiagnosticEvent(context.Definition.Id,rule,message,stopped)); }
        private void StopChain(string rule,string message)
        { if (Faulted) return; Faulted = true; queue.Clear(); Scheduler.Clear(); Diagnostic(rule,message,true); }
        public void Dispose() { disposed = true; queue.Clear(); Scheduler.Clear(); }
    }
}
