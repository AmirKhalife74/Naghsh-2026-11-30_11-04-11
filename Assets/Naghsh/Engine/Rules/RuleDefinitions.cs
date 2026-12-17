using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public enum VariableType { Boolean, Integer, Float }
    [Serializable]
    public readonly struct VariableValue : IEquatable<VariableValue>
    {
        public VariableType Type { get; }
        public bool Boolean { get; }
        public int Integer { get; }
        public float Float { get; }
        private VariableValue(VariableType type, bool b, int i, float f) { Type = type; Boolean = b; Integer = i; Float = f; }
        public static VariableValue Bool(bool value) => new VariableValue(VariableType.Boolean,value,0,0);
        public static VariableValue Int(int value) => new VariableValue(VariableType.Integer,false,value,0);
        public static VariableValue Real(float value) => new VariableValue(VariableType.Float,false,0,value);
        public double Number => Type == VariableType.Integer ? Integer : Float;
        public bool IsValid => Enum.IsDefined(typeof(VariableType),Type) && (Type != VariableType.Float || InteractionMath.Finite(Float));
        public bool Equals(VariableValue other) => Type == other.Type && (Type == VariableType.Boolean ? Boolean == other.Boolean : Number == other.Number);
        public override bool Equals(object obj) => obj is VariableValue value && Equals(value);
        public override int GetHashCode() => ((int)Type * 397) ^ (Type == VariableType.Boolean ? Boolean.GetHashCode() : Number.GetHashCode());
        public override string ToString() => Type == VariableType.Boolean ? Boolean.ToString() : Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    [Serializable]
    public sealed class VariableDefinition
    {
        public string Id { get; } public VariableValue InitialValue { get; }
        public VariableDefinition(string id, VariableValue value) { Id = id; InitialValue = value; }
    }
    public enum ComparisonOperator { Equal, NotEqual, Less, LessOrEqual, Greater, GreaterOrEqual }
    public enum ConditionKind { All, Any, Not, Position, Distance, Rotation, NamedState, Visible, Locked, SnappedTo,
        TargetOccupied, Overlap, Boolean, Integer, Float, SequenceComplete, SequenceProgress, PhysicsTouching, PhysicsInsideTrigger, PhysicsMode, PhysicsMass, PhysicsSpeed, PhysicsMaterial, FieldEnabled, EntityInsideField, FieldStrength, FieldDirection, HasMagneticResponse, MagneticPolarity, MagneticDistance, LightSourceEnabled, ReceiverIlluminated, ReceiverIntensity, ReceiverColorMatches, ReceiverBySource, ShadowCoverage, ShadowPatternMatches, ReceiverDuration, LiquidVolume, LiquidFillRatio, LiquidEmpty, LiquidFull, LiquidSourceEnabled, LiquidSupply, LiquidValveOpen, LiquidFlowActive, BodyInsideLiquid, LiquidSubmerged }
    [Serializable]
    public sealed class ConditionDefinition
    {
        public ConditionKind Kind { get; }
        public string EntityId { get; } public string OtherEntityId { get; } public string ReferenceId { get; }
        public float X { get; } public float Y { get; } public double Number { get; } public double Tolerance { get; }
        public bool Boolean { get; } public string StateName { get; } public ComparisonOperator Comparison { get; }
        public ReadOnlyCollection<ConditionDefinition> Children { get; }
        public PhysicsBodyMode BodyMode { get; }
        public ConditionDefinition(ConditionKind kind, string entityId = null, string otherEntityId = null, string referenceId = null,
            double number = 0, double tolerance = 0, bool boolean = true, string stateName = null,
            ComparisonOperator comparison = ComparisonOperator.Equal, float x = 0, float y = 0, IEnumerable<ConditionDefinition> children = null, PhysicsBodyMode bodyMode = PhysicsBodyMode.Dynamic)
        { Kind = kind; EntityId = entityId; OtherEntityId = otherEntityId; ReferenceId = referenceId; Number = number;
          Tolerance = tolerance; Boolean = boolean; StateName = stateName; BodyMode=bodyMode; Comparison = comparison; X = x; Y = y;
          Children = Array.AsReadOnly((children ?? Array.Empty<ConditionDefinition>()).ToArray()); }
    }
    [Serializable]
    public sealed class EventTriggerDefinition
    {
        public PuzzleEventKind Kind { get; }
        public string EntityId { get; } public string TargetId { get; } public string OtherEntityId { get; }
        public string VariableId { get; } public string TimerId { get; } public string SymbolId { get; }
        public string StateName { get; } public bool? Boolean { get; } public VariableValue? Value { get; }
        public string LiquidTargetId { get; } public string FieldId { get; } public string SourceId { get; } public string ReceiverId { get; }
        public PhysicsBodyMode? BodyMode { get; }
        public double? Number { get; } public double Tolerance { get; } public ComparisonOperator Comparison { get; }
        public EventTriggerDefinition(PuzzleEventKind kind, string entityId = null, string targetId = null, string otherEntityId = null,
            string variableId = null, string timerId = null, string symbolId = null, string stateName = null, bool? boolean = null,
            VariableValue? value = null, double? number = null, double tolerance = 0, ComparisonOperator comparison = ComparisonOperator.Equal, PhysicsBodyMode? bodyMode = null, string fieldId = null, string sourceId=null, string receiverId=null, string liquidTargetId=null)
        { LiquidTargetId=liquidTargetId; SourceId=sourceId;ReceiverId=receiverId;FieldId=fieldId; Kind = kind; EntityId = entityId; TargetId = targetId; OtherEntityId = otherEntityId; VariableId = variableId;
          TimerId = timerId; SymbolId = symbolId; StateName = stateName; Boolean = boolean; Value = value; Number = number;
          Tolerance = tolerance; Comparison = comparison; BodyMode=bodyMode; }
    }
    public enum RulePolicy { Once, Repeat, Bounded, Cooldown }
    public enum ActionKind { SetPosition, SetRotation, SetState, RevealEntity, HideEntity, LockEntity, UnlockEntity,
        EnableInteraction, DisableInteraction, SnapEntity, UnsnapEntity, SetVariable, AddVariable, ResetSequence,
        RevealSymbol, RequestSound, RequestFeedback, StartTimer, CancelTimer, EnableRule, DisableRule,
        ApplyForce, ApplyImpulse, ApplyTorque, SetLinearVelocity, SetAngularVelocity, EnableGravity, DisableGravity, SetGravityScale,
        FreezeBody, UnfreezeBody, WakeBody, SleepBody, EnableCollider, DisableCollider, EnableField, DisableField, SetFieldStrength, SetFieldDirection, SetFieldRange, SetFieldPosition, SetMagneticPolarity, EnableLightSource, DisableLightSource, SetLightIntensity, SetLightColor, SetLightDirection, SetLightRange, EnableOpticalSurface, DisableOpticalSurface, SetOpticalReflectivity, SetOpticalTransmission, SetOpticalAttenuation, EnableLiquidSource, DisableLiquidSource, EnableLiquidDrain, DisableLiquidDrain, OpenLiquidValve, CloseLiquidValve, SetLiquidValveOpening, EnableLiquidConnection, DisableLiquidConnection, SetLiquidFlowRate, TransferLiquid, TransferLiquidUntilBlocked, AddLiquid, RemoveLiquid }
    [Serializable]
    public sealed class ActionDefinition
    {
        public ActionKind Kind { get; } public string EntityId { get; } public string ReferenceId { get; }
        public float X { get; } public float Y { get; } public float Angle { get; } public string Text { get; }
        public VariableValue Value { get; } public double Duration { get; } public float PhysicsValue { get; }
        public ActionDefinition(ActionKind kind, string entityId = null, string referenceId = null, float x = 0, float y = 0,
            float angle = 0, string text = null, VariableValue value = default, double duration = 0, float physicsValue = 0)
        { Kind = kind; EntityId = entityId; ReferenceId = referenceId; X = x; Y = y; Angle = angle; Text = text; Value = value; Duration = duration; PhysicsValue=physicsValue; }
    }
    [Serializable]
    public sealed class RuleDefinition
    {
        public string Id { get; } public bool Enabled { get; } public EventTriggerDefinition Trigger { get; }
        public ConditionDefinition Condition { get; } public ReadOnlyCollection<ActionDefinition> Actions { get; }
        public int Priority { get; } public RulePolicy Policy { get; } public int MaximumExecutions { get; } public double Cooldown { get; }
        public RuleDefinition(string id, EventTriggerDefinition trigger, IEnumerable<ActionDefinition> actions, ConditionDefinition condition = null,
            bool enabled = true, int priority = 0, RulePolicy policy = RulePolicy.Once, int maximumExecutions = 1, double cooldown = 0)
        { Id = id; Trigger = trigger; Condition = condition; Enabled = enabled; Priority = priority; Policy = policy;
          MaximumExecutions = maximumExecutions; Cooldown = cooldown; Actions = Array.AsReadOnly((actions ?? Array.Empty<ActionDefinition>()).ToArray()); }
        public string Summary => $"{Id}: {Trigger?.Kind} → {Actions.Count} actions ({Policy}, priority {Priority})";
    }
    [Serializable]
    public sealed class SequenceDefinition
    {
        public string Id { get; } public ReadOnlyCollection<EventTriggerDefinition> Steps { get; } public bool ResetOnInvalid { get; }
        public SequenceDefinition(string id, IEnumerable<EventTriggerDefinition> steps, bool resetOnInvalid = true)
        { Id = id; Steps = Array.AsReadOnly((steps ?? Array.Empty<EventTriggerDefinition>()).ToArray()); ResetOnInvalid = resetOnInvalid; }
    }
    [Serializable]
    public sealed class RuleLimits
    {
        public int MaximumExecutionsPerCycle { get; } public int MaximumQueuedEvents { get; }
        public RuleLimits(int maximumExecutionsPerCycle = 128, int maximumQueuedEvents = 1024)
        { MaximumExecutionsPerCycle = maximumExecutionsPerCycle; MaximumQueuedEvents = maximumQueuedEvents; }
    }
}
