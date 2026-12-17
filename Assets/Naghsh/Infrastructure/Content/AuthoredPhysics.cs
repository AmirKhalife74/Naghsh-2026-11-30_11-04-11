using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable] public sealed class AuthoredPhysicsBody
    {
        public bool overrideLiquidResponse;public AuthoredLiquidResponse liquidResponse=new AuthoredLiquidResponse();
        public float windResponse=1;public bool overrideMagnetism;public AuthoredMagnetism magnetism=new AuthoredMagnetism();
        public bool enabled;
        public PhysicsBodyMode mode=PhysicsBodyMode.Dynamic;
        public string materialId="stone";
        public float mass=1;public bool useMaterialMass;
        public bool gravityEnabled=true;public float gravityScale=1;
        public float linearDamping;public float angularDamping=.05f;
        public bool freezeX,freezeY,freezeRotation,initiallyFrozen;
        public Vector2 initialVelocity;public float initialAngularVelocity;
        public PhysicsCollisionDetection collisionDetection=PhysicsCollisionDetection.Continuous;
        public bool interpolate;
        public List<AuthoredPhysicsCollider> colliders=new List<AuthoredPhysicsCollider>{new AuthoredPhysicsCollider{ id="shape" }};
        public PhysicsBodyDefinition Snapshot()=>!enabled?null:new PhysicsBodyDefinition(mode,materialId,(colliders??new List<AuthoredPhysicsCollider>()).Select(c=>c?.Snapshot()),mass,useMaterialMass,gravityScale,gravityEnabled,
            linearDamping,angularDamping,freezeX,freezeY,freezeRotation,initialVelocity.x,initialVelocity.y,initialAngularVelocity,collisionDetection,interpolate,initiallyFrozen,windResponse,overrideMagnetism?magnetism?.Snapshot():null,overrideLiquidResponse?liquidResponse?.Snapshot():null);
    }
    [Serializable] public sealed class AuthoredPhysicsCollider
    {
        public string id;
        public PhysicsColliderKind kind;
        public Vector2 offset;public Vector2 size=new Vector2(100,100);public float radius=50;
        public List<Vector2> points=new List<Vector2>();
        public bool isTrigger;public bool enabled=true;
        [Range(0,31)]public int layer;
        public uint collisionMask=uint.MaxValue;
        public bool overrideMaterial;[Range(0,1)]public float friction=.5f;[Range(0,1)]public float restitution;
        public PhysicsColliderDefinition Snapshot()=>new PhysicsColliderDefinition(id,kind,size.x,size.y,radius,offset.x,offset.y,(points??new List<Vector2>()).Select(p=>new PhysicsPoint(p.x,p.y)),isTrigger,enabled,layer,collisionMask,overrideMaterial,friction,restitution);
    }
    [Serializable] public sealed class AuthoredPhysicsWorld
    {
        public Vector2 gravity=new Vector2(0,-981);
        public float timeStep=1f/60f;
        public int maximumSubsteps=4;
        public int maximumContactPairs=512;
        public PhysicsWorldDefinition Snapshot()=>new PhysicsWorldDefinition(gravity.x,gravity.y,timeStep,maximumSubsteps,maximumContactPairs);
    }
}
