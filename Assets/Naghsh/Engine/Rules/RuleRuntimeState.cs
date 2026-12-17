using System;
namespace Naghsh.Engine
{
    [Serializable]
    public sealed class RuleExecutionState
    {
        public bool Enabled { get; internal set; }
        public int ExecutionCount { get; internal set; }
        public double LastExecutionTime { get; internal set; } = double.NegativeInfinity;
        internal RuleExecutionState(RuleDefinition definition) { Enabled = definition.Enabled; }
    }
    [Serializable]
    public sealed class SequenceState
    {
        public int Progress { get; internal set; }
        public bool Complete { get; internal set; }
    }
}
