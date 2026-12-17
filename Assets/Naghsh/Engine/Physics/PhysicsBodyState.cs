using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
namespace Naghsh.Engine
{
    public sealed class PhysicsBodyState
    {
        public PhysicsBodyMode Mode { get; internal set; }
        public string MaterialId { get; }
        public float Mass { get; }
        public bool Held { get; internal set; } public bool Frozen { get; internal set; } public bool Sleeping { get; internal set; }
        public bool GravityEnabled { get; internal set; } public float GravityScale { get; internal set; }
        public float VelocityX { get; internal set; } public float VelocityY { get; internal set; } public float AngularVelocity { get; internal set; }
        public float Speed => (float)Math.Sqrt(VelocityX*VelocityX+VelocityY*VelocityY);
        public PhysicsSnapshot PreviousPose { get; internal set; }
        public ReadOnlyDictionary<string,bool> CollidersEnabled { get; }
        private readonly Dictionary<string,bool> colliders=new Dictionary<string,bool>(StringComparer.Ordinal);
        internal bool PositionChanged, RotationChanged;
        internal float RotationBefore;
        internal void SetCollider(string id,bool enabled) => colliders[id]=enabled;
        internal PhysicsBodyState(EntityDefinition entity,PhysicalMaterialDefinition material)
        {
            var d=entity.Physics; Mass=d.UseMaterialMass?material.DefaultMass.Value:d.Mass; MaterialId=d.MaterialId;
            Frozen=d.InitiallyFrozen; Mode=Frozen||entity.InitiallyLocked||!string.IsNullOrEmpty(entity.InitialSnapTargetId)?PhysicsBodyMode.Static:d.Mode;
            GravityEnabled=d.GravityEnabled; GravityScale=d.GravityScale;
            VelocityX=d.VelocityX; VelocityY=d.VelocityY; AngularVelocity=d.AngularVelocity;
            foreach(var collider in d.Colliders)colliders.Add(collider.Id,collider.Enabled);
            CollidersEnabled=new ReadOnlyDictionary<string,bool>(colliders);
        }
    }
}
