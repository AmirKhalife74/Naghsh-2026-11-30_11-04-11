using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Naghsh.Engine
{
    [Serializable]
    public sealed class EntityState
    {
        public string Id { get; }
        public float X { get; set; }
        public float Y { get; set; }
        public bool Visible { get; set; }
        public float Rotation { get; internal set; }
        public string LogicalState { get; internal set; }
        public bool Locked { get; internal set; }
        public bool InteractionEnabled { get; internal set; }
        public string SnapTargetId { get; internal set; }
        internal EntityState(EntityDefinition definition)
        { Id = definition.Id; X = definition.X; Y = definition.Y; Visible = definition.InitiallyVisible;
          Rotation = InteractionMath.NormalizeAngle(definition.Rotation); LogicalState = definition.InitialLogicalState;
          Locked = definition.InitiallyLocked; InteractionEnabled = definition.InitiallyInteractionEnabled; SnapTargetId = definition.InitialSnapTargetId; }
    }
    public enum LevelStatus { Loaded, Started, Completed }
    [Serializable]
    public sealed class LevelState
    {
        public string LevelId { get; }
        public LevelStatus Status { get; internal set; }
        public ReadOnlyDictionary<string, EntityState> Entities { get; }
        public ReadOnlyDictionary<string, PhysicsBodyState> PhysicsBodies { get; }
        public ReadOnlyDictionary<string, VariableValue> Variables { get; }
        public ReadOnlyDictionary<string, RuleExecutionState> Rules { get; }
        public ReadOnlyDictionary<string, SequenceState> Sequences { get; }
        public ReadOnlyCollection<string> RevealedSymbols { get; }
        private readonly Dictionary<string, VariableValue> variables = new Dictionary<string, VariableValue>(StringComparer.Ordinal);
        private readonly List<string> revealedSymbols = new List<string>();
        internal bool SetVariable(string id, VariableValue value) { if (variables[id].Equals(value)) return false; variables[id] = value; return true; }
        internal bool RevealSymbol(string id) { if (revealedSymbols.Contains(id)) return false; revealedSymbols.Add(id); return true; }
        internal LevelState(LevelDefinition definition)
        {
            foreach (var variable in definition.Variables) variables.Add(variable.Id, variable.InitialValue);
            Variables = new ReadOnlyDictionary<string, VariableValue>(variables);
            var rules = new Dictionary<string, RuleExecutionState>(StringComparer.Ordinal);
            foreach (var rule in definition.Rules) rules.Add(rule.Id,new RuleExecutionState(rule));
            Rules = new ReadOnlyDictionary<string, RuleExecutionState>(rules);
            var sequences = new Dictionary<string, SequenceState>(StringComparer.Ordinal);
            foreach (var sequence in definition.Sequences) sequences.Add(sequence.Id,new SequenceState());
            Sequences = new ReadOnlyDictionary<string, SequenceState>(sequences); RevealedSymbols = revealedSymbols.AsReadOnly();
            LevelId = definition.Id; Status = LevelStatus.Loaded;
            var entities = new Dictionary<string, EntityState>(StringComparer.Ordinal);
            foreach (var entity in definition.Entities) entities.Add(entity.Id, new EntityState(entity));
            foreach (var entity in entities.Values)
            {
                if (string.IsNullOrEmpty(entity.SnapTargetId)) continue;
                foreach (var target in definition.SnapTargets)
                    if (target.Id == entity.SnapTargetId)
                    { entity.X = target.X; entity.Y = target.Y;
                      if (target.Rotation.HasValue) entity.Rotation = InteractionMath.NormalizeAngle(target.Rotation.Value);
                      entity.Locked |= target.LockOnSnap; break; }
            }
            Entities = new ReadOnlyDictionary<string, EntityState>(entities);
            var bodies=new Dictionary<string,PhysicsBodyState>(StringComparer.Ordinal);
            foreach(var entity in definition.Entities)
            {
                if(entity.Physics==null)continue;
                PhysicalMaterialDefinition material=null;
                foreach(var candidate in definition.PhysicalMaterials)if(candidate.Id==entity.Physics.MaterialId){material=candidate;break;}
                var body=new PhysicsBodyState(entity,material); var pose=entities[entity.Id];
                body.PreviousPose=new PhysicsSnapshot(pose.X,pose.Y,pose.Rotation,body.VelocityX,body.VelocityY,body.AngularVelocity);
                bodies.Add(entity.Id,body);
            }
            PhysicsBodies=new ReadOnlyDictionary<string,PhysicsBodyState>(bodies);
        }
    }
}
