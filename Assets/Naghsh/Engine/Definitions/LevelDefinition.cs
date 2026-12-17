using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Naghsh.Engine
{
    [Serializable]
    public sealed class EntityDefinition
    {
        public string Id { get; }
        public string AssetId { get; }
        public float X { get; }
        public float Y { get; }
        public bool InitiallyVisible { get; }
        public float Rotation { get; }
        public float Width { get; }
        public float Height { get; }
        public string Category { get; }
        public string InitialLogicalState { get; }
        public bool InitiallyLocked { get; }
        public string InitialSnapTargetId { get; }
        public InteractionDefinition Interactions { get; }
        public bool InitiallyInteractionEnabled { get; }
        public PhysicsBodyDefinition Physics { get; }
        public EntityDefinition(string id, string assetId, float x = 0, float y = 0, bool initiallyVisible = true,
            float rotation = 0, float width = 110, float height = 110, string category = "",
            string initialLogicalState = "", bool initiallyLocked = false, string initialSnapTargetId = null,
            InteractionDefinition interactions = null, bool initiallyInteractionEnabled = true, PhysicsBodyDefinition physics = null)
        { Id = id; AssetId = assetId; X = x; Y = y; InitiallyVisible = initiallyVisible;
          Rotation = rotation; Width = width; Height = height; Category = category;
          InitialLogicalState = initialLogicalState; InitiallyLocked = initiallyLocked; InitialSnapTargetId = initialSnapTargetId;
          Interactions = interactions ?? new InteractionDefinition(); InitiallyInteractionEnabled = initiallyInteractionEnabled; Physics = physics; }
    }

    [Serializable]
    public sealed class SymbolDefinition
    {
        public string Id { get; }
        public string DisplayText { get; }
        public SymbolDefinition(string id, string displayText) { Id = id; DisplayText = displayText; }
    }

    [Serializable]
    public sealed class AnswerDefinition
    {
        public ReadOnlyCollection<string> SymbolIds { get; }
        // Ordered answers compare slot by slot; unordered answers compare as a multiset.
        public bool Ordered { get; }
        public AnswerDefinition(IEnumerable<string> symbolIds, bool ordered = true)
        { SymbolIds = Array.AsReadOnly((symbolIds ?? Array.Empty<string>()).ToArray()); Ordered = ordered; }
    }

    [Serializable]
    public sealed class HintDefinition
    {
        public string Id { get; }
        public string Text { get; }
        public HintDefinition(string id, string text) { Id = id; Text = text; }
    }

    // Immutable snapshots. A future JSON adapter constructs these same domain objects.
    [Serializable]
    public sealed class LevelDefinition
    {
        public string Id { get; }
        public int SchemaVersion { get; }
        public int ContentRevision { get; }
        public string DisplayName { get; }
        public ReadOnlyCollection<EntityDefinition> Entities { get; }
        public ReadOnlyCollection<SymbolDefinition> Symbols { get; }
        public AnswerDefinition Answer { get; }
        public ReadOnlyCollection<SnapTargetDefinition> SnapTargets { get; }
        public ReadOnlyCollection<VariableDefinition> Variables { get; }
        public ReadOnlyCollection<RuleDefinition> Rules { get; }
        public ReadOnlyCollection<SequenceDefinition> Sequences { get; }
        public ReadOnlyCollection<string> TimerIds { get; }
        public RuleLimits RuleLimits { get; }
        public ReadOnlyCollection<PhysicalMaterialDefinition> PhysicalMaterials { get; }
        public PhysicsWorldDefinition PhysicsWorld { get; }
        public ReadOnlyCollection<ForceFieldDefinition> ForceFields { get; }
        public float MaximumEnvironmentalForce { get; }
        public OpticalDefinition Optics { get; } public LiquidSystemDefinition Liquids { get; }
        // Legacy external references; nonempty values are rejected until supported.
        public ReadOnlyCollection<string> HintIds { get; }
        public ReadOnlyCollection<string> RuleIds { get; }
        // Inline authored hints; HintIds stays reserved for unsupported external references.
        public ReadOnlyCollection<HintDefinition> Hints { get; }
        public LevelDefinition(string id, int schemaVersion, int contentRevision, string displayName,
            IEnumerable<EntityDefinition> entities, IEnumerable<SymbolDefinition> symbols, AnswerDefinition answer,
            IEnumerable<string> hintIds = null, IEnumerable<string> ruleIds = null, IEnumerable<SnapTargetDefinition> snapTargets = null,
            IEnumerable<VariableDefinition> variables = null, IEnumerable<RuleDefinition> rules = null,
            IEnumerable<SequenceDefinition> sequences = null, IEnumerable<string> timerIds = null, RuleLimits ruleLimits = null, IEnumerable<PhysicalMaterialDefinition> physicalMaterials = null, PhysicsWorldDefinition physicsWorld = null, IEnumerable<ForceFieldDefinition> forceFields = null, float maximumEnvironmentalForce = 100, OpticalDefinition optics=null, LiquidSystemDefinition liquids=null, IEnumerable<HintDefinition> hints=null)
        {
            Optics=optics??new OpticalDefinition();Liquids=liquids??new LiquidSystemDefinition();
            ForceFields = Array.AsReadOnly((forceFields ?? Array.Empty<ForceFieldDefinition>()).ToArray()); MaximumEnvironmentalForce=maximumEnvironmentalForce;
            Id = id; SchemaVersion = schemaVersion; ContentRevision = contentRevision; DisplayName = displayName;
            Entities = Array.AsReadOnly((entities ?? Array.Empty<EntityDefinition>()).ToArray());
            Symbols = Array.AsReadOnly((symbols ?? Array.Empty<SymbolDefinition>()).ToArray());
            Answer = answer;
            SnapTargets = Array.AsReadOnly((snapTargets ?? Array.Empty<SnapTargetDefinition>()).ToArray());
            PhysicalMaterials = Array.AsReadOnly((physicalMaterials ?? Array.Empty<PhysicalMaterialDefinition>()).ToArray()); PhysicsWorld = physicsWorld ?? new PhysicsWorldDefinition();
            Variables = Array.AsReadOnly((variables ?? Array.Empty<VariableDefinition>()).ToArray());
            Rules = Array.AsReadOnly((rules ?? Array.Empty<RuleDefinition>()).ToArray());
            Sequences = Array.AsReadOnly((sequences ?? Array.Empty<SequenceDefinition>()).ToArray());
            TimerIds = Array.AsReadOnly((timerIds ?? Array.Empty<string>()).ToArray()); RuleLimits = ruleLimits ?? new RuleLimits();
            HintIds = Array.AsReadOnly((hintIds ?? Array.Empty<string>()).ToArray());
            RuleIds = Array.AsReadOnly((ruleIds ?? Array.Empty<string>()).ToArray());
            Hints = Array.AsReadOnly((hints ?? Array.Empty<HintDefinition>()).ToArray());
        }
    }
}
