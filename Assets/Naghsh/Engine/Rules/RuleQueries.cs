using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public static class RuleComparison
    {
        public static bool Compare(double actual, double expected, ComparisonOperator op, double tolerance = 0)
        {
            switch (op)
            {
                case ComparisonOperator.Equal: return Math.Abs(actual - expected) <= tolerance;
                case ComparisonOperator.NotEqual: return Math.Abs(actual - expected) > tolerance;
                case ComparisonOperator.Less: return actual < expected - tolerance;
                case ComparisonOperator.LessOrEqual: return actual <= expected + tolerance;
                case ComparisonOperator.Greater: return actual > expected + tolerance;
                case ComparisonOperator.GreaterOrEqual: return actual >= expected - tolerance;
                default: return false;
            }
        }
    }
    public static class RuleEventMatcher
    {
        public static bool IsTriggerable(PuzzleEventKind kind)
        {
            if(LiquidValidator.IsEvent(kind))return true;
            if(OpticalValidator.IsEvent(kind))return true;
            if(ForceFieldValidator.IsEvent(kind))return true;
            switch (kind)
            {
                case PuzzleEventKind.Started: case PuzzleEventKind.EntityTapped: case PuzzleEventKind.DragStarted:
                case PuzzleEventKind.EntityMoved: case PuzzleEventKind.DragEnded: case PuzzleEventKind.EntityRotated:
                case PuzzleEventKind.EntitySnapped: case PuzzleEventKind.EntityUnsnapped: case PuzzleEventKind.EntityStateChanged:
                case PuzzleEventKind.OverlapStarted: case PuzzleEventKind.OverlapEnded: case PuzzleEventKind.VariableChanged:
                case PuzzleEventKind.TimerElapsed: case PuzzleEventKind.EntityVisibilityChanged: case PuzzleEventKind.EntityLockChanged:
                case PuzzleEventKind.EntityInteractionEnabledChanged: case PuzzleEventKind.SymbolRevealed:
                case PuzzleEventKind.CollisionStarted:case PuzzleEventKind.CollisionEnded:case PuzzleEventKind.TriggerEntered:case PuzzleEventKind.TriggerExited:case PuzzleEventKind.PhysicsBodyModeChanged:return true;
                default: return false;
            }
        }
        public static bool Matches(EventTriggerDefinition trigger, PuzzleEvent e)
        {
            if(trigger.LiquidTargetId!=null&&(e as LiquidEvent)?.ReferenceId!=trigger.LiquidTargetId)return false;
            if(trigger.SourceId!=null&&(e as OpticalEvent)?.SourceId!=trigger.SourceId)return false;
            if(trigger.ReceiverId!=null&&(e as OpticalEvent)?.ReceiverId!=trigger.ReceiverId)return false;
            if(trigger.FieldId!=null&&(e as ForceFieldEvent)?.FieldId!=trigger.FieldId)return false;
            if (trigger.Kind != e.Kind || !IsTriggerable(e.Kind)) return false;
            if (!string.IsNullOrEmpty(trigger.EntityId) && (!(e is EntityInteractionEvent entity) || entity.EntityId != trigger.EntityId)) return false;
            if (!string.IsNullOrEmpty(trigger.TargetId) && (e is EntitySnappedEvent s ? s.TargetId : (e as EntityUnsnappedEvent)?.TargetId) != trigger.TargetId) return false;
            if (!string.IsNullOrEmpty(trigger.OtherEntityId) && (e is PhysicsContactEvent contact ? contact.OtherEntityId : (e is MagneticRangeEvent magnetic ? magnetic.OtherEntityId : (e as OverlapChangedEvent)?.OtherEntityId)) != trigger.OtherEntityId) return false;
            if (!string.IsNullOrEmpty(trigger.VariableId) && (e as VariableChangedEvent)?.VariableId != trigger.VariableId) return false;
            if (!string.IsNullOrEmpty(trigger.TimerId) && (e as TimerElapsedEvent)?.TimerId != trigger.TimerId) return false;
            if (!string.IsNullOrEmpty(trigger.SymbolId) && (e as SymbolRevealedEvent)?.SymbolId != trigger.SymbolId) return false;
            if (trigger.StateName != null && (e as EntityStateChangedEvent)?.State != trigger.StateName) return false;
            if (trigger.BodyMode.HasValue && (e as PhysicsBodyModeChangedEvent)?.Mode != trigger.BodyMode.Value) return false;
            if (trigger.Value.HasValue && (!(e is VariableChangedEvent v) || !v.Value.Equals(trigger.Value.Value))) return false;
            if (trigger.Boolean.HasValue)
            {
                bool? value = null;
                if (e is DragEndedEvent drop) value = drop.DropAccepted;
                else if (e is EntityVisibilityChangedEvent visibility) value = visibility.Visible;
                else if (e is EntityLockChangedEvent locked) value = locked.Locked;
                else if (e is EntityInteractionEnabledChangedEvent enabled) value = enabled.Enabled;
                else if (e is EntitySnappedEvent snapped) value = snapped.Locked;
                if (value != trigger.Boolean.Value) return false;
            }
            if (trigger.Number.HasValue)
            {
                double? value = null;
                if(e is LiquidEvent liquid)value=liquid.Value;
                else if (e is EntityRotatedEvent angle) value = angle.Angle;
                else if (e is OverlapChangedEvent overlap) value = overlap.Ratio;
                else if (e is PhysicsContactEvent physical) value = physical.RelativeSpeed;
                else if (e is VariableChangedEvent variable && variable.Value.Type != VariableType.Boolean) value = variable.Value.Number;
                if (!value.HasValue || !RuleComparison.Compare(value.Value,trigger.Number.Value,trigger.Comparison,trigger.Tolerance)) return false;
            }
            return true;
        }
    }
    public sealed class RuleExecutionContext
    {
        public LevelDefinition Definition { get; } public LevelState State { get; } public InteractionSystem Interactions { get; }
        public long Generation { get; }
        public PhysicsSystem Physics { get; }
        public ForceFieldSystem Environment { get; } public OpticalSolver Optics { get; } public LiquidSimulation Liquids { get; }
        public IReadOnlyDictionary<string,SnapTargetDefinition> Targets { get; }
        public RuleExecutionContext(LevelDefinition definition, LevelState state, InteractionSystem interactions, long generation, PhysicsSystem physics = null, ForceFieldSystem environment = null, OpticalSolver optics=null, LiquidSimulation liquids=null)
        { Definition = definition; State = state; Interactions = interactions; Generation = generation; Physics=physics; Environment=environment; Optics=optics; Liquids=liquids; Targets = new ReadOnlyDictionary<string,SnapTargetDefinition>(definition.SnapTargets.ToDictionary(t => t.Id,StringComparer.Ordinal)); }
    }
    public static class RuleConditions
    {
        public static bool Evaluate(ConditionDefinition c, RuleExecutionContext context)
        {
            if (c == null) return true;
            var s = context.State;
            switch (c.Kind)
            {
                case ConditionKind.All: foreach (var child in c.Children) if (!Evaluate(child,context)) return false; return true;
                case ConditionKind.Any: foreach (var child in c.Children) if (Evaluate(child,context)) return true; return false;
                case ConditionKind.Not: return !Evaluate(c.Children[0],context);
                case ConditionKind.Position:
                    var x = c.X; var y = c.Y;
                    if (!string.IsNullOrEmpty(c.ReferenceId)) { x = context.Targets[c.ReferenceId].X; y = context.Targets[c.ReferenceId].Y; }
                    return InteractionMath.Distance(s.Entities[c.EntityId].X,s.Entities[c.EntityId].Y,x,y) <= c.Tolerance;
                case ConditionKind.Distance: return RuleComparison.Compare(InteractionMath.Distance(s.Entities[c.EntityId].X,s.Entities[c.EntityId].Y,s.Entities[c.OtherEntityId].X,s.Entities[c.OtherEntityId].Y),c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.Rotation:
                    var angle = string.IsNullOrEmpty(c.ReferenceId) ? (float)c.Number : context.Targets[c.ReferenceId].Rotation.Value;
                    return Math.Abs(InteractionMath.DeltaAngle(s.Entities[c.EntityId].Rotation,angle)) <= c.Tolerance;
                case ConditionKind.NamedState: return s.Entities[c.EntityId].LogicalState == c.StateName;
                case ConditionKind.Visible: return s.Entities[c.EntityId].Visible == c.Boolean;
                case ConditionKind.Locked: return s.Entities[c.EntityId].Locked == c.Boolean;
                case ConditionKind.SnappedTo: return s.Entities[c.EntityId].SnapTargetId == c.ReferenceId;
                case ConditionKind.TargetOccupied: return context.Interactions.IsTargetOccupied(c.ReferenceId) == c.Boolean;
                case ConditionKind.Overlap: var ratio = context.Interactions.QueryOverlap(c.EntityId,c.OtherEntityId); return ratio > 0 && ratio >= c.Number;
                case ConditionKind.Boolean: return s.Variables[c.ReferenceId].Boolean == c.Boolean;
                case ConditionKind.Integer: case ConditionKind.Float: return RuleComparison.Compare(s.Variables[c.ReferenceId].Number,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.SequenceComplete: return s.Sequences[c.ReferenceId].Complete == c.Boolean;
                case ConditionKind.SequenceProgress: return RuleComparison.Compare(s.Sequences[c.ReferenceId].Progress,c.Number,c.Comparison);
                case ConditionKind.LiquidVolume:return RuleComparison.Compare(context.Liquids.Containers[c.ReferenceId].Volume,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.LiquidFillRatio:return RuleComparison.Compare(context.Liquids.Containers[c.ReferenceId].FillRatio,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.LiquidEmpty:return context.Liquids.Containers[c.ReferenceId].Empty==c.Boolean;
                case ConditionKind.LiquidFull:return context.Liquids.Containers[c.ReferenceId].Full==c.Boolean;
                case ConditionKind.LiquidSourceEnabled:return context.Liquids.Sources[c.ReferenceId].Enabled==c.Boolean;
                case ConditionKind.LiquidSupply:var supply=context.Liquids.Sources[c.ReferenceId];return RuleComparison.Compare(supply.Infinite?double.PositiveInfinity:supply.Remaining,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.LiquidValveOpen:return context.Liquids.Valves[c.ReferenceId].Open==c.Boolean;
                case ConditionKind.LiquidFlowActive:return context.Liquids.Connections[c.ReferenceId].Active==c.Boolean;
                case ConditionKind.BodyInsideLiquid:return (context.Liquids.SubmergedFraction(c.EntityId,c.ReferenceId)>LiquidMath.Epsilon)==c.Boolean;
                case ConditionKind.LiquidSubmerged:return RuleComparison.Compare(context.Liquids.SubmergedFraction(c.EntityId,c.ReferenceId),c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.LightSourceEnabled:return context.Optics.Sources[c.ReferenceId].Enabled==c.Boolean;
                case ConditionKind.ReceiverIlluminated:return context.Optics.Receivers[c.ReferenceId].Illuminated==c.Boolean;
                case ConditionKind.ReceiverIntensity:return RuleComparison.Compare(context.Optics.Receivers[c.ReferenceId].Intensity,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.ReceiverColorMatches:return context.Optics.Receivers[c.ReferenceId].ColorMatched==c.Boolean;
                case ConditionKind.ReceiverBySource:return context.Optics.IlluminatedBy(c.ReferenceId,c.StateName)==c.Boolean;
                case ConditionKind.ShadowCoverage:return RuleComparison.Compare(context.Optics.Shadows[c.ReferenceId].Coverage,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.ShadowPatternMatches:return context.Optics.Shadows[c.ReferenceId].PatternMatched==c.Boolean;
                case ConditionKind.ReceiverDuration:return RuleComparison.Compare(context.Optics.Receivers[c.ReferenceId].Duration,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.FieldEnabled:return context.Environment.Fields[c.ReferenceId].Enabled==c.Boolean;
                case ConditionKind.EntityInsideField:return context.Environment.Inside(c.ReferenceId,c.EntityId)==c.Boolean;
                case ConditionKind.FieldStrength:return RuleComparison.Compare(context.Environment.Fields[c.ReferenceId].Strength,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.FieldDirection:
                    context.Environment.TryWorldField(c.ReferenceId,out _,out _,out var dx,out var dy);
                    return Math.Abs(InteractionMath.DeltaAngle((float)(Math.Atan2(dy,dx)*180/Math.PI),(float)(Math.Atan2(c.Y,c.X)*180/Math.PI)))<=c.Tolerance;
                case ConditionKind.HasMagneticResponse:return context.Environment.HasResponse(c.EntityId)==c.Boolean;
                case ConditionKind.MagneticPolarity:return Enum.TryParse<MagneticPolarity>(c.StateName,out var polarity)&&context.Environment.Polarities[c.EntityId]==polarity;
                case ConditionKind.MagneticDistance:return context.Environment.HasResponse(c.EntityId)&&context.Environment.HasResponse(c.OtherEntityId)&&RuleComparison.Compare(InteractionMath.Distance(s.Entities[c.EntityId].X,s.Entities[c.EntityId].Y,s.Entities[c.OtherEntityId].X,s.Entities[c.OtherEntityId].Y),c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.PhysicsTouching:return context.Physics.Touching(c.EntityId,c.OtherEntityId)==c.Boolean;
                case ConditionKind.PhysicsInsideTrigger:return context.Physics.InsideTrigger(c.EntityId,c.OtherEntityId)==c.Boolean;
                case ConditionKind.PhysicsMode:return s.PhysicsBodies[c.EntityId].Mode==c.BodyMode;
                case ConditionKind.PhysicsMass:return RuleComparison.Compare(s.PhysicsBodies[c.EntityId].Mass,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.PhysicsSpeed:return RuleComparison.Compare(s.PhysicsBodies[c.EntityId].Speed,c.Number,c.Comparison,c.Tolerance);
                case ConditionKind.PhysicsMaterial:return s.PhysicsBodies[c.EntityId].MaterialId==c.ReferenceId;
                default: return false;
            }
        }
    }
}
