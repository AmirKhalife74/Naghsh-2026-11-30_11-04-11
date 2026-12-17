using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
namespace Naghsh.Engine
{
    // One level-local solver. Geometry evaluation is atomic; events publish only after all results commit.
    public sealed class OpticalSolver:IDisposable
    {
        private readonly Func<bool> canEvaluate;
        private readonly LevelDefinition level;private readonly LevelState state;private readonly IGameplayClock clock;private readonly Action<PuzzleEvent> publish;private readonly OpticalDefinition definition;
        private readonly Dictionary<string,OpticalSourceState> sources=new Dictionary<string,OpticalSourceState>();private readonly Dictionary<string,OpticalMaterialState> materials=new Dictionary<string,OpticalMaterialState>();
        private readonly Dictionary<string,LightReceiverState> receivers=new Dictionary<string,LightReceiverState>();private readonly Dictionary<string,ShadowReceiverState> shadows=new Dictionary<string,ShadowReceiverState>();
        private readonly Dictionary<string,bool> enabled=new Dictionary<string,bool>();private readonly List<OpticalWorldSurface> surfaces=new List<OpticalWorldSurface>();
        private readonly List<OpticalBoundary> boundaries=new List<OpticalBoundary>();
        public IReadOnlyList<OpticalBoundary> Boundaries { get; }
        private readonly List<OpticalPathSegment> paths=new List<OpticalPathSegment>(128);private readonly List<PuzzleEvent> events=new List<PuzzleEvent>();
        private readonly bool[] transmitted;private readonly OpticalColor[,] contribution;private readonly OpticalColor[,] shadowEnergy,shadowOpen;
        private readonly OpticalColor[] beamEnergy;private readonly EntityDefinition[] entities;private readonly double[] previousPose;
        private readonly HashSet<string> ownerIds=new HashSet<string>();
        public bool UsesEntity(string id)=>ownerIds.Contains(id);
        private bool dirty=true,disposed,evaluating,publishing,paused;private double previousClock;private double delta;private int shadowSampleCount;
        public ReadOnlyDictionary<string,OpticalSourceState> Sources { get; } public ReadOnlyDictionary<string,OpticalMaterialState> Materials { get; }
        public ReadOnlyDictionary<string,LightReceiverState> Receivers { get; } public ReadOnlyDictionary<string,ShadowReceiverState> Shadows { get; } public IReadOnlyList<OpticalPathSegment> Paths { get; }
        public bool Faulted { get; private set; } public string Diagnostic { get; private set; } public long Revision { get; private set; } public long EvaluationCount { get; private set; }
        public int RayCount { get; private set; } public int SegmentCount { get; private set; } public int SampleCount { get; private set; }
        public bool Active=>!disposed&&!Faulted&&!paused&&state.Status==LevelStatus.Started;
        public OpticalSolver(LevelDefinition level,LevelState state,IGameplayClock clock,Action<PuzzleEvent> publish,Func<bool> canEvaluate=null)
        {
            this.canEvaluate=canEvaluate??(()=>true);this.level=level;this.state=state;this.clock=clock;this.publish=publish;definition=level.Optics;previousClock=clock.Now;
            foreach(var s in definition.Sources)sources.Add(s.Id,new OpticalSourceState(s));foreach(var m in definition.Materials)materials.Add(m.Id,new OpticalMaterialState(m));
            foreach(var r in definition.Receivers)receivers.Add(r.Id,new LightReceiverState(definition.Sources.Count));
            foreach(var s in definition.Shadows){shadows.Add(s.Id,new ShadowReceiverState(s.Samples.Count,definition.Sources.Count));shadowSampleCount+=s.Samples.Count;}
            foreach(var d in definition.Surfaces)
            {
                enabled.Add(d.Id,d.Enabled);var shape=d.Shape;var width=d.Width;var height=d.Height;var radius=d.Radius;var offset=default(OpticalVector);var points=d.Points;
                if(d.ReuseColliderId!=null)foreach(var e in level.Entities)if(e.Id==d.OwnerId)foreach(var c in e.Physics.Colliders)if(c.Id==d.ReuseColliderId)
                {shape=c.Kind==PhysicsColliderKind.Circle?OpticalShape.Circle:c.Kind==PhysicsColliderKind.Box?OpticalShape.Box:OpticalShape.Polygon;width=c.Width;height=c.Height;radius=c.Radius;offset=new OpticalVector(c.OffsetX,c.OffsetY);
                 if(shape==OpticalShape.Polygon){var list=new OpticalVector[c.Points.Count];for(var i=0;i<list.Length;i++)list[i]=new OpticalVector(c.Points[i].X,c.Points[i].Y);points=Array.AsReadOnly(list);}}
                OpticalVector[] local;
                if(shape==OpticalShape.Segment)local=new[]{new OpticalVector(-width/2,0),new OpticalVector(width/2,0)};
                else if(shape==OpticalShape.Box)local=new[]{new OpticalVector(-width/2,-height/2),new OpticalVector(width/2,-height/2),new OpticalVector(width/2,height/2),new OpticalVector(-width/2,height/2)};
                else{local=new OpticalVector[points.Count];for(var i=0;i<local.Length;i++)local[i]=points[i];}
                for(var i=0;i<local.Length;i++)local[i]=local[i]+offset;
                surfaces.Add(new OpticalWorldSurface{Definition=d,Shape=shape,Radius=radius,Local=local,World=new OpticalVector[local.Length],Material=materials[d.MaterialId]});
            }
            surfaces.Sort((a,b)=>string.CompareOrdinal(a.Definition.Id,b.Definition.Id));
            transmitted=new bool[surfaces.Count];contribution=new OpticalColor[definition.Receivers.Count,definition.Sources.Count];beamEnergy=new OpticalColor[definition.Receivers.Count];shadowEnergy=new OpticalColor[shadowSampleCount,definition.Sources.Count];shadowOpen=new OpticalColor[shadowSampleCount,definition.Sources.Count];
            foreach(var d in definition.Sources)if(d.OwnerId!=null)ownerIds.Add(d.OwnerId);foreach(var d in definition.Surfaces)if(d.OwnerId!=null)ownerIds.Add(d.OwnerId);foreach(var d in definition.Receivers)if(d.OwnerId!=null)ownerIds.Add(d.OwnerId);foreach(var d in definition.Shadows)if(d.OwnerId!=null)ownerIds.Add(d.OwnerId);
            var owners=new List<EntityDefinition>();foreach(var e in level.Entities)if(ownerIds.Contains(e.Id))owners.Add(e);entities=owners.ToArray();previousPose=new double[entities.Length*5];
            Sources=new ReadOnlyDictionary<string,OpticalSourceState>(sources);Materials=new ReadOnlyDictionary<string,OpticalMaterialState>(materials);Receivers=new ReadOnlyDictionary<string,LightReceiverState>(receivers);Shadows=new ReadOnlyDictionary<string,ShadowReceiverState>(shadows);Paths=paths.AsReadOnly();Boundaries=boundaries.AsReadOnly();
        }
        public OpticalVector WorldPosition(OpticalVector local,string owner)
        {if(owner==null)return local;var e=state.Entities[owner];return new OpticalVector(e.X,e.Y)+local.Rotated(e.Rotation);}
        private bool Visible(string owner)=>owner==null||state.Entities[owner].Visible;
        public bool SourcePose(string id,out OpticalVector position,out OpticalVector direction)
        {
            position=direction=default;for(var i=0;i<definition.Sources.Count;i++){var d=definition.Sources[i];if(d.Id!=id)continue;var s=sources[id];position=WorldPosition(d.Position,d.OwnerId);direction=OpticalVector.Direction(s.Angle+(d.OwnerId==null?0:state.Entities[d.OwnerId].Rotation));return s.Enabled&&Visible(d.OwnerId)&&s.Intensity>0;}return false;
        }
        public bool IlluminatedBy(string receiver,string source)
        {for(var i=0;i<definition.Sources.Count;i++)if(definition.Sources[i].Id==source)return receivers[receiver].Contributions[i]>definition.MinimumIntensity;return false;}
        public bool SurfaceEnabled(string id)=>enabled.TryGetValue(id,out var value)&&value;
        public void MarkDirty()=>dirty=true;
        public void SetPaused(bool value){paused=value;previousClock=clock.Now;}
        private void DetectTransforms()
        {
            for(var i=0;i<entities.Length;i++){var e=state.Entities[entities[i].Id];var at=i*5;var collider=0.0;if(entities[i].Physics!=null)foreach(var c in entities[i].Physics.Colliders)collider=collider*2+(state.PhysicsBodies[e.Id].CollidersEnabled[c.Id]?1:0);
                if(previousPose[at]!=e.X||previousPose[at+1]!=e.Y||previousPose[at+2]!=e.Rotation||previousPose[at+3]!=(e.Visible?1:0)||previousPose[at+4]!=collider)dirty=true;
                previousPose[at]=e.X;previousPose[at+1]=e.Y;previousPose[at+2]=e.Rotation;previousPose[at+3]=e.Visible?1:0;previousPose[at+4]=collider;}
        }
        private void UpdateSurfaces()
        {
            boundaries.Clear();
            foreach(var s in surfaces){var d=s.Definition;s.Active=enabled[d.Id]&&Visible(d.OwnerId);if(d.ReuseColliderId!=null)s.Active&=state.PhysicsBodies[d.OwnerId].CollidersEnabled[d.ReuseColliderId];
                s.Centre=WorldPosition(d.Position,d.OwnerId);var angle=d.Angle+(d.OwnerId==null?0:state.Entities[d.OwnerId].Rotation);
                if(d.ReuseColliderId!=null&&s.Shape==OpticalShape.Circle){foreach(var e in level.Entities)if(e.Id==d.OwnerId)foreach(var c in e.Physics.Colliders)if(c.Id==d.ReuseColliderId)s.Centre=WorldPosition(new OpticalVector(c.OffsetX,c.OffsetY),d.OwnerId);}
                for(var i=0;i<s.World.Length;i++)s.World[i]=s.Centre+s.Local[i].Rotated(angle);
                s.Winding=0;for(var i=0;i<s.World.Length;i++)s.Winding+=OpticalVector.Cross(s.World[i],s.World[(i+1)%s.World.Length]);
                if(s.Active){if(s.Shape==OpticalShape.Circle){for(var i=0;i<24;i++)boundaries.Add(new OpticalBoundary(d.MaterialId,s.Centre+OpticalVector.Direction(i*15)*s.Radius,s.Centre+OpticalVector.Direction((i+1)*15)*s.Radius));}
                    else for(var i=0;i<(s.Shape==OpticalShape.Segment?1:s.World.Length);i++)boundaries.Add(new OpticalBoundary(d.MaterialId,s.World[i],s.World[(i+1)%s.World.Length]));}}
        }
        private sealed class BudgetExceeded:Exception { }
        private void CountSegment(){if(++SegmentCount>definition.MaximumSegments)throw new BudgetExceeded();}
        private static OpticalColor Maximum(OpticalColor a,OpticalColor b)=>new OpticalColor(Math.Max(a.R,b.R),Math.Max(a.G,b.G),Math.Max(a.B,b.B));
        private OpticalColor Trace(int source,OpticalVector origin,OpticalVector direction,double distance,OpticalColor energy,bool reflection,bool draw,bool capture,bool shadow=false)
        {
            if(++RayCount>definition.MaximumRays)throw new BudgetExceeded();Array.Clear(transmitted,0,transmitted.Length);direction=direction.Normalized;distance=Math.Min(distance,definition.MaximumDistance);var bounces=0;
            for(var i=0;i<surfaces.Count;i++){var s=surfaces[i];if(!s.Active||(definition.Sources[source].VisibilityMask&(1u<<s.Definition.Layer))==0||(shadow&&!s.Definition.CastsShadow))continue;
                if(s.Contains(origin+direction*(OpticalGeometry.Epsilon*2))){if(s.Material.Kind!=OpticalMaterialKind.Transmissive)return default;energy=energy*s.Material.Transmission*s.Material.Attenuation;transmitted[i]=true;}}
            if(distance<=OpticalGeometry.Epsilon)return energy.Intensity>=definition.MinimumIntensity?energy:default;
            var iterations=0;
            while(distance>OpticalGeometry.Epsilon&&energy.Intensity>=definition.MinimumIntensity)
            {
                if(++iterations>(surfaces.Count*2+1)*(definition.MaximumReflections+1)+1)throw new BudgetExceeded();var nearest=distance;var hit=-1;var normal=default(OpticalVector);
                for(var i=0;i<surfaces.Count;i++){var s=surfaces[i];if(!s.Active||(definition.Sources[source].VisibilityMask&(1u<<s.Definition.Layer))==0||(shadow&&!s.Definition.CastsShadow))continue;
                    if(s.Hit(origin,direction,out var t,out var n)&&t<=nearest+1e-8&&(hit<0||t<nearest-1e-8)){nearest=t;normal=n;hit=i;}}
                var end=origin+direction*nearest;CountSegment();if(draw)paths.Add(new OpticalPathSegment(definition.Sources[source].Id,origin,end,energy,bounces));
                if(capture)for(var r=0;r<definition.Receivers.Count;r++){var d=definition.Receivers[r];if(Visible(d.OwnerId)&&Accept(d.SourceIds,definition.Sources[source].Id)&&OpticalGeometry.DistanceToSegment(WorldPosition(d.Position,d.OwnerId),origin,end)<=d.Radius)beamEnergy[r]=Maximum(beamEnergy[r],energy);}
                if(hit<0||nearest>=distance-OpticalGeometry.Epsilon)return energy;
                var surface=surfaces[hit];var material=surface.Material;distance-=nearest;
                if(material.Kind==OpticalMaterialKind.Opaque)return default;
                if(material.Kind==OpticalMaterialKind.Mirror)
                {if(!reflection||bounces>=definition.MaximumReflections||(!material.TwoSided&&OpticalVector.Dot(direction,normal)>=-1e-10))return default;direction=OpticalGeometry.Reflect(direction,normal);energy=energy*material.Reflectivity;bounces++;}
                else {if(surface.Shape==OpticalShape.Segment||!transmitted[hit])energy=energy*material.Transmission*material.Attenuation;if(surface.Shape!=OpticalShape.Segment)transmitted[hit]=!transmitted[hit];}
                origin=end+direction*(OpticalGeometry.Epsilon*2);distance-=OpticalGeometry.Epsilon*2;
            }
            return default;
        }
        private static bool Accept(ReadOnlyCollection<string> ids,string source)=>ids.Count==0||ids.Contains(source);
        private bool Direct(int source,OpticalVector target,out OpticalVector origin,out OpticalVector direction,out double distance,out OpticalColor energy)
        {
            var d=definition.Sources[source];var s=sources[d.Id];energy=s.Color*s.Intensity;origin=direction=default;distance=0;
            if(!SourcePose(d.Id,out var position,out var forward)||d.Kind==OpticalSourceKind.Beam)return false;
            if(d.Kind==OpticalSourceKind.Directional){var forwardDistance=OpticalVector.Dot(target-position,forward);if(forwardDistance<0||forwardDistance>s.Range)return false;direction=forward;distance=forwardDistance;origin=target-forward*distance;}
            else{origin=position;var offset=target-position;distance=offset.Length;if(distance>s.Range)return false;direction=distance<1e-12?forward:offset.Normalized;
                if(d.Kind==OpticalSourceKind.Cone&&OpticalVector.Dot(direction,forward)<Math.Cos(d.ConeAngle*Math.PI/360)-1e-10)return false;}
            return distance<=definition.MaximumDistance;
        }
        public void Evaluate()
        {
            if(evaluating||publishing||!Active||!canEvaluate())return;var now=clock.Now;delta=Math.Max(0,now-previousClock);previousClock=now;DetectTransforms();evaluating=true;
            try
            {
                if(dirty)
                {
                    RayCount=SegmentCount=SampleCount=0;paths.Clear();Array.Clear(contribution,0,contribution.Length);Array.Clear(shadowEnergy,0,shadowEnergy.Length);Array.Clear(shadowOpen,0,shadowOpen.Length);UpdateSurfaces();
                    for(var source=0;source<definition.Sources.Count;source++)
                    {
                        var d=definition.Sources[source];var s=sources[d.Id];if(!SourcePose(d.Id,out var origin,out var forward))continue;
                        if(d.Kind==OpticalSourceKind.Beam){Array.Clear(beamEnergy,0,beamEnergy.Length);Trace(source,origin,forward,s.Range,s.Color*s.Intensity,true,true,true);for(var i=0;i<beamEnergy.Length;i++)contribution[i,source]=beamEnergy[i];}
                        else
                        {
                            for(var i=0;i<definition.Receivers.Count;i++){var receiver=definition.Receivers[i];if(!Visible(receiver.OwnerId)||!Accept(receiver.SourceIds,d.Id))continue;SampleCount++;
                                if(Direct(source,WorldPosition(receiver.Position,receiver.OwnerId),out var start,out var direction,out var length,out var energy))contribution[i,source]=Trace(source,start,direction,length,energy,false,true,false);}
                            var sample=0;foreach(var receiver in definition.Shadows)foreach(var point in receiver.Samples)
                            {if(Visible(receiver.OwnerId)&&Accept(receiver.SourceIds,d.Id)){SampleCount++;if(Direct(source,WorldPosition(receiver.Position+point.Position,receiver.OwnerId),out var start,out var direction,out var length,out var energy)){shadowOpen[sample,source]=energy;shadowEnergy[sample,source]=Trace(source,start,direction,length,energy,false,false,false,true);}}sample++;}
                            // Bounded presentation rays use the same tracer. They cannot illuminate receivers.
                            for(var ray=0;ray<12;ray++){var angle=d.Kind==OpticalSourceKind.Point?ray*30:d.Kind==OpticalSourceKind.Cone?-d.ConeAngle/2+d.ConeAngle*ray/11:0;
                                var start=d.Kind==OpticalSourceKind.Directional?origin+new OpticalVector(-forward.Y,forward.X)*((ray-5.5)*30):origin;
                                Trace(source,start,forward.Rotated(angle),s.Range,s.Color*s.Intensity,false,true,false);}
                        }
                    }
                    dirty=false;EvaluationCount++;Revision++;
                }
                CommitReceivers();CommitShadows();
            }
            catch(BudgetExceeded){Revision++;Faulted=true;Diagnostic="Optical ray/segment/iteration budget exceeded; reset the level.";paths.Clear();foreach(var r in receivers.Values){r.Energy=default;r.Activated=r.Illuminated=r.ColorMatched=false;r.Duration=0;Array.Clear(r.Contributions,0,r.Contributions.Length);}foreach(var s in shadows.Values){s.PatternMatched=s.ThresholdReached=false;s.Coverage=0;Array.Clear(s.ShadowedValues,0,s.ShadowedValues.Length);Array.Clear(s.SampleIntensities,0,s.SampleIntensities.Length);Array.Clear(s.BySource,0,s.BySource.Length);}events.Clear();publish(new PuzzleEvent(PuzzleEventKind.OpticalDiagnostic,level.Id));}
            finally{evaluating=false;}
            publishing=true;try{for(var i=0;i<events.Count&&Active;i++)publish(events[i]);}finally{publishing=false;events.Clear();}
        }
        private void CommitReceivers()
        {
            for(var i=0;i<definition.Receivers.Count;i++)
            {
                var d=definition.Receivers[i];var r=receivers[d.Id];var total=default(OpticalColor);for(var s=0;s<definition.Sources.Count;s++){total+=contribution[i,s];r.Contributions[s]=contribution[i,s].Intensity;}
                var illuminated=Visible(d.OwnerId)&&total.Intensity>=Math.Max(definition.MinimumIntensity,d.MinimumIntensity-(r.Illuminated?d.Hysteresis:0));var matched=illuminated&&(!d.ExpectedColor.HasValue||total.Matches(d.ExpectedColor.Value,d.ColorTolerance));
                // A newly qualifying solution starts at zero; only uninterrupted committed gameplay time accrues.
                r.Duration=illuminated&&matched?(r.Illuminated&&r.ColorMatched?r.Duration+delta:0):0;var active=illuminated&&matched&&r.Duration+1e-9>=d.Duration;
                if(active!=r.Activated||matched!=r.ColorMatched)Revision++;
                if(active!=r.Activated)events.Add(new OpticalEvent(active?PuzzleEventKind.LightReceiverActivated:PuzzleEventKind.LightReceiverDeactivated,level.Id,receiverId:d.Id));
                if(matched!=r.ColorMatched)events.Add(new OpticalEvent(matched?PuzzleEventKind.LightColorMatched:PuzzleEventKind.LightColorUnmatched,level.Id,receiverId:d.Id));
                r.Energy=total;r.Illuminated=illuminated;r.ColorMatched=matched;r.Activated=active;
            }
        }
        private void CommitShadows()
        {
            var sample=0;foreach(var d in definition.Shadows)
            {
                var r=shadows[d.Id];var required=0;var covered=0;var negativePass=true;var eligible=Visible(d.OwnerId);
                for(var i=0;i<d.Samples.Count;i++,sample++)
                {var total=default(OpticalColor);var open=default(OpticalColor);for(var s=0;s<definition.Sources.Count;s++){total+=shadowEnergy[sample,s];open+=shadowOpen[sample,s];r.BySource[i,s]=shadowEnergy[sample,s].Intensity;}
                 var shadowed=open.Intensity>=d.MinimumLight&&total.Intensity<d.MinimumLight;r.ShadowedValues[i]=shadowed;r.SampleIntensities[i]=total.Intensity;eligible&=open.Intensity>=d.MinimumLight;
                 if(d.Samples[i].MustBeShadowed){required++;if(shadowed)covered++;}else negativePass&=total.Intensity>=d.MinimumLight;}
                r.Coverage=required==0?0:(double)covered/required;var threshold=eligible&&r.Coverage>=Math.Max(0,d.CoverageThreshold-(r.ThresholdReached?d.Hysteresis:0));var match=threshold&&negativePass;
                if(match!=r.PatternMatched)Revision++;
                if(match!=r.PatternMatched)events.Add(new OpticalEvent(match?PuzzleEventKind.ShadowThresholdEntered:PuzzleEventKind.ShadowThresholdExited,level.Id,receiverId:d.Id));r.ThresholdReached=threshold;r.PatternMatched=match;
            }
        }
        public bool Execute(ActionDefinition a)
        {
            if(!Active||!OpticalValidator.ValidAction(level,a))return false;var changed=false;var kind=PuzzleEventKind.LightSourceChanged;
            if(a.Kind==ActionKind.EnableOpticalSurface||a.Kind==ActionKind.DisableOpticalSurface){var v=a.Kind==ActionKind.EnableOpticalSurface;changed=enabled[a.ReferenceId]!=v;enabled[a.ReferenceId]=v;}
            else if(a.Kind==ActionKind.SetOpticalReflectivity){var m=materials[a.ReferenceId];changed=m.Reflectivity!=a.PhysicsValue;m.Reflectivity=a.PhysicsValue;}
            else if(a.Kind==ActionKind.SetOpticalAttenuation){var m=materials[a.ReferenceId];changed=m.Attenuation!=a.PhysicsValue;m.Attenuation=a.PhysicsValue;}
            else if(a.Kind==ActionKind.SetOpticalTransmission){var m=materials[a.ReferenceId];var c=new OpticalColor(a.X,a.Y,a.PhysicsValue);changed=m.Transmission.R!=c.R||m.Transmission.G!=c.G||m.Transmission.B!=c.B;m.Transmission=c;}
            else{var s=sources[a.ReferenceId];switch(a.Kind)
            {case ActionKind.EnableLightSource:case ActionKind.DisableLightSource:var v=a.Kind==ActionKind.EnableLightSource;changed=s.Enabled!=v;s.Enabled=v;kind=v?PuzzleEventKind.LightSourceEnabled:PuzzleEventKind.LightSourceDisabled;break;
             case ActionKind.SetLightIntensity:changed=s.Intensity!=a.PhysicsValue;s.Intensity=a.PhysicsValue;break;case ActionKind.SetLightRange:changed=s.Range!=a.PhysicsValue;s.Range=a.PhysicsValue;break;
             case ActionKind.SetLightDirection:changed=s.Angle!=a.Angle;s.Angle=a.Angle;break;case ActionKind.SetLightColor:var c=new OpticalColor(a.X,a.Y,a.PhysicsValue);changed=s.Color.R!=c.R||s.Color.G!=c.G||s.Color.B!=c.B;s.Color=c;break;}}
            if(changed){dirty=true;if(a.Kind<=ActionKind.SetLightRange)publish(new OpticalEvent(kind,level.Id,sourceId:a.ReferenceId));}return true;
        }
        public void Dispose(){disposed=true;paths.Clear();boundaries.Clear();events.Clear();}
    }
}
