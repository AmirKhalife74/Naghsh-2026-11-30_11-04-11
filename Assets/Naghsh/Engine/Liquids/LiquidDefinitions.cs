using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public enum LiquidOverflow { Stop, Route, Spill }
    public enum LiquidFlowMode { Constant, Gravity, Commanded, Overflow }
    public enum LiquidReceiverKind { Volume, FillRatio, Empty, Full, Flow, Submerged }
    public sealed class LiquidDefinition
    {
        public string Id { get; } public OpticalColor Color { get; } public double Density { get; } public double FlowMultiplier { get; }
        public LiquidDefinition(string id="water",OpticalColor? color=null,double density=1,double flowMultiplier=1){Id=id;Color=color??new OpticalColor(.15,.55,1);Density=density;FlowMultiplier=flowMultiplier;}
    }
    public sealed class LiquidContainerDefinition
    {
        public string Id { get; } public string LiquidId { get; } public double Capacity { get; } public double InitialVolume { get; } public string OwnerId { get; }
        public float X { get; } public float Y { get; } public float Width { get; } public float Height { get; } public LiquidOverflow Overflow { get; } public string OverflowConnectionId { get; }
        public LiquidContainerDefinition(string id,double capacity,double initialVolume=0,string liquidId="water",float x=0,float y=0,float width=120,float height=180,string ownerId=null,LiquidOverflow overflow=LiquidOverflow.Stop,string overflowConnectionId=null)
        {Id=id;Capacity=capacity;InitialVolume=initialVolume;LiquidId=liquidId;X=x;Y=y;Width=width;Height=height;OwnerId=ownerId;Overflow=overflow;OverflowConnectionId=overflowConnectionId;}
    }
    public sealed class LiquidSourceDefinition
    {
        public string Id { get; } public string TargetId { get; } public string LiquidId { get; } public bool Enabled { get; } public double Rate { get; } public bool Infinite { get; } public double Supply { get; } public string OwnerId { get; }
        public LiquidSourceDefinition(string id,string targetId,double rate=1,double supply=10,bool infinite=false,bool enabled=true,string liquidId="water",string ownerId=null){Id=id;TargetId=targetId;Rate=rate;Supply=supply;Infinite=infinite;Enabled=enabled;LiquidId=liquidId;OwnerId=ownerId;}
    }
    public sealed class LiquidDrainDefinition
    {
        public string Id { get; } public string SourceId { get; } public string DestinationId { get; } public bool Enabled { get; } public double Rate { get; } public string OwnerId { get; }
        public LiquidDrainDefinition(string id,string sourceId,double rate=1,bool enabled=true,string destinationId=null,string ownerId=null){Id=id;SourceId=sourceId;Rate=rate;Enabled=enabled;DestinationId=destinationId;OwnerId=ownerId;}
    }
    public sealed class LiquidConnectionDefinition
    {
        public string Id { get; } public string SourceId { get; } public string DestinationId { get; } public string ValveId { get; } public bool Enabled { get; } public double Rate { get; } public LiquidFlowMode Mode { get; }
        public LiquidConnectionDefinition(string id,string sourceId,string destinationId,double rate=1,bool enabled=true,string valveId=null,LiquidFlowMode mode=LiquidFlowMode.Constant){Id=id;SourceId=sourceId;DestinationId=destinationId;Rate=rate;Enabled=enabled;ValveId=valveId;Mode=mode;}
    }
    public sealed class ValveDefinition
    {
        public string Id { get; } public double Opening { get; } public double MaximumRate { get; } public string OwnerId { get; }
        public ValveDefinition(string id,double opening=1,double maximumRate=100,string ownerId=null){Id=id;Opening=opening;MaximumRate=maximumRate;OwnerId=ownerId;}
    }
    public sealed class LiquidReceiverDefinition
    {
        public string Id { get; } public LiquidReceiverKind Kind { get; } public string TargetId { get; } public string EntityId { get; } public double Threshold { get; } public ComparisonOperator Comparison { get; } public double Tolerance { get; }
        public LiquidReceiverDefinition(string id,LiquidReceiverKind kind,string targetId,double threshold=0,ComparisonOperator comparison=ComparisonOperator.GreaterOrEqual,double tolerance=.000001,string entityId=null){Id=id;Kind=kind;TargetId=targetId;Threshold=threshold;Comparison=comparison;Tolerance=tolerance;EntityId=entityId;}
    }
    public sealed class LiquidResponseDefinition
    {
        public bool Enabled { get; } public double DisplacedVolume { get; } public float Width { get; } public float Height { get; } public double Multiplier { get; } public double Resistance { get; } public float MaximumForce { get; }
        public LiquidResponseDefinition(bool enabled=false,double displacedVolume=1,float width=40,float height=40,double multiplier=1,double resistance=1,float maximumForce=100){Enabled=enabled;DisplacedVolume=displacedVolume;Width=width;Height=height;Multiplier=multiplier;Resistance=resistance;MaximumForce=maximumForce;}
    }
    public sealed class LiquidSystemDefinition
    {
        public ReadOnlyCollection<LiquidDefinition> Liquids { get; } public ReadOnlyCollection<LiquidContainerDefinition> Containers { get; } public ReadOnlyCollection<LiquidSourceDefinition> Sources { get; } public ReadOnlyCollection<LiquidDrainDefinition> Drains { get; } public ReadOnlyCollection<LiquidConnectionDefinition> Connections { get; } public ReadOnlyCollection<ValveDefinition> Valves { get; } public ReadOnlyCollection<LiquidReceiverDefinition> Receivers { get; }
        public LiquidSystemDefinition(IEnumerable<LiquidDefinition> liquids=null,IEnumerable<LiquidContainerDefinition> containers=null,IEnumerable<LiquidSourceDefinition> sources=null,IEnumerable<LiquidDrainDefinition> drains=null,IEnumerable<LiquidConnectionDefinition> connections=null,IEnumerable<ValveDefinition> valves=null,IEnumerable<LiquidReceiverDefinition> receivers=null)
        {Liquids=Array.AsReadOnly((liquids??Array.Empty<LiquidDefinition>()).ToArray());Containers=Array.AsReadOnly((containers??Array.Empty<LiquidContainerDefinition>()).ToArray());Sources=Array.AsReadOnly((sources??Array.Empty<LiquidSourceDefinition>()).ToArray());Drains=Array.AsReadOnly((drains??Array.Empty<LiquidDrainDefinition>()).ToArray());Connections=Array.AsReadOnly((connections??Array.Empty<LiquidConnectionDefinition>()).ToArray());Valves=Array.AsReadOnly((valves??Array.Empty<ValveDefinition>()).ToArray());Receivers=Array.AsReadOnly((receivers??Array.Empty<LiquidReceiverDefinition>()).ToArray());}
    }
}
