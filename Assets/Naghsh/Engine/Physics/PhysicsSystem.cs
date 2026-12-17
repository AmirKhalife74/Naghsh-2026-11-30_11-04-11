using System;
using System.Collections.Generic;
namespace Naghsh.Engine
{
    public sealed class PhysicsSystem : IDisposable
    {
        public LevelDefinition Definition { get; } public LevelState State { get; } public long Generation { get; }
        public PhysicsContacts Contacts { get; } public bool Faulted { get; private set; } public bool IsPaused { get; private set; } public bool Disposed { get; private set; }
        private readonly Action<PuzzleEvent> publish;
        private readonly Dictionary<string,EntityDefinition> entities=new Dictionary<string,EntityDefinition>(StringComparer.Ordinal);
        private IPhysicsDriver driver;
        public LiquidSimulation Liquids { get; internal set; }
        public ForceFieldSystem Environment { get; internal set; }
        public Action<string> CancelInteraction { private get; set; }
        public bool HasBodies=>State.PhysicsBodies.Count>0;
        public PhysicsSystem(LevelDefinition definition,LevelState state,long generation,Action<PuzzleEvent> publish)
        {Definition=definition;State=state;Generation=generation;this.publish=publish;Contacts=new PhysicsContacts(definition.PhysicsWorld.MaximumContactPairs);foreach(var e in definition.Entities)entities.Add(e.Id,e);}
        public bool Touching(string first,string second)=>!Disposed&&first!=second&&IsPhysical(first)&&IsPhysical(second)&&(driver!=null&&!Faulted?driver.QueryShapes(first,second,false):Contacts.Touching(first,second));
        public bool InsideTrigger(string entity,string trigger)=>!Disposed&&entity!=trigger&&IsPhysical(entity)&&IsPhysical(trigger)&&(driver!=null&&!Faulted?driver.QueryShapes(entity,trigger,true):Contacts.Inside(entity,trigger));
        public bool IsPhysical(string id)=>id!=null&&State.PhysicsBodies.ContainsKey(id);
        public void Attach(IPhysicsDriver value)
        {if(Disposed||driver!=null||value==null)throw new InvalidOperationException("Physics driver must attach once to a live level generation.");driver=value;}
        private bool Alive=>!Disposed&&!Faulted&&!IsPaused&&State.Status==LevelStatus.Started;
        public PhysicsBodyMode DesiredMode(string id)
        {var body=State.PhysicsBodies[id];var entity=State.Entities[id];return body.Frozen||entity.Locked||!string.IsNullOrEmpty(entity.SnapTargetId)?PhysicsBodyMode.Static:body.Held?PhysicsBodyMode.Kinematic:entities[id].Physics.Mode;}
        public bool SynchronizeOwnership(string id)
        {
            if(Disposed||!IsPhysical(id))return false;
            var body=State.PhysicsBodies[id];var mode=DesiredMode(id);
            if(driver!=null&&!driver.SetMode(id,mode,body.Held))return false;
            if(body.Mode!=mode){var previous=body.Mode;body.Mode=mode;body.VelocityX=body.VelocityY=body.AngularVelocity=0;publish(new PhysicsBodyModeChangedEvent(Definition.Id,id,previous,mode));}
            return true;
        }
        public bool BeginHold(string id)
        {
            if(!Alive||driver==null||!IsPhysical(id)||State.PhysicsBodies[id].Frozen)return false;
            var solid=false;foreach(var c in entities[id].Physics.Colliders)if(!c.IsTrigger&&State.PhysicsBodies[id].CollidersEnabled[c.Id])solid=true;
            if(!solid)return false;
            var body=State.PhysicsBodies[id];body.Held=true;
            if(SynchronizeOwnership(id)){body.VelocityX=body.VelocityY=body.AngularVelocity=0;return true;}
            body.Held=false;return false;
        }
        public void EndHold(string id)
        {if(Disposed||!IsPhysical(id))return;State.PhysicsBodies[id].Held=false;SynchronizeOwnership(id);}
        public bool TryPose(string id,float x,float y,float angle,bool exact=false)
        {
            if(!Alive||driver==null||!IsPhysical(id)||State.Entities[id].Locked||State.PhysicsBodies[id].Frozen||!InteractionMath.Finite(x)||!InteractionMath.Finite(y)||!InteractionMath.Finite(angle))return false;
            var d=entities[id].Physics;var e=State.Entities[id];
            if((d.FreezeX&&x!=e.X)||(d.FreezeY&&y!=e.Y))return false;
            if(d.Mode==PhysicsBodyMode.Static&&(x!=e.X||y!=e.Y))return false;
            if(Math.Abs(InteractionMath.DeltaAngle(angle,e.Rotation))>.0001f&&(d.FreezeRotation||!PhysicsValidator.RotationSafe(d)))return false;
            if(!driver.TryPose(id,x,y,angle,exact,out var result))return false;
            CommitBody(id,result,false);if(Faulted)return false;PublishPose(id);return true;
        }
        public static bool Compatible(PhysicsBodyDefinition d,PhysicsCommandKind kind)
        {
            switch(kind)
            {
                case PhysicsCommandKind.ApplyForce:case PhysicsCommandKind.ApplyImpulse:case PhysicsCommandKind.ApplyTorque:case PhysicsCommandKind.EnableGravity:case PhysicsCommandKind.DisableGravity:case PhysicsCommandKind.SetGravityScale:case PhysicsCommandKind.Wake:case PhysicsCommandKind.Sleep:return d.Mode==PhysicsBodyMode.Dynamic;
                case PhysicsCommandKind.SetLinearVelocity:case PhysicsCommandKind.SetAngularVelocity:case PhysicsCommandKind.Freeze:case PhysicsCommandKind.Unfreeze:return d.Mode!=PhysicsBodyMode.Static;
                case PhysicsCommandKind.EnableCollider:case PhysicsCommandKind.DisableCollider:return true;
                default:return false;
            }
        }
        public bool Execute(PhysicsCommand command)
        {
            if(!Alive||driver==null||!IsPhysical(command.EntityId)||!InteractionMath.Finite(command.X)||!InteractionMath.Finite(command.Y)||!InteractionMath.Finite(command.Value))return false;
            var id=command.EntityId;var d=entities[id].Physics;var body=State.PhysicsBodies[id];var e=State.Entities[id];
            if(!Compatible(d,command.Kind)||Math.Abs(command.X)>1000000||Math.Abs(command.Y)>1000000||Math.Abs(command.Value)>1000000)return false;
            if(command.Kind==PhysicsCommandKind.SetGravityScale&&Math.Abs(command.Value)>100)return false;
            var colliderControl=command.Kind==PhysicsCommandKind.EnableCollider||command.Kind==PhysicsCommandKind.DisableCollider;
            if(colliderControl&&(command.ColliderId==null||!body.CollidersEnabled.ContainsKey(command.ColliderId)))return false;
            var gravity=command.Kind==PhysicsCommandKind.EnableGravity||command.Kind==PhysicsCommandKind.DisableGravity||command.Kind==PhysicsCommandKind.SetGravityScale;
            var freeze=command.Kind==PhysicsCommandKind.Freeze||command.Kind==PhysicsCommandKind.Unfreeze;
            if(!gravity&&!freeze&&!colliderControl&&(body.Held||body.Frozen||e.Locked||!string.IsNullOrEmpty(e.SnapTargetId)))return false;
            if((command.Kind==PhysicsCommandKind.ApplyTorque||command.Kind==PhysicsCommandKind.SetAngularVelocity)&&d.FreezeRotation)return false;
            if((command.Kind==PhysicsCommandKind.SetLinearVelocity||command.Kind==PhysicsCommandKind.ApplyForce||command.Kind==PhysicsCommandKind.ApplyImpulse)&&((d.FreezeX&&command.X!=0)||(d.FreezeY&&command.Y!=0)))return false;
            if(freeze){if(body.Held){CancelInteraction?.Invoke(id);EndHold(id);}body.Frozen=command.Kind==PhysicsCommandKind.Freeze;return SynchronizeOwnership(id);}
            if(colliderControl&&body.Held){CancelInteraction?.Invoke(id);EndHold(id);}
            if(!driver.Execute(command,out var snapshot))return false;
            if(command.Kind==PhysicsCommandKind.EnableGravity)body.GravityEnabled=true;
            if(command.Kind==PhysicsCommandKind.DisableGravity)body.GravityEnabled=false;
            if(command.Kind==PhysicsCommandKind.SetGravityScale)body.GravityScale=command.Value;
            if(colliderControl)body.SetCollider(command.ColliderId,command.Kind==PhysicsCommandKind.EnableCollider);
            CommitBody(id,snapshot,false);if(Faulted)return false;PublishPose(id);return true;
        }
        public void CommitBody(string id,PhysicsSnapshot snapshot,bool simulationStep)
        {
            if(Disposed||Faulted||!IsPhysical(id))return;
            var e=State.Entities[id];var b=State.PhysicsBodies[id];
            if(!InteractionMath.Finite(snapshot.X)||!InteractionMath.Finite(snapshot.Y)||!InteractionMath.Finite(snapshot.Angle)||!InteractionMath.Finite(snapshot.VelocityX)||!InteractionMath.Finite(snapshot.VelocityY)||!InteractionMath.Finite(snapshot.AngularVelocity)){Fail("Nonfinite native physics state; reset the level.");return;}
            if(!b.RotationChanged)b.RotationBefore=e.Rotation;
            b.PreviousPose=simulationStep?new PhysicsSnapshot(e.X,e.Y,e.Rotation,b.VelocityX,b.VelocityY,b.AngularVelocity):snapshot;
            b.PositionChanged|=e.X!=snapshot.X||e.Y!=snapshot.Y;b.RotationChanged|=e.Rotation!=InteractionMath.NormalizeAngle(snapshot.Angle);
            e.X=snapshot.X;e.Y=snapshot.Y;e.Rotation=InteractionMath.NormalizeAngle(snapshot.Angle);
            b.VelocityX=snapshot.VelocityX;b.VelocityY=snapshot.VelocityY;b.AngularVelocity=snapshot.AngularVelocity;b.Sleeping=snapshot.Sleeping;
        }
        private void PublishPose(string id)
        {var e=State.Entities[id];var b=State.PhysicsBodies[id];if(b.PositionChanged)publish(new EntityMovedEvent(Definition.Id,id,e.X,e.Y));if(b.RotationChanged)publish(new EntityRotatedEvent(Definition.Id,id,b.RotationBefore,e.Rotation));b.PositionChanged=b.RotationChanged=false;}
        public void FinishStep(long generation)
        {
            if(Disposed||Faulted||generation!=Generation)return;
            Contacts.PrepareCommit();
            foreach(var e in Definition.Entities){if(Disposed)return;if(e.Physics!=null)PublishPose(e.Id);}
            if(!Disposed)Contacts.PublishChanges(Definition.Id,publish);
        }
        public void SetPaused(bool value)=>IsPaused=value;
        public void Fail(string message){if(Disposed||Faulted)return;Faulted=true;publish(new PhysicsDiagnosticEvent(Definition.Id,message));}
        public void Dispose(){if(Disposed)return;Disposed=true;Contacts.Clear();driver?.Dispose();driver=null;}
    }
}
