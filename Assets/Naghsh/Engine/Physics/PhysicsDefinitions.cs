using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public enum PhysicsBodyMode { Static, Kinematic, Dynamic }
    public enum PhysicsColliderKind { Box, Circle, Polygon }
    public enum PhysicsCollisionDetection { Discrete, Continuous }
    public readonly struct PhysicsPoint
    {
        public float X { get; } public float Y { get; }
        public PhysicsPoint(float x,float y) { X=x; Y=y; }
    }
    public sealed class PhysicalMaterialDefinition
    {
        public MagneticResponseDefinition Magnetism { get; } public LiquidResponseDefinition LiquidResponse { get; }
        public string Id { get; } public float Friction { get; } public float Restitution { get; } public float? DefaultMass { get; }
        public PhysicalMaterialDefinition(string id,float friction,float restitution,float? defaultMass=null, MagneticResponseDefinition magnetism=null, LiquidResponseDefinition liquidResponse=null)
        { LiquidResponse=liquidResponse??new LiquidResponseDefinition();Magnetism=magnetism??new MagneticResponseDefinition(); Id=id; Friction=friction; Restitution=restitution; DefaultMass=defaultMass; }
    }
    public sealed class PhysicsColliderDefinition
    {
        public string Id { get; } public PhysicsColliderKind Kind { get; }
        public float OffsetX { get; } public float OffsetY { get; } public float Width { get; } public float Height { get; } public float Radius { get; }
        public ReadOnlyCollection<PhysicsPoint> Points { get; }
        public bool IsTrigger { get; } public bool Enabled { get; }
        public int Layer { get; } public uint CollisionMask { get; }
        public bool OverrideMaterial { get; } public float Friction { get; } public float Restitution { get; }
        public PhysicsColliderDefinition(string id,PhysicsColliderKind kind=PhysicsColliderKind.Box,float width=100,float height=100,float radius=50,
            float offsetX=0,float offsetY=0,IEnumerable<PhysicsPoint> points=null,bool isTrigger=false,bool enabled=true,int layer=0,uint collisionMask=uint.MaxValue,
            bool overrideMaterial=false,float friction=.5f,float restitution=0)
        { Id=id; Kind=kind; Width=width; Height=height; Radius=radius; OffsetX=offsetX; OffsetY=offsetY;
          Points=Array.AsReadOnly((points??Array.Empty<PhysicsPoint>()).ToArray()); IsTrigger=isTrigger; Enabled=enabled;
          Layer=layer; CollisionMask=collisionMask; OverrideMaterial=overrideMaterial; Friction=friction; Restitution=restitution; }
    }
    public sealed class PhysicsBodyDefinition
    {
        public float WindResponse { get; } public MagneticResponseDefinition Magnetism { get; } public LiquidResponseDefinition LiquidResponse { get; }
        public PhysicsBodyMode Mode { get; } public string MaterialId { get; } public float Mass { get; } public bool UseMaterialMass { get; }
        public float GravityScale { get; } public bool GravityEnabled { get; } public float LinearDamping { get; } public float AngularDamping { get; }
        public bool FreezeX { get; } public bool FreezeY { get; } public bool FreezeRotation { get; } public bool InitiallyFrozen { get; }
        public float VelocityX { get; } public float VelocityY { get; } public float AngularVelocity { get; }
        public PhysicsCollisionDetection CollisionDetection { get; } public bool Interpolate { get; }
        public ReadOnlyCollection<PhysicsColliderDefinition> Colliders { get; }
        public PhysicsBodyDefinition(PhysicsBodyMode mode,string materialId,IEnumerable<PhysicsColliderDefinition> colliders,float mass=1,bool useMaterialMass=false,
            float gravityScale=1,bool gravityEnabled=true,float linearDamping=0,float angularDamping=.05f,bool freezeX=false,bool freezeY=false,bool freezeRotation=false,
            float velocityX=0,float velocityY=0,float angularVelocity=0,PhysicsCollisionDetection collisionDetection=PhysicsCollisionDetection.Continuous,bool interpolate=false,bool initiallyFrozen=false, float windResponse=1, MagneticResponseDefinition magnetism=null, LiquidResponseDefinition liquidResponse=null)
        { LiquidResponse=liquidResponse;WindResponse=windResponse; Magnetism=magnetism; Mode=mode; MaterialId=materialId; Mass=mass; UseMaterialMass=useMaterialMass; GravityScale=gravityScale; GravityEnabled=gravityEnabled;
          LinearDamping=linearDamping; AngularDamping=angularDamping; FreezeX=freezeX; FreezeY=freezeY; FreezeRotation=freezeRotation;
          VelocityX=velocityX; VelocityY=velocityY; AngularVelocity=angularVelocity; CollisionDetection=collisionDetection; Interpolate=interpolate;
          InitiallyFrozen=initiallyFrozen; Colliders=Array.AsReadOnly((colliders??Array.Empty<PhysicsColliderDefinition>()).ToArray()); }
    }
    public sealed class PhysicsWorldDefinition
    {
        public float GravityX { get; } public float GravityY { get; } public float TimeStep { get; } public int MaximumSubsteps { get; }
        public int MaximumContactPairs { get; }
        public PhysicsWorldDefinition(float gravityX=0,float gravityY=-981,float timeStep=1f/60f,int maximumSubsteps=4,int maximumContactPairs=512)
        { GravityX=gravityX; GravityY=gravityY; TimeStep=timeStep; MaximumSubsteps=maximumSubsteps; MaximumContactPairs=maximumContactPairs; }
    }
    public enum PhysicsCommandKind { ApplyForce, ApplyImpulse, ApplyTorque, SetLinearVelocity, SetAngularVelocity,
        EnableGravity, DisableGravity, SetGravityScale, Freeze, Unfreeze, Wake, Sleep, EnableCollider, DisableCollider }
    public readonly struct PhysicsCommand
    {
        public PhysicsCommandKind Kind { get; } public string EntityId { get; } public float X { get; } public float Y { get; } public float Value { get; } public string ColliderId { get; }
        public PhysicsCommand(PhysicsCommandKind kind,string entityId,float x=0,float y=0,float value=0,string colliderId=null)
        { Kind=kind; EntityId=entityId; X=x; Y=y; Value=value; ColliderId=colliderId; }
    }
    public readonly struct PhysicsSnapshot
    {
        public float X { get; } public float Y { get; } public float Angle { get; } public float VelocityX { get; } public float VelocityY { get; }
        public float AngularVelocity { get; } public bool Sleeping { get; }
        public PhysicsSnapshot(float x,float y,float angle,float velocityX=0,float velocityY=0,float angularVelocity=0,bool sleeping=false)
        { X=x; Y=y; Angle=angle; VelocityX=velocityX; VelocityY=velocityY; AngularVelocity=angularVelocity; Sleeping=sleeping; }
    }
    // Pure dependency port. A Unity adapter implements native queries/commands; domain has no Unity references.
    public interface IPhysicsDriver : IDisposable
    {
        bool SetMode(string id,PhysicsBodyMode mode,bool held);
        bool QueryShapes(string first,string second,bool trigger);
        bool TryPose(string id,float x,float y,float angle,bool exact,out PhysicsSnapshot result);
        bool Execute(PhysicsCommand command,out PhysicsSnapshot result);
    }
}
