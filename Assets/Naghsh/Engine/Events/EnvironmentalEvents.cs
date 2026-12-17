namespace Naghsh.Engine
{
    public sealed class ForceFieldEvent : EntityInteractionEvent
    {
        public string FieldId { get; }
        public ForceFieldEvent(PuzzleEventKind kind,string level,string field,string entity=null):base(kind,level,entity){FieldId=field;}
    }
    public sealed class MagneticPolarityChangedEvent : EntityInteractionEvent
    {
        public MagneticPolarity Previous { get; } public MagneticPolarity Polarity { get; }
        public MagneticPolarityChangedEvent(string level,string entity,MagneticPolarity previous,MagneticPolarity polarity):base(PuzzleEventKind.MagneticPolarityChanged,level,entity){Previous=previous;Polarity=polarity;}
    }
    public sealed class MagneticRangeEvent : EntityInteractionEvent
    {
        public string OtherEntityId { get; }
        public MagneticRangeEvent(PuzzleEventKind kind,string level,string entity,string other):base(kind,level,entity){OtherEntityId=other;}
    }
}
