using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class PhysicsValidator
    {
        public static bool RotationSafe(PhysicsBodyDefinition d)=>d.Colliders.All(c=>c.IsTrigger)||(d.Colliders.Count==1&&d.Colliders[0].Kind==PhysicsColliderKind.Circle&&d.Colliders[0].OffsetX==0&&d.Colliders[0].OffsetY==0);
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors=new List<string>();var materials=new Dictionary<string,PhysicalMaterialDefinition>(StringComparer.Ordinal);
            foreach(var m in level.PhysicalMaterials)
            {
                if(m==null||string.IsNullOrWhiteSpace(m.Id)){errors.Add("Physics material identifier is missing.");continue;}
                if(materials.ContainsKey(m.Id))errors.Add($"Duplicate physics material '{m.Id}'.");else materials.Add(m.Id,m);
                if(!Unit(m.Friction)||!Unit(m.Restitution)||(m.DefaultMass.HasValue&&!Mass(m.DefaultMass.Value)))errors.Add($"Material '{m.Id}': friction/restitution must be in [0,1]; default mass in [0.0001,10000].");
            }
            var world=level.PhysicsWorld;
            if(!Finite(world.GravityX,world.GravityY,world.TimeStep)||Math.Abs(world.GravityX)>100000||Math.Abs(world.GravityY)>100000||world.TimeStep<1f/120f||world.TimeStep>1f/30f||world.MaximumSubsteps<1||world.MaximumSubsteps>8||world.MaximumContactPairs<1||world.MaximumContactPairs>4096)errors.Add("Physics world: invalid gravity, timestep [1/120,1/30], substeps [1,8], or contact limit [1,4096].");
            var physical=level.Entities.Where(e=>e?.Physics!=null).ToArray();var allShapes=new List<PhysicsColliderDefinition>();
            if(physical.Length>128)errors.Add("Physics supports at most 128 bodies per level.");
            foreach(var e in physical)
            {
                var d=e.Physics;var prefix=$"Physics entity '{e.Id}': ";
                if(!Enum.IsDefined(typeof(PhysicsBodyMode),d.Mode)||!Enum.IsDefined(typeof(PhysicsCollisionDetection),d.CollisionDetection))errors.Add(prefix+"unsupported body/collision-detection mode.");
                if(d.MaterialId==null||!materials.TryGetValue(d.MaterialId,out var material))errors.Add(prefix+$"missing physical material '{d.MaterialId}'.");
                else if(d.UseMaterialMass&&!material.DefaultMass.HasValue)errors.Add(prefix+"material has no default mass.");
                if(!Mass(d.Mass))errors.Add(prefix+"mass must be in [0.0001,10000].");
                if(!Finite(e.X,e.Y,d.GravityScale,d.LinearDamping,d.AngularDamping,d.VelocityX,d.VelocityY,d.AngularVelocity)||Math.Abs(e.X)>100000||Math.Abs(e.Y)>100000||Math.Abs(d.GravityScale)>100||d.LinearDamping<0||d.AngularDamping<0||d.LinearDamping>100||d.AngularDamping>100||Math.Abs(d.VelocityX)>100000||Math.Abs(d.VelocityY)>100000||Math.Abs(d.AngularVelocity)>100000)errors.Add(prefix+"invalid finite pose/velocity/gravity/damping parameter or supported range.");
                if(d.Mode!=PhysicsBodyMode.Dynamic&&(d.GravityEnabled||d.GravityScale!=0))errors.Add(prefix+"non-dynamic bodies must disable gravity and set gravity scale to zero.");
                if((d.Mode==PhysicsBodyMode.Static||d.InitiallyFrozen||e.InitiallyLocked||!string.IsNullOrEmpty(e.InitialSnapTargetId))&&(d.VelocityX!=0||d.VelocityY!=0||d.AngularVelocity!=0))errors.Add(prefix+"static/frozen/initially snapped or locked bodies require zero initial velocity.");
                if((d.FreezeX&&d.VelocityX!=0)||(d.FreezeY&&d.VelocityY!=0)||(d.FreezeRotation&&d.AngularVelocity!=0))errors.Add(prefix+"initial velocity conflicts with constraints.");
                if(d.Colliders.Count<1||d.Colliders.Count>8)errors.Add(prefix+"requires 1..8 colliders.");
                var ids=new HashSet<string>(StringComparer.Ordinal);var valid=true;
                foreach(var c in d.Colliders)
                {
                    if(c==null){errors.Add(prefix+"collider is missing.");valid=false;continue;}
                    allShapes.Add(c);
                    if(string.IsNullOrWhiteSpace(c.Id)||!ids.Add(c.Id))errors.Add(prefix+"missing or duplicate collider identifier.");
                    if(c.Layer<0||c.Layer>31)errors.Add(prefix+"collision layer must be in [0,31].");
                    if(!Enum.IsDefined(typeof(PhysicsColliderKind),c.Kind))errors.Add(prefix+"unsupported collider shape.");
                    if(!Finite(c.OffsetX,c.OffsetY,c.Width,c.Height,c.Radius)||Math.Abs(c.OffsetX)>100000||Math.Abs(c.OffsetY)>100000)errors.Add(prefix+"collider dimensions/offsets must be finite and bounded.");
                    if(c.Kind==PhysicsColliderKind.Box&&(c.Width<1||c.Height<1||c.Width>100000||c.Height>100000))errors.Add(prefix+"box dimensions must be in [1,100000] puzzle units.");
                    if(c.Kind==PhysicsColliderKind.Circle&&(c.Radius<.5f||c.Radius>50000))errors.Add(prefix+"circle radius must be in [0.5,50000].");
                    if(c.Kind==PhysicsColliderKind.Polygon&&!ValidPolygon(c.Points))errors.Add(prefix+"malformed polygon: use 3..16 finite distinct vertices, nonzero area, and no self-intersections/collinear edges.");
                    if(c.OverrideMaterial&&(!Unit(c.Friction)||!Unit(c.Restitution)))errors.Add(prefix+"collider friction/restitution must be in [0,1].");
                }
                if(!valid)continue;
                if(e.Interactions.Drag!=null&&(d.Mode==PhysicsBodyMode.Static||d.InitiallyFrozen||d.Colliders.Count!=1||d.Colliders[0].IsTrigger||!d.Colliders[0].Enabled))errors.Add(prefix+"physics dragging requires a non-static/non-frozen body with exactly one enabled solid collider.");
                if(e.Interactions.Drag!=null&&d.FreezeX&&d.FreezeY)errors.Add(prefix+"Draggable conflicts with both frozen position axes.");
                if(e.Interactions.Drag!=null&&((d.FreezeX&&e.Interactions.Drag.Axis!=MovementAxis.Vertical)||(d.FreezeY&&e.Interactions.Drag.Axis!=MovementAxis.Horizontal)))errors.Add(prefix+"align the drag axis with frozen body position constraints.");
                if(e.Interactions.Rotation!=null&&(!RotationSafe(d)||d.FreezeRotation))errors.Add(prefix+"manual rotation requires centered circle/trigger-only geometry and unfrozen rotation; solid box/polygon rotation is simulation-owned.");
                if(e.Interactions.Snap!=null)
                {
                    if(!RotationSafe(d)&&!d.FreezeRotation)errors.Add(prefix+"snappable non-circular bodies must freeze rotation.");
                    foreach(var target in level.SnapTargets)
                    {
                        if(target==null||!e.Interactions.Snap.TargetIds.Contains(target.Id))continue;
                        if(target.Rotation.HasValue&&(!RotationSafe(d)||d.FreezeRotation)&&Math.Abs(InteractionMath.DeltaAngle(target.Rotation.Value,e.Rotation))>.001f)errors.Add(prefix+"snap target rotation conflicts with constrained/non-circular ownership.");
                        if((d.FreezeX&&target.X!=e.X)||(d.FreezeY&&target.Y!=e.Y)||(d.Mode==PhysicsBodyMode.Static&&(target.X!=e.X||target.Y!=e.Y)))errors.Add(prefix+"snap target position conflicts with body constraints/static ownership.");
                    }
                }
            }
            if(allShapes.Count>256)errors.Add("Physics supports at most 256 colliders per level.");
            for(var i=0;i<allShapes.Count;i++)for(var j=i+1;j<allShapes.Count;j++)
            {
                var a=allShapes[i];var b=allShapes[j];if(a.Layer<0||a.Layer>31||b.Layer<0||b.Layer>31)continue;
                if(((a.CollisionMask&(1u<<b.Layer))!=0)!=((b.CollisionMask&(1u<<a.Layer))!=0))errors.Add("Physics collision filters must be symmetric for every authored collider pair.");
            }
            var entities=level.Entities.Where(e=>e!=null&&e.Id!=null).GroupBy(e=>e.Id).ToDictionary(g=>g.Key,g=>g.First());
            foreach(var rule in level.Rules.Where(r=>r!=null))
            {
                var prefix=$"Rule '{rule.Id}' physics: ";
                CheckTrigger(rule.Trigger,entities,errors,prefix);
                CheckCondition(rule.Condition,entities,materials,errors,prefix);
                foreach(var action in rule.Actions)
                {
                    if(action==null||!PhysicsActionMap.TryGet(action.Kind,out var kind))continue;
                    if(action.EntityId==null||!entities.TryGetValue(action.EntityId,out var e)||e.Physics==null){errors.Add(prefix+"unknown or non-physical entity '"+action.EntityId+"'.");continue;}
                    var d=e.Physics;
                    if(!PhysicsSystem.Compatible(d,kind))errors.Add(prefix+"unsupported command for body mode "+d.Mode+".");
                    if(!Finite(action.PhysicsValue,action.X,action.Y)||Math.Abs(action.PhysicsValue)>1000000||Math.Abs(action.X)>1000000||Math.Abs(action.Y)>1000000)errors.Add(prefix+"command parameters must be finite within +/-1000000.");
                    if((kind==PhysicsCommandKind.ApplyTorque||kind==PhysicsCommandKind.SetAngularVelocity)&&d.FreezeRotation)errors.Add(prefix+"angular command conflicts with frozen rotation.");
                    if((kind==PhysicsCommandKind.ApplyForce||kind==PhysicsCommandKind.ApplyImpulse||kind==PhysicsCommandKind.SetLinearVelocity)&&((d.FreezeX&&action.X!=0)||(d.FreezeY&&action.Y!=0)))errors.Add(prefix+"command conflicts with frozen position axis.");
                    if(kind==PhysicsCommandKind.SetGravityScale&&Math.Abs(action.PhysicsValue)>100)errors.Add(prefix+"gravity scale must be within +/-100.");
                    if((kind==PhysicsCommandKind.EnableCollider||kind==PhysicsCommandKind.DisableCollider)&&!d.Colliders.Any(c=>c!=null&&c.Id==action.ReferenceId))errors.Add(prefix+"unknown collider '"+action.ReferenceId+"'.");
                }
            }
            foreach(var sequence in level.Sequences)if(sequence!=null)foreach(var step in sequence.Steps)CheckTrigger(step,entities,errors,"Sequence '"+sequence.Id+"' physics: ");
            return errors;
        }
        private static void CheckTrigger(EventTriggerDefinition trigger,Dictionary<string,EntityDefinition> entities,List<string> errors,string prefix)
        {
            if(trigger==null||(!PhysicsActionMap.IsContact(trigger.Kind)&&trigger.Kind!=PuzzleEventKind.PhysicsBodyModeChanged))return;
            foreach(var id in new[]{trigger.EntityId,trigger.OtherEntityId})if(id!=null&&entities.TryGetValue(id,out var entity)&&entity.Physics==null)errors.Add(prefix+"event filter references a non-physical entity.");
        }
        private static void CheckCondition(ConditionDefinition c,Dictionary<string,EntityDefinition> entities,Dictionary<string,PhysicalMaterialDefinition> materials,List<string> errors,string prefix,int depth=0)
        {
            if(c==null||depth>16)return;
            if((int)c.Kind>=(int)ConditionKind.PhysicsTouching && c.Kind<=ConditionKind.PhysicsMaterial)
            {
                if(c.EntityId==null||!entities.TryGetValue(c.EntityId,out var e)||e.Physics==null)errors.Add(prefix+"condition requires a known physical entity.");
                if(c.Kind==ConditionKind.PhysicsTouching||c.Kind==ConditionKind.PhysicsInsideTrigger)
                {
                    if(c.OtherEntityId==null||!entities.TryGetValue(c.OtherEntityId,out var other)||other.Physics==null||c.EntityId==c.OtherEntityId)errors.Add(prefix+"contact condition requires a different physical entity.");
                    else if(c.Kind==ConditionKind.PhysicsInsideTrigger&&!other.Physics.Colliders.Any(s=>s!=null&&s.IsTrigger))errors.Add(prefix+"inside-trigger reference has no trigger collider.");
                }
                if(c.Kind==ConditionKind.PhysicsMode&&!Enum.IsDefined(typeof(PhysicsBodyMode),c.BodyMode))errors.Add(prefix+"invalid body-mode condition.");
                if(c.Kind==ConditionKind.PhysicsMaterial&&(c.ReferenceId==null||!materials.ContainsKey(c.ReferenceId)))errors.Add(prefix+"unknown physical material condition reference.");
                if((c.Kind==ConditionKind.PhysicsMass||c.Kind==ConditionKind.PhysicsSpeed)&&c.Number<0)errors.Add(prefix+"mass/speed threshold cannot be negative.");
            }
            foreach(var child in c.Children)CheckCondition(child,entities,materials,errors,prefix,depth+1);
        }
        private static bool Mass(float value)=>InteractionMath.Finite(value)&&value>=.0001f&&value<=10000;
        private static bool Unit(float value)=>InteractionMath.Finite(value)&&value>=0&&value<=1;
        private static bool Finite(params float[] values)=>values.All(InteractionMath.Finite);
        private static float Cross(PhysicsPoint a,PhysicsPoint b,PhysicsPoint c)=>(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
        private static bool ValidPolygon(IReadOnlyList<PhysicsPoint> points)
        {
            if(points.Count<3||points.Count>16)return false;double area=0;
            for(var i=0;i<points.Count;i++)
            {
                var a=points[i];var b=points[(i+1)%points.Count];
                if(!Finite(a.X,a.Y)||Math.Abs(a.X)>100000||Math.Abs(a.Y)>100000||InteractionMath.Distance(a.X,a.Y,b.X,b.Y)<.01f)return false;
                if(Math.Abs(Cross(a,b,points[(i+2)%points.Count]))<.0001f)return false;
                area+=(double)a.X*b.Y-(double)b.X*a.Y;
                for(var j=i+1;j<points.Count;j++)
                {
                    if(j==i+1||(i==0&&j==points.Count-1))continue;
                    var c=points[j];var d=points[(j+1)%points.Count];
                    if(Cross(a,b,c)*Cross(a,b,d)<=0&&Cross(c,d,a)*Cross(c,d,b)<=0)return false;
                }
            }
            return Math.Abs(area)>.01;
        }
    }
}
