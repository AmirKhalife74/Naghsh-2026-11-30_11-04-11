namespace Naghsh.Engine
{
    public sealed class PhysicsBodyModeChangedEvent : EntityInteractionEvent
    {
        public PhysicsBodyMode PreviousMode { get; } public PhysicsBodyMode Mode { get; }
        public PhysicsBodyModeChangedEvent(string level,string id,PhysicsBodyMode before,PhysicsBodyMode mode):base(PuzzleEventKind.PhysicsBodyModeChanged,level,id){PreviousMode=before;Mode=mode;}
    }
    public sealed class PhysicsContactEvent : EntityInteractionEvent
    {
        public string OtherEntityId { get; } public bool FirstIsTrigger { get; } public bool SecondIsTrigger { get; }
        public float PointX { get; } public float PointY { get; } public float NormalX { get; } public float NormalY { get; }
        public float RelativeVelocityX { get; } public float RelativeVelocityY { get; }
        public float RelativeSpeed => (float)System.Math.Sqrt(RelativeVelocityX*RelativeVelocityX+RelativeVelocityY*RelativeVelocityY);
        public PhysicsContactEvent(PuzzleEventKind kind,string level,string first,string second,bool firstTrigger,bool secondTrigger,
            float pointX,float pointY,float normalX,float normalY,float relativeX,float relativeY):base(kind,level,first)
        {OtherEntityId=second;FirstIsTrigger=firstTrigger;SecondIsTrigger=secondTrigger;PointX=pointX;PointY=pointY;NormalX=normalX;NormalY=normalY;RelativeVelocityX=relativeX;RelativeVelocityY=relativeY;}
    }
    public sealed class PhysicsDiagnosticEvent : PuzzleEvent
    {
        public string Message { get; }
        public PhysicsDiagnosticEvent(string level,string message):base(PuzzleEventKind.PhysicsDiagnostic,level){Message=message;}
    }
}
