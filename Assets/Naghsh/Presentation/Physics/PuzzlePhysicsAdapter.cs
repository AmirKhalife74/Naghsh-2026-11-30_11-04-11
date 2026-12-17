using System;
using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Naghsh.Presentation
{
    // A level-local native 2D scene. UI transforms never own rigidbody transforms.
    public sealed class PuzzlePhysicsAdapter : IPhysicsDriver
    {
        public const float UnitsPerMetre=100;
        private sealed class Body
        {public string Id;public PhysicsBodyDefinition Definition;public PhysicsBodyState State;public Rigidbody2D Native;public bool Held;public readonly List<Shape> Shapes=new List<Shape>();public PhysicsSnapshot Pending;}
        private sealed class Shape
        {public int Token;public string EntityId;public PhysicsColliderDefinition Definition;public Collider2D Native;public Body Body;}
        private readonly PhysicsSystem physics;
        private readonly List<Body> bodies=new List<Body>();
        private readonly Dictionary<string,Body> byId=new Dictionary<string,Body>(StringComparer.Ordinal);
        private readonly List<Shape> shapes=new List<Shape>();
        private readonly Dictionary<Collider2D,Shape> byCollider=new Dictionary<Collider2D,Shape>();
        private readonly List<PhysicsMaterial2D> materials=new List<PhysicsMaterial2D>();
        private readonly Dictionary<string,PhysicsMaterial2D> byMaterial=new Dictionary<string,PhysicsMaterial2D>(StringComparer.Ordinal);
        private readonly ContactPoint2D[] contacts;
        private readonly Collider2D[] overlaps=new Collider2D[257];
        private readonly RaycastHit2D[] casts=new RaycastHit2D[257];
        private readonly Scene scene;
        private readonly PhysicsScene2D world;
        private readonly GameObject root;
        private double accumulator;
        private bool disposed;
        public double DroppedSeconds {get;private set;}
        public long StepCount {get;private set;}
        public double LastEnvironmentMilliseconds {get;private set;}
        public int BodyCount=>bodies.Count;
        public float Alpha=>(float)Math.Max(0,Math.Min(1,accumulator/physics.Definition.PhysicsWorld.TimeStep));
        public PuzzlePhysicsAdapter(PhysicsSystem physics)
        {
            this.physics=physics;
            scene=SceneManager.CreateScene("Naghsh Physics "+physics.Generation+" "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            world=scene.GetPhysicsScene2D();root=new GameObject("Physics World");SceneManager.MoveGameObjectToScene(root,scene);
            contacts=new ContactPoint2D[physics.Definition.PhysicsWorld.MaximumContactPairs*4+1];
            foreach(var m in physics.Definition.PhysicalMaterials)
            {var material=new PhysicsMaterial2D("Naghsh "+m.Id){friction=m.Friction,bounciness=m.Restitution};materials.Add(material);byMaterial.Add(m.Id,material);}
            foreach(var entity in physics.Definition.Entities)
            {
                if(entity.Physics==null)continue;
                var d=entity.Physics;var state=physics.State.PhysicsBodies[entity.Id];var pose=physics.State.Entities[entity.Id];
                var go=new GameObject(entity.Id);go.transform.SetParent(root.transform,false);
                var rb=go.AddComponent<Rigidbody2D>();rb.bodyType=Type(state.Mode);rb.position=new Vector2(pose.X,pose.Y)/UnitsPerMetre;rb.rotation=pose.Rotation;
                rb.gravityScale=0;rb.useAutoMass=false;rb.mass=state.Mass;rb.linearDamping=d.LinearDamping;rb.angularDamping=d.AngularDamping;
                rb.collisionDetectionMode=d.CollisionDetection==PhysicsCollisionDetection.Continuous?CollisionDetectionMode2D.Continuous:CollisionDetectionMode2D.Discrete;
                rb.interpolation=d.Interpolate?RigidbodyInterpolation2D.Interpolate:RigidbodyInterpolation2D.None;rb.useFullKinematicContacts=true;
                rb.constraints=Constraints(d,false);
                var body=new Body{Id=entity.Id,Definition=d,State=state,Native=rb};bodies.Add(body);byId.Add(entity.Id,body);
                foreach(var c in d.Colliders)
                {
                    var child=new GameObject(c.Id);child.transform.SetParent(go.transform,false);child.layer=c.Layer;
                    Collider2D collider;
                    if(c.Kind==PhysicsColliderKind.Circle){var circle=child.AddComponent<CircleCollider2D>();circle.radius=c.Radius/UnitsPerMetre;collider=circle;}
                    else if(c.Kind==PhysicsColliderKind.Polygon)
                    {var polygon=child.AddComponent<PolygonCollider2D>();var points=new Vector2[c.Points.Count];for(var i=0;i<points.Length;i++)points[i]=new Vector2(c.Points[i].X,c.Points[i].Y)/UnitsPerMetre;polygon.SetPath(0,points);collider=polygon;}
                    else{var box=child.AddComponent<BoxCollider2D>();box.size=new Vector2(c.Width,c.Height)/UnitsPerMetre;collider=box;}
                    collider.offset=new Vector2(c.OffsetX,c.OffsetY)/UnitsPerMetre;collider.isTrigger=c.IsTrigger;collider.enabled=c.Enabled;
                    collider.includeLayers=(int)c.CollisionMask;collider.excludeLayers=~(int)c.CollisionMask;collider.layerOverridePriority=100;
                    var material=byMaterial[d.MaterialId];
                    if(c.OverrideMaterial){material=new PhysicsMaterial2D("Naghsh "+entity.Id+" "+c.Id){friction=c.Friction,bounciness=c.Restitution};materials.Add(material);}
                    collider.sharedMaterial=material;
                    var shape=new Shape{Token=shapes.Count+1,EntityId=entity.Id,Definition=c,Native=collider,Body=body};shapes.Add(shape);body.Shapes.Add(shape);byCollider.Add(collider,shape);
                }
                if(state.Mode!=PhysicsBodyMode.Static){rb.linearVelocity=new Vector2(d.VelocityX,d.VelocityY)/UnitsPerMetre;rb.angularVelocity=d.AngularVelocity;rb.WakeUp();}
            }
            Physics2D.SyncTransforms();physics.Attach(this);
        }
        private static RigidbodyType2D Type(PhysicsBodyMode mode)=>mode==PhysicsBodyMode.Dynamic?RigidbodyType2D.Dynamic:mode==PhysicsBodyMode.Kinematic?RigidbodyType2D.Kinematic:RigidbodyType2D.Static;
        private static RigidbodyConstraints2D Constraints(PhysicsBodyDefinition d,bool held)
        {var flags=RigidbodyConstraints2D.None;if(d.FreezeX)flags|=RigidbodyConstraints2D.FreezePositionX;if(d.FreezeY)flags|=RigidbodyConstraints2D.FreezePositionY;if(d.FreezeRotation||held)flags|=RigidbodyConstraints2D.FreezeRotation;return flags;}
        public Rigidbody2D GetBody(string id)=>byId.TryGetValue(id,out var body)?body.Native:null;
        public Collider2D GetCollider(string entity,string collider)
        {if(byId.TryGetValue(entity,out var body))foreach(var shape in body.Shapes)if(shape.Definition.Id==collider)return shape.Native;return null;}
        public bool SetMode(string id,PhysicsBodyMode mode,bool held)
        {
            if(disposed||!byId.TryGetValue(id,out var b))return false;
            var changed=b.Native.bodyType!=Type(mode)||b.Held!=held;
            b.Held=held;
            if(changed){if(b.Native.bodyType!=RigidbodyType2D.Static){b.Native.linearVelocity=Vector2.zero;b.Native.angularVelocity=0;}b.Native.bodyType=Type(mode);b.Native.WakeUp();}
            var constraints=Constraints(b.Definition,held);if(b.Native.constraints!=constraints)b.Native.constraints=constraints;return true;
        }
        private static PhysicsSnapshot Snapshot(Body b)
        {var p=b.Native.position*UnitsPerMetre;var v=b.Native.linearVelocity*UnitsPerMetre;return new PhysicsSnapshot(p.x,p.y,b.Native.rotation,v.x,v.y,b.Native.angularVelocity,b.Native.IsSleeping());}
        private static bool Filters(Shape a,Shape b)=>((a.Definition.CollisionMask&(1u<<b.Definition.Layer))!=0)&&((b.Definition.CollisionMask&(1u<<a.Definition.Layer))!=0);
        public bool TryPose(string id,float x,float y,float angle,bool exact,out PhysicsSnapshot result)
        {
            result=default;if(disposed||!byId.TryGetValue(id,out var b))return false;
            var origin=b.Native.position;var target=new Vector2(x,y)/UnitsPerMetre;var delta=target-origin;var distance=delta.magnitude;
            if(distance>0.000001f)
            {
                uint mask=0;foreach(var shape in b.Shapes)if(shape.Native.enabled&&!shape.Native.isTrigger)mask|=shape.Definition.CollisionMask;
                var filter=new ContactFilter2D{useTriggers=false,useLayerMask=true,layerMask=(int)mask};
                var count=b.Native.Cast(delta/distance,filter,casts,distance+.002f);
                if(count>=casts.Length){physics.Fail("Physics sweep buffer exceeded; reset the level.");return false;}
                var allowed=distance;
                for(var i=0;i<count;i++)
                {
                    var hit=casts[i];if(hit.rigidbody==b.Native||!byCollider.TryGetValue(hit.collider,out var other))continue;
                    var compatible=false;foreach(var own in b.Shapes)if(!own.Native.isTrigger&&own.Native.enabled&&Filters(own,other)){compatible=true;break;}
                    if(!compatible||Vector2.Dot(hit.normal,delta/distance)>=-.0001f)continue;
                    allowed=Mathf.Min(allowed,Mathf.Max(0,hit.distance-.002f));
                }
                if(exact&&allowed<distance-.00001f)return false;
                target=origin+(delta/distance)*allowed;
            }
            b.Native.position=target;b.Native.rotation=angle;if(b.Native.bodyType!=RigidbodyType2D.Static){b.Native.linearVelocity=Vector2.zero;b.Native.angularVelocity=0;}b.Native.WakeUp();result=Snapshot(b);return true;
        }
        public bool QueryShapes(string first,string second,bool trigger)
        {
            if(disposed||!byId.TryGetValue(first,out var firstBody)||!byId.TryGetValue(second,out var secondBody))return false;
            foreach(var a in firstBody.Shapes)
            {
                if(!a.Native.enabled)continue;
                foreach(var b in secondBody.Shapes)
                {
                    if(!b.Native.enabled||!Filters(a,b))continue;
                    if(trigger?!b.Native.isTrigger:(a.Native.isTrigger||b.Native.isTrigger))continue;
                    var distance=a.Native.Distance(b.Native);
                    if(distance.isValid&&(trigger?distance.isOverlapped:distance.distance<=Mathf.Max(.005f,Physics2D.defaultContactOffset)))return true;
                }
            }
            return false;
        }
        public bool Execute(PhysicsCommand command,out PhysicsSnapshot result)
        {
            result=default;if(disposed||!byId.TryGetValue(command.EntityId,out var b))return false;
            switch(command.Kind)
            {
                case PhysicsCommandKind.ApplyForce:b.Native.AddForce(new Vector2(command.X,command.Y),ForceMode2D.Force);break;
                case PhysicsCommandKind.ApplyImpulse:b.Native.AddForce(new Vector2(command.X,command.Y),ForceMode2D.Impulse);break;
                case PhysicsCommandKind.ApplyTorque:b.Native.AddTorque(command.Value,ForceMode2D.Force);break;
                case PhysicsCommandKind.SetLinearVelocity:b.Native.linearVelocity=new Vector2(command.X,command.Y)/UnitsPerMetre;break;
                case PhysicsCommandKind.SetAngularVelocity:b.Native.angularVelocity=command.Value;break;
                case PhysicsCommandKind.EnableGravity:case PhysicsCommandKind.DisableGravity:case PhysicsCommandKind.SetGravityScale:b.Native.WakeUp();break;
                case PhysicsCommandKind.Wake:b.Native.WakeUp();break;
                case PhysicsCommandKind.Sleep:b.Native.Sleep();break;
                case PhysicsCommandKind.EnableCollider:case PhysicsCommandKind.DisableCollider:
                    var collider=GetCollider(command.EntityId,command.ColliderId);if(collider==null)return false;collider.enabled=command.Kind==PhysicsCommandKind.EnableCollider;break;
                default:return false;
            }
            result=Snapshot(b);return true;
        }
        public int Advance(double seconds,Action<float> committed)
        {
            if(disposed||physics.Disposed)return 0;
            if(physics.State.Status!=LevelStatus.Started||physics.IsPaused||physics.Faulted){accumulator=0;return 0;}
            var settings=physics.Definition.PhysicsWorld;
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)throw new ArgumentOutOfRangeException(nameof(seconds));
            var accepted=Math.Min(seconds,.1);DroppedSeconds+=seconds-accepted;accumulator+=accepted;var steps=0;
            while(!disposed&&!physics.Disposed&&!physics.Faulted&&accumulator+1e-9>=settings.TimeStep&&steps<settings.MaximumSubsteps)
            {
                accumulator-=settings.TimeStep;Step(settings.TimeStep);if(physics.Faulted)break;StepCount++;steps++;committed?.Invoke(settings.TimeStep);
            }
            if(accumulator>=settings.TimeStep){var discard=Math.Floor(accumulator/settings.TimeStep)*settings.TimeStep;DroppedSeconds+=discard;accumulator-=discard;}
            return steps;
        }
        public void ClearBacklog()=>accumulator=0;
        public void Step(float seconds)
        {
            if(disposed||physics.Disposed||physics.Faulted||physics.IsPaused||physics.State.Status!=LevelStatus.Started)return;
            if(Math.Abs(seconds-physics.Definition.PhysicsWorld.TimeStep)>.000001f)throw new ArgumentOutOfRangeException(nameof(seconds),"Use the authored fixed timestep.");
            physics.Liquids?.Step(seconds);if(physics.Faulted)return;
            foreach(var b in bodies)
            {
                physics.SynchronizeOwnership(b.Id);
                if(b.Native.bodyType==RigidbodyType2D.Dynamic&&!b.Native.IsSleeping()&&b.State.GravityEnabled)
                    b.Native.AddForce(new Vector2(physics.Definition.PhysicsWorld.GravityX,physics.Definition.PhysicsWorld.GravityY)*(b.State.GravityScale*b.State.Mass/UnitsPerMetre));
            }
            physics.Liquids?.ApplyBuoyancy();
            var environmentStart=System.Diagnostics.Stopwatch.GetTimestamp();
            physics.Environment?.AccumulateAndApply();
            var environmentTicks=System.Diagnostics.Stopwatch.GetTimestamp()-environmentStart;
            world.Simulate(seconds);
            physics.Contacts.BeginStep();
            if(!CollectContacts())return;
            foreach(var b in bodies)
            {
                b.Pending=Snapshot(b);var s=b.Pending;
                if(!InteractionMath.Finite(s.X)||!InteractionMath.Finite(s.Y)||!InteractionMath.Finite(s.Angle)||!InteractionMath.Finite(s.VelocityX)||!InteractionMath.Finite(s.VelocityY)||!InteractionMath.Finite(s.AngularVelocity))
                {physics.Fail("Nonfinite native physics snapshot; last committed state retained until reset.");return;}
            }
            foreach(var b in bodies)physics.CommitBody(b.Id,b.Pending,true);
            environmentStart=System.Diagnostics.Stopwatch.GetTimestamp();
            physics.Environment?.CommitMembership(seconds);
            environmentTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-environmentStart;
            physics.FinishStep(physics.Generation);
            environmentStart=System.Diagnostics.Stopwatch.GetTimestamp();
            physics.Environment?.PublishMembership();
            environmentTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-environmentStart;
            LastEnvironmentMilliseconds=1000.0*environmentTicks/System.Diagnostics.Stopwatch.Frequency;
        }
        private bool CollectContacts()
        {
            var solid=new ContactFilter2D{useTriggers=false};
            foreach(var body in bodies)
            {
                if(body.Native.bodyType==RigidbodyType2D.Static)continue;
                var count=body.Native.GetContacts(solid,contacts);
                if(count>=contacts.Length){physics.Fail("Native contact buffer exceeded; reset the level.");return false;}
                for(var i=0;i<count;i++)
                {
                    var c=contacts[i];if(c.collider==null||c.otherCollider==null||!byCollider.TryGetValue(c.collider,out var a)||!byCollider.TryGetValue(c.otherCollider,out var b)||!Filters(a,b))continue;
                    var relative=c.relativeVelocity*UnitsPerMetre;
                    if(!Observe(a,b,c.point*UnitsPerMetre,c.normal,relative))return false;
                }
            }
            foreach(var trigger in shapes)
            {
                if(!trigger.Native.enabled||!trigger.Native.isTrigger)continue;
                var filter=new ContactFilter2D{useTriggers=true,useLayerMask=true,layerMask=(int)trigger.Definition.CollisionMask};
                var count=trigger.Native.Overlap(filter,overlaps);
                if(count>=overlaps.Length){physics.Fail("Trigger overlap buffer exceeded; reset the level.");return false;}
                for(var i=0;i<count;i++)
                {
                    if(!byCollider.TryGetValue(overlaps[i],out var other)||!Filters(trigger,other))continue;
                    var point=trigger.Native.ClosestPoint(other.Body.Native.position)*UnitsPerMetre;
                    var relative=(trigger.Body.Native.linearVelocity-other.Body.Native.linearVelocity)*UnitsPerMetre;
                    if(!Observe(trigger,other,point,Vector2.zero,relative))return false;
                }
            }
            return true;
        }
        private bool Observe(Shape a,Shape b,Vector2 point,Vector2 normal,Vector2 relative)
        {
            if(physics.Contacts.Observe(new PhysicsContactObservation(a.Token,b.Token,a.EntityId,b.EntityId,a.Native.isTrigger,b.Native.isTrigger,point.x,point.y,normal.x,normal.y,relative.x,relative.y)))return true;
            physics.Fail("Maximum active collider pairs exceeded; physics stopped until reset.");return false;
        }
        public PhysicsSnapshot? RenderPose(string id)
        {
            if(disposed||!byId.TryGetValue(id,out var b)||!b.Definition.Interpolate||b.State.Held||b.State.Mode!=PhysicsBodyMode.Dynamic)return null;
            var e=physics.State.Entities[id];var old=b.State.PreviousPose;var alpha=Alpha;
            return new PhysicsSnapshot(Mathf.Lerp(old.X,e.X,alpha),Mathf.Lerp(old.Y,e.Y,alpha),Mathf.LerpAngle(old.Angle,e.Rotation,alpha));
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;accumulator=0;
            foreach(var b in bodies)if(b.Native!=null)b.Native.simulated=false;
            foreach(var m in materials)UnityEngine.Object.Destroy(m);
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            bodies.Clear();byId.Clear();shapes.Clear();byCollider.Clear();materials.Clear();byMaterial.Clear();
        }
    }
}
