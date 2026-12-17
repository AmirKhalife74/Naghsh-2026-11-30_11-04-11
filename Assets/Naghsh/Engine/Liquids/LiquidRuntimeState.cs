namespace Naghsh.Engine
{
    public sealed class LiquidContainerState
    {
        public double Volume { get; internal set; } public double Capacity { get; } public double RemainingCapacity=>Capacity-Volume;public double FillRatio=>Volume/Capacity;public bool Empty=>Volume<=LiquidMath.Epsilon;public bool Full=>Capacity-Volume<=LiquidMath.Epsilon;
        internal LiquidContainerState(LiquidContainerDefinition d){Volume=d.InitialVolume;Capacity=d.Capacity;}
    }
    public sealed class LiquidSourceState
    {public bool Enabled { get; internal set; } public double Rate { get; internal set; } public double Remaining { get; internal set; } public bool Infinite { get; } internal LiquidSourceState(LiquidSourceDefinition d){Enabled=d.Enabled;Rate=d.Rate;Remaining=d.Supply;Infinite=d.Infinite;}}
    public sealed class LiquidDrainState
    {public bool Enabled { get; internal set; } public double Rate { get; internal set; } internal LiquidDrainState(LiquidDrainDefinition d){Enabled=d.Enabled;Rate=d.Rate;}}
    public sealed class LiquidConnectionState
    {public bool Enabled { get; internal set; } public double Rate { get; internal set; } public double LastTransferred { get; internal set; } public bool Active=>LastTransferred>LiquidMath.Epsilon;internal LiquidConnectionState(LiquidConnectionDefinition d){Enabled=d.Enabled;Rate=d.Rate;}}
    public sealed class ValveState
    {public double Opening { get; internal set; } public bool Open=>Opening>0;internal ValveState(ValveDefinition d){Opening=d.Opening;}}
    public sealed class LiquidEvent:EntityInteractionEvent
    {
        public string ReferenceId { get; } public double Previous { get; } public double Value { get; }
        public LiquidEvent(PuzzleEventKind kind,string level,string reference,double value=0,double previous=0,string entity=null):base(kind,level,entity){ReferenceId=reference;Value=value;Previous=previous;}
    }
    public static class LiquidMath
    {
        public const double Epsilon=1e-8;
        public static double Submerged(double bodyX,double bodyY,double bodyWidth,double bodyHeight,double left,double bottom,double width,double waterHeight)
        {var x=System.Math.Max(0,System.Math.Min(bodyX+bodyWidth/2,left+width)-System.Math.Max(bodyX-bodyWidth/2,left));var y=System.Math.Max(0,System.Math.Min(bodyY+bodyHeight/2,bottom+waterHeight)-System.Math.Max(bodyY-bodyHeight/2,bottom));return x*y/(bodyWidth*bodyHeight);}
        public static EnvironmentalForce Buoyancy(LiquidResponseDefinition d,double fraction,double density,double gravityX,double gravityY,double velocityX,double velocityY)
        {var mass=density*d.DisplacedVolume*fraction*d.Multiplier;return ForceMath.Clamp(-gravityX*mass/100-velocityX*d.Resistance*fraction/100,-gravityY*mass/100-velocityY*d.Resistance*fraction/100,d.MaximumForce);}
    }
}
