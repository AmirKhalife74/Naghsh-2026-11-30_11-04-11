namespace Naghsh.Engine
{
    public static class PhysicsActionMap
    {
        public static bool TryGet(ActionKind action,out PhysicsCommandKind kind)
        {
            switch(action)
            {
                case ActionKind.ApplyForce:kind=PhysicsCommandKind.ApplyForce;return true;
                case ActionKind.ApplyImpulse:kind=PhysicsCommandKind.ApplyImpulse;return true;
                case ActionKind.ApplyTorque:kind=PhysicsCommandKind.ApplyTorque;return true;
                case ActionKind.SetLinearVelocity:kind=PhysicsCommandKind.SetLinearVelocity;return true;
                case ActionKind.SetAngularVelocity:kind=PhysicsCommandKind.SetAngularVelocity;return true;
                case ActionKind.EnableGravity:kind=PhysicsCommandKind.EnableGravity;return true;
                case ActionKind.DisableGravity:kind=PhysicsCommandKind.DisableGravity;return true;
                case ActionKind.SetGravityScale:kind=PhysicsCommandKind.SetGravityScale;return true;
                case ActionKind.FreezeBody:kind=PhysicsCommandKind.Freeze;return true;
                case ActionKind.UnfreezeBody:kind=PhysicsCommandKind.Unfreeze;return true;
                case ActionKind.WakeBody:kind=PhysicsCommandKind.Wake;return true;
                case ActionKind.SleepBody:kind=PhysicsCommandKind.Sleep;return true;
                case ActionKind.EnableCollider:kind=PhysicsCommandKind.EnableCollider;return true;
                case ActionKind.DisableCollider:kind=PhysicsCommandKind.DisableCollider;return true;
                default:kind=default;return false;
            }
        }
        public static bool IsContact(PuzzleEventKind kind)=>kind==PuzzleEventKind.CollisionStarted||kind==PuzzleEventKind.CollisionEnded||kind==PuzzleEventKind.TriggerEntered||kind==PuzzleEventKind.TriggerExited;
    }
}
