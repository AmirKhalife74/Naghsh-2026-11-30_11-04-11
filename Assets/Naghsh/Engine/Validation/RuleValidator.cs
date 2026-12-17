using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class RuleValidator
    {
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors = new List<string>();
            var entities = level.Entities.Where(e => e != null && !string.IsNullOrWhiteSpace(e.Id)).GroupBy(e => e.Id).ToDictionary(g => g.Key,g => g.First(),StringComparer.Ordinal);
            var variables = new Dictionary<string,VariableDefinition>(StringComparer.Ordinal);
            var rules = new HashSet<string>(StringComparer.Ordinal); var sequences = new HashSet<string>(StringComparer.Ordinal); var timers = new HashSet<string>(StringComparer.Ordinal);
            var targets = level.SnapTargets.Where(t => t != null && !string.IsNullOrWhiteSpace(t.Id)).GroupBy(t => t.Id).ToDictionary(g => g.Key,g => g.First(),StringComparer.Ordinal);
            var symbols = new HashSet<string>(level.Symbols.Where(s => s != null).Select(s => s.Id),StringComparer.Ordinal);
            void Error(string owner,string text) => errors.Add(owner + ": " + text);
            void Entity(string owner,string id) { if (id == null || !entities.ContainsKey(id)) Error(owner,$"unknown entity '{id}'."); }
            void Reference(string owner,string id,IEnumerable<string> ids,string type) { if (id == null || !ids.Contains(id)) Error(owner,$"unknown {type} '{id}'."); }
            bool Finite(double number) => !double.IsNaN(number) && !double.IsInfinity(number);
            bool Numeric(ConditionKind kind) => kind == ConditionKind.Integer || kind == ConditionKind.Float;
            foreach (var v in level.Variables)
            {
                if (v == null || string.IsNullOrWhiteSpace(v.Id)) { errors.Add("Variable identifier is missing."); continue; }
                if (variables.ContainsKey(v.Id)) Error("Variable " + v.Id,"duplicate variable identifier."); else variables.Add(v.Id,v);
                if (!v.InitialValue.IsValid) Error("Variable " + v.Id,"initial value must have a supported type and finite float value.");
            }
            foreach (var r in level.Rules)
                if (r == null || string.IsNullOrWhiteSpace(r.Id)) errors.Add("Rule identifier is missing."); else if (!rules.Add(r.Id)) errors.Add($"Duplicate rule identifier '{r.Id}'.");
            foreach (var s in level.Sequences)
                if (s == null || string.IsNullOrWhiteSpace(s.Id)) errors.Add("Sequence identifier is missing."); else if (!sequences.Add(s.Id)) errors.Add($"Duplicate sequence identifier '{s.Id}'.");
            foreach (var id in level.TimerIds) if (string.IsNullOrWhiteSpace(id) || !timers.Add(id)) errors.Add($"Missing or duplicate timer identifier '{id}'.");
            if (level.Rules.Count > 2048 || level.Sequences.Count > 128 || timers.Count > 128) errors.Add("Content exceeds rule (2048), sequence (128), or timer (128) limits.");
            if (level.RuleLimits.MaximumExecutionsPerCycle < 1 || level.RuleLimits.MaximumExecutionsPerCycle > 100000 || level.RuleLimits.MaximumQueuedEvents < 1 || level.RuleLimits.MaximumQueuedEvents > 100000) errors.Add("Rule processing limits must be in [1,100000].");
            void Trigger(string owner,EventTriggerDefinition t)
            {
                if (t == null) { Error(owner,"event trigger is missing."); return; }
                if(t.LiquidTargetId!=null&&!LiquidValidator.ValidTrigger(level,t))Error(owner,"invalid liquid event filter.");
                if(t.SourceId!=null&&(!OpticalValidator.IsSourceEvent(t.Kind)||!level.Optics.Sources.Any(s=>s!=null&&s.Id==t.SourceId)))Error(owner,"invalid optical source filter.");
                if(t.ReceiverId!=null&&(!OpticalValidator.IsReceiverEvent(t.Kind)||!(level.Optics.Receivers.Any(r=>r!=null&&r.Id==t.ReceiverId)||level.Optics.Shadows.Any(s=>s!=null&&s.Id==t.ReceiverId))))Error(owner,"invalid optical receiver filter.");
                if(OpticalValidator.IsEvent(t.Kind)&&t.EntityId!=null)Error(owner,"optical events use SourceId/ReceiverId, not EntityId.");
                if(t.FieldId!=null&&(!ForceFieldValidator.IsFieldEvent(t.Kind)||!level.ForceFields.Any(f=>f!=null&&f.Id==t.FieldId))) Error(owner,"unsupported or unknown field event filter.");
                if (!RuleEventMatcher.IsTriggerable(t.Kind)) Error(owner,$"unsupported trigger '{t.Kind}'; diagnostic/lifecycle teardown events cannot trigger rules.");
                if (!Enum.IsDefined(typeof(ComparisonOperator),t.Comparison) || !Finite(t.Tolerance) || t.Tolerance < 0 || (t.Number.HasValue && !Finite(t.Number.Value))) Error(owner,"invalid numeric event filter or tolerance.");
                if (t.EntityId != null)
                {
                    Entity(owner,t.EntityId);
                    if (t.Kind == PuzzleEventKind.Started || t.Kind == PuzzleEventKind.VariableChanged || t.Kind == PuzzleEventKind.TimerElapsed || t.Kind == PuzzleEventKind.SymbolRevealed) Error(owner,"unsupported entity event filter.");
                }
                if (t.TargetId != null) { Reference(owner,t.TargetId,targets.Keys,"snap target"); if (t.Kind != PuzzleEventKind.EntitySnapped && t.Kind != PuzzleEventKind.EntityUnsnapped) Error(owner,"unsupported target event filter."); }
                if (t.OtherEntityId != null) { Entity(owner,t.OtherEntityId); if (t.Kind != PuzzleEventKind.OverlapStarted && t.Kind != PuzzleEventKind.OverlapEnded && !PhysicsActionMap.IsContact(t.Kind) && t.Kind!=PuzzleEventKind.MagneticRangeEntered && t.Kind!=PuzzleEventKind.MagneticRangeExited) Error(owner,"unsupported other-entity event filter."); }
                if (t.VariableId != null) { Reference(owner,t.VariableId,variables.Keys,"variable"); if (t.Kind != PuzzleEventKind.VariableChanged) Error(owner,"unsupported variable event filter."); }
                if (t.TimerId != null) { Reference(owner,t.TimerId,timers,"timer"); if (t.Kind != PuzzleEventKind.TimerElapsed) Error(owner,"unsupported timer event filter."); }
                if (t.SymbolId != null) { Reference(owner,t.SymbolId,symbols,"symbol"); if (t.Kind != PuzzleEventKind.SymbolRevealed) Error(owner,"unsupported symbol event filter."); }
                if (t.StateName != null)
                {
                    if (t.Kind != PuzzleEventKind.EntityStateChanged) Error(owner,"unsupported named-state event filter.");
                    var candidates = t.EntityId != null && entities.TryGetValue(t.EntityId,out var e) ? new[] { e } : entities.Values.ToArray();
                    if (!candidates.Any(e => e.Interactions.Toggle?.States.Contains(t.StateName) == true)) Error(owner,$"invalid state name '{t.StateName}'.");
                }
                if (t.Boolean.HasValue && t.Kind != PuzzleEventKind.DragEnded && t.Kind != PuzzleEventKind.EntitySnapped && t.Kind != PuzzleEventKind.EntityVisibilityChanged && t.Kind != PuzzleEventKind.EntityLockChanged && t.Kind != PuzzleEventKind.EntityInteractionEnabledChanged) Error(owner,"unsupported boolean event filter.");
                if (t.Value.HasValue)
                {
                    if (t.Kind != PuzzleEventKind.VariableChanged || !t.Value.Value.IsValid) Error(owner,"unsupported or invalid typed-value event filter.");
                    if (t.VariableId != null && variables.TryGetValue(t.VariableId,out var v) && v.InitialValue.Type != t.Value.Value.Type) Error(owner,"incompatible variable event filter type.");
                }
                if(t.BodyMode.HasValue&&(t.Kind!=PuzzleEventKind.PhysicsBodyModeChanged||!Enum.IsDefined(typeof(PhysicsBodyMode),t.BodyMode.Value)))Error(owner,"unsupported physics body-mode filter.");
                if (t.Number.HasValue)
                {
                    if (t.Value.HasValue && t.Value.Value.Type == VariableType.Boolean) Error(owner,"incompatible boolean value and numeric event filters.");
                    if (t.Kind != PuzzleEventKind.EntityRotated && t.Kind != PuzzleEventKind.OverlapStarted && t.Kind != PuzzleEventKind.OverlapEnded && t.Kind != PuzzleEventKind.VariableChanged && !PhysicsActionMap.IsContact(t.Kind)&&!LiquidValidator.IsEvent(t.Kind)) Error(owner,"unsupported numeric event filter.");
                    if (t.VariableId != null && variables.TryGetValue(t.VariableId,out var v) && v.InitialValue.Type == VariableType.Boolean) Error(owner,"boolean variable cannot have numeric filter.");
                }
            }
            void Condition(string owner,ConditionDefinition c,int depth,ref int count)
            {
                if (c == null) { Error(owner,"null node in condition tree."); return; }
                if (depth > 16 || ++count > 256) { Error(owner,"condition tree exceeds depth 16 or 256 nodes."); return; }
                if (!Enum.IsDefined(typeof(ConditionKind),c.Kind) || !Enum.IsDefined(typeof(ComparisonOperator),c.Comparison)) Error(owner,"unsupported condition or comparison operator.");
                if (!Finite(c.Number) || !Finite(c.Tolerance) || c.Tolerance < 0 || !InteractionMath.Finite(c.X) || !InteractionMath.Finite(c.Y)) Error(owner,"condition parameters/tolerance must be finite, tolerance >= 0.");
                var group = c.Kind == ConditionKind.All || c.Kind == ConditionKind.Any || c.Kind == ConditionKind.Not;
                if (group)
                {
                    if ((c.Kind == ConditionKind.Not && c.Children.Count != 1) || (c.Kind != ConditionKind.Not && c.Children.Count == 0)) Error(owner,"malformed logical condition group; NOT needs one child, ALL/ANY need at least one.");
                    foreach (var child in c.Children) Condition(owner,child,depth+1,ref count);
                    return;
                }
                if (c.Children.Count != 0) Error(owner,"leaf conditions cannot contain child nodes.");
                if ((int)c.Kind <= (int)ConditionKind.SnappedTo && (int)c.Kind >= (int)ConditionKind.Position) Entity(owner,c.EntityId);
                if (c.Kind == ConditionKind.Overlap) Entity(owner,c.EntityId);
                if (c.Kind == ConditionKind.Distance || c.Kind == ConditionKind.Overlap) { Entity(owner,c.OtherEntityId); if (c.EntityId == c.OtherEntityId) Error(owner,"pair conditions require distinct entities."); }
                if ((c.Kind == ConditionKind.Position || c.Kind == ConditionKind.Rotation) && c.ReferenceId != null)
                { Reference(owner,c.ReferenceId,targets.Keys,"snap target"); if (c.Kind == ConditionKind.Rotation && targets.TryGetValue(c.ReferenceId,out var t) && !t.Rotation.HasValue) Error(owner,"rotation target must specify an angle."); }
                if (c.Kind == ConditionKind.Rotation && (c.Tolerance > 180 || Math.Abs(c.Number) > float.MaxValue)) Error(owner,"rotation tolerance must be <= 180 and angle representable as float.");
                if (c.Kind == ConditionKind.NamedState && entities.TryGetValue(c.EntityId ?? "",out var named) && named.Interactions.Toggle?.States.Contains(c.StateName) != true) Error(owner,$"invalid state name '{c.StateName}'.");
                if (c.Kind == ConditionKind.SnappedTo || c.Kind == ConditionKind.TargetOccupied) Reference(owner,c.ReferenceId,targets.Keys,"snap target");
                if (c.Kind == ConditionKind.Overlap && (c.Number < 0 || c.Number > 1)) Error(owner,"overlap threshold must be in [0,1].");
                if (c.Kind == ConditionKind.Distance && c.Number < 0) Error(owner,"distance threshold cannot be negative.");
                if (c.Kind == ConditionKind.Boolean || Numeric(c.Kind))
                {
                    Reference(owner,c.ReferenceId,variables.Keys,"variable");
                    var expected = c.Kind == ConditionKind.Boolean ? VariableType.Boolean : c.Kind == ConditionKind.Integer ? VariableType.Integer : VariableType.Float;
                    if (variables.TryGetValue(c.ReferenceId ?? "",out var v) && v.InitialValue.Type != expected) Error(owner,"incompatible variable condition type.");
                    if (c.Kind == ConditionKind.Integer && (c.Number < int.MinValue || c.Number > int.MaxValue || Math.Truncate(c.Number) != c.Number || c.Tolerance != 0)) Error(owner,"integer comparisons require an int32 threshold and zero tolerance.");
                }
                if (c.Kind == ConditionKind.SequenceComplete || c.Kind == ConditionKind.SequenceProgress)
                { Reference(owner,c.ReferenceId,sequences,"sequence"); if (c.Kind == ConditionKind.SequenceProgress && (c.Number < 0 || Math.Truncate(c.Number) != c.Number)) Error(owner,"sequence threshold must be a nonnegative integer."); }
            }
            foreach (var sequence in level.Sequences)
            {
                if (sequence == null) continue;
                if (sequence.Steps.Count < 1 || sequence.Steps.Count > 128) Error("Sequence " + sequence.Id,"requires 1..128 ordered steps.");
                foreach (var step in sequence.Steps) Trigger("Sequence " + sequence.Id,step);
            }
            foreach (var rule in level.Rules)
            {
                if (rule == null) continue; var owner = "Rule '" + rule.Id + "'";
                Trigger(owner,rule.Trigger);
                if (!Enum.IsDefined(typeof(RulePolicy),rule.Policy) || !Finite(rule.Cooldown) || rule.Cooldown < 0 || (rule.Policy == RulePolicy.Cooldown && rule.Cooldown <= 0) || (rule.Policy == RulePolicy.Bounded && rule.MaximumExecutions < 1)) Error(owner,"invalid execution policy, bounded count, or cooldown.");
                if (rule.Condition != null) { var count = 0; Condition(owner,rule.Condition,1,ref count); }
                if (rule.Actions.Count < 1 || rule.Actions.Count > 128) Error(owner,"requires 1..128 actions.");
                for (var i = 0; i < rule.Actions.Count; i++)
                {
                    var a = rule.Actions[i]; var at = owner + " action " + i;
                    if (a == null || !Enum.IsDefined(typeof(ActionKind),a.Kind)) { Error(at,"unsupported or missing action."); continue; }
                    if (!Finite(a.Duration) || a.Duration < 0 || !InteractionMath.Finite(a.X) || !InteractionMath.Finite(a.Y) || !InteractionMath.Finite(a.Angle)) Error(at,"action parameters/duration must be finite and duration nonnegative.");
                    var entityAction = (int)a.Kind <= (int)ActionKind.UnsnapEntity;
                    if (entityAction || a.EntityId != null) Entity(at,a.EntityId);
                    entities.TryGetValue(a.EntityId ?? "",out var e);
                    if (a.Kind == ActionKind.SetPosition && e != null)
                    {
                        var drag = e.Interactions.Drag;
                        if (drag == null) Error(at,"SetPosition requires Draggable.");
                        else
                        {
                            var b = drag.Bounds;
                            if (b != null && (a.X < b.MinX || a.X > b.MaxX || a.Y < b.MinY || a.Y > b.MaxY)) Error(at,"position lies outside movement bounds.");
                            if ((drag.Axis == MovementAxis.Horizontal && a.Y != e.Y) || (drag.Axis == MovementAxis.Vertical && a.X != e.X)) Error(at,"position conflicts with movement axis.");
                        }
                    }
                    if (a.Kind == ActionKind.SetRotation && e != null && e.Interactions.Rotation == null) Error(at,"SetRotation requires Rotatable.");
                    if (a.Kind == ActionKind.SetState && e != null && e.Interactions.Toggle?.States.Contains(a.Text) != true) Error(at,$"invalid state name '{a.Text}' or missing Toggleable.");
                    if (a.Kind == ActionKind.SnapEntity || a.Kind == ActionKind.UnsnapEntity)
                    {
                        if (e != null && e.Interactions.Snap == null) Error(at,"snap/unsnap requires Snappable.");
                        if (a.Kind == ActionKind.SnapEntity)
                        { Reference(at,a.ReferenceId,targets.Keys,"snap target"); if (e?.Interactions.Snap != null && !e.Interactions.Snap.TargetIds.Contains(a.ReferenceId)) Error(at,"snap target is not configured for this entity."); }
                    }
                    if (a.Kind == ActionKind.SetVariable || a.Kind == ActionKind.AddVariable)
                    {
                        Reference(at,a.ReferenceId,variables.Keys,"variable");
                        if (!a.Value.IsValid) Error(at,"variable value must use a supported type and a finite float.");
                        if (variables.TryGetValue(a.ReferenceId ?? "",out var v) && (v.InitialValue.Type != a.Value.Type || (a.Kind == ActionKind.AddVariable && v.InitialValue.Type == VariableType.Boolean))) Error(at,"incompatible variable assignment/increment type.");
                    }
                    if (a.Kind == ActionKind.ResetSequence) Reference(at,a.ReferenceId,sequences,"sequence");
                    if (a.Kind == ActionKind.RevealSymbol) Reference(at,a.ReferenceId,symbols,"symbol");
                    if (a.Kind == ActionKind.StartTimer || a.Kind == ActionKind.CancelTimer) Reference(at,a.ReferenceId,timers,"timer");
                    if (a.Kind == ActionKind.EnableRule || a.Kind == ActionKind.DisableRule) Reference(at,a.ReferenceId,rules,"rule");
                    if ((a.Kind == ActionKind.RequestSound || a.Kind == ActionKind.RequestFeedback) && string.IsNullOrWhiteSpace(a.Text)) Error(at,"presentation request key is missing.");
                }
            }
            return errors;
        }
        public static IReadOnlyList<string> Warnings(LevelDefinition level)
        {
            var warnings = new List<string>();
            foreach (var rule in level.Rules.Where(r => r?.Trigger != null && r.Policy == RulePolicy.Repeat && r.Cooldown == 0))
                foreach (var a in rule.Actions.Where(a => a != null))
                {
                    var cyclic = (a.Kind == ActionKind.AddVariable || a.Kind == ActionKind.SetVariable) && rule.Trigger.Kind == PuzzleEventKind.VariableChanged && (rule.Trigger.VariableId == null || rule.Trigger.VariableId == a.ReferenceId);
                    cyclic |= a.Kind == ActionKind.StartTimer && rule.Trigger.Kind == PuzzleEventKind.TimerElapsed && (rule.Trigger.TimerId == null || rule.Trigger.TimerId == a.ReferenceId);
                    cyclic |= a.Kind == ActionKind.SetState && rule.Trigger.Kind == PuzzleEventKind.EntityStateChanged && (rule.Trigger.EntityId == null || rule.Trigger.EntityId == a.EntityId);
                    if (cyclic) { warnings.Add($"Rule '{rule.Id}' may trigger itself; use a bounded/one-shot policy or cooldown. Runtime cycle limits still apply."); break; }
                }
            return warnings;
        }
    }
}
