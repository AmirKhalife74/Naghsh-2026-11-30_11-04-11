using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable] public sealed class AuthoredValue
    {
        public VariableType type;
        public bool boolean;
        public int integer;
        public float number;
        public VariableValue Snapshot()
        {
            switch (type)
            { case VariableType.Boolean: return VariableValue.Bool(boolean); case VariableType.Integer: return VariableValue.Int(integer); case VariableType.Float: return VariableValue.Real(number); default: throw new ArgumentException("Unsupported authored variable type."); }
        }
    }
    [Serializable] public sealed class AuthoredVariable
    {
        public string id;
        public AuthoredValue initialValue = new AuthoredValue();
        public VariableDefinition Snapshot() => new VariableDefinition(id,initialValue?.Snapshot() ?? throw new ArgumentException($"Variable '{id}' has no initial value."));
    }
    [Serializable] public sealed class AuthoredTrigger
    {
        public PuzzleEventKind kind = PuzzleEventKind.EntityTapped;
        public string fieldId,sourceId,receiverId,liquidTargetId;
        public string entityId, targetId, otherEntityId, variableId, timerId, symbolId, stateName;
        public bool filterBoolean, boolean;
        public bool filterValue;
        public AuthoredValue value = new AuthoredValue();
        public bool filterNumber;
        public double number, tolerance;
        public ComparisonOperator comparison;
        public bool filterBodyMode;public PhysicsBodyMode bodyMode=PhysicsBodyMode.Dynamic;
        private static string Optional(string s) => string.IsNullOrEmpty(s) ? null : s;
        public EventTriggerDefinition Snapshot() => new EventTriggerDefinition(kind,Optional(entityId),Optional(targetId),Optional(otherEntityId),
            Optional(variableId),Optional(timerId),Optional(symbolId),Optional(stateName),filterBoolean ? boolean : (bool?)null,
            filterValue ? value?.Snapshot() ?? throw new ArgumentException("Event typed-value filter is missing its value.") : (VariableValue?)null,
            filterNumber ? number : (double?)null,tolerance,comparison,filterBodyMode?bodyMode:(PhysicsBodyMode?)null,Optional(fieldId),Optional(sourceId),Optional(receiverId),Optional(liquidTargetId));
    }
    [Serializable] public sealed class AuthoredConditionNode
    {
        public ConditionKind kind;
        public string entityId, otherEntityId, referenceId, stateName;
        public Vector2 position;
        public double number, tolerance;
        public bool boolean = true;
        public ComparisonOperator comparison;
        [Tooltip("Root is node 0. ALL/ANY/NOT refer to child node indices. Every node must occur exactly once in the tree.")]
        public List<int> children = new List<int>();
        public PhysicsBodyMode bodyMode=PhysicsBodyMode.Dynamic;
        public static ConditionDefinition SnapshotTree(List<AuthoredConditionNode> nodes,string owner)
        {
            if (nodes == null || nodes.Count == 0) return null;
            if (nodes.Count > 256) throw new ArgumentException(owner + ": condition tree exceeds 256 nodes.");
            var visited = new HashSet<int>();
            ConditionDefinition Build(int index,int depth)
            {
                if (depth > 16 || index < 0 || index >= nodes.Count || !visited.Add(index) || nodes[index] == null)
                    throw new ArgumentException(owner + $": malformed condition tree at node {index}; check child indices, cycles, duplicate parents, and depth <= 16.");
                var n = nodes[index];
                var children = (n.children ?? new List<int>()).Select(child => Build(child,depth+1)).ToArray();
                return new ConditionDefinition(n.kind,n.entityId,n.otherEntityId,string.IsNullOrEmpty(n.referenceId) ? null : n.referenceId,
                    n.number,n.tolerance,n.boolean,n.stateName,n.comparison,n.position.x,n.position.y,children,n.bodyMode);
            }
            var tree = Build(0,1);
            if (visited.Count != nodes.Count) throw new ArgumentException(owner + ": unreachable nodes in condition tree; root is index 0.");
            return tree;
        }
    }
    [Serializable] public sealed class AuthoredAction
    {
        public ActionKind kind;
        public string entityId, referenceId, text;
        public Vector2 position;
        public float angle;
        public AuthoredValue value = new AuthoredValue();
        public double duration;
        public float physicsValue;
        public ActionDefinition Snapshot() => new ActionDefinition(kind,string.IsNullOrEmpty(entityId) ? null : entityId,referenceId,position.x,position.y,angle,text,
            value?.Snapshot() ?? default,duration,physicsValue);
    }
    [Serializable] public sealed class AuthoredRule
    {
        public string id;
        public bool enabled = true;
        public AuthoredTrigger trigger = new AuthoredTrigger();
        public List<AuthoredConditionNode> conditions = new List<AuthoredConditionNode>();
        public List<AuthoredAction> actions = new List<AuthoredAction>();
        public int priority;
        public RulePolicy policy = RulePolicy.Once;
        public int maximumExecutions = 1;
        public double cooldown;
        public RuleDefinition Snapshot() => new RuleDefinition(id,trigger?.Snapshot(),actions.Select(a => a?.Snapshot()),
            AuthoredConditionNode.SnapshotTree(conditions,"Rule '" + id + "'"),enabled,priority,policy,maximumExecutions,cooldown);
    }
    [Serializable] public sealed class AuthoredSequence
    {
        public string id;
        public bool resetOnInvalid = true;
        public List<AuthoredTrigger> steps = new List<AuthoredTrigger>();
        public SequenceDefinition Snapshot() => new SequenceDefinition(id,steps.Select(s => s?.Snapshot()),resetOnInvalid);
    }
}
