using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class OpticalValidator
    {
        public static bool IsEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.LightSourceEnabled&&kind<=PuzzleEventKind.ShadowThresholdExited;
        public static bool IsSourceEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.LightSourceEnabled&&kind<=PuzzleEventKind.LightSourceChanged;
        public static bool IsReceiverEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.LightReceiverActivated&&kind<=PuzzleEventKind.ShadowThresholdExited;
        public static bool IsAction(ActionKind kind)=>kind>=ActionKind.EnableLightSource&&kind<=ActionKind.SetOpticalAttenuation;
        public static bool Number(double v,double lo,double hi)=>!double.IsNaN(v)&&!double.IsInfinity(v)&&v>=lo&&v<=hi;
        public static bool Color(OpticalColor c)=>Number(c.R,0,1)&&Number(c.G,0,1)&&Number(c.B,0,1);
        private static bool Position(OpticalVector p)=>Number(p.X,-100000,100000)&&Number(p.Y,-100000,100000);
        public static bool ValidAction(LevelDefinition level,ActionDefinition a)
        {
            if(a==null||!IsAction(a.Kind))return false;var d=level.Optics;
            if(a.Kind<=ActionKind.SetLightRange)
            {if(!d.Sources.Any(s=>s!=null&&s.Id==a.ReferenceId))return false;switch(a.Kind)
             {case ActionKind.SetLightIntensity:return Number(a.PhysicsValue,0,100);case ActionKind.SetLightColor:return Color(new OpticalColor(a.X,a.Y,a.PhysicsValue));case ActionKind.SetLightDirection:return Number(a.Angle,-100000,100000);case ActionKind.SetLightRange:return Number(a.PhysicsValue,1,d.MaximumDistance);default:return true;}}
            if(a.Kind==ActionKind.EnableOpticalSurface||a.Kind==ActionKind.DisableOpticalSurface)return d.Surfaces.Any(s=>s!=null&&s.Id==a.ReferenceId);
            var m=d.Materials.FirstOrDefault(x=>x!=null&&x.Id==a.ReferenceId);if(m==null)return false;
            if(a.Kind==ActionKind.SetOpticalReflectivity)return m.Kind==OpticalMaterialKind.Mirror&&Number(a.PhysicsValue,0,1);
            if(a.Kind==ActionKind.SetOpticalTransmission)return m.Kind==OpticalMaterialKind.Transmissive&&Color(new OpticalColor(a.X,a.Y,a.PhysicsValue));
            return m.Kind==OpticalMaterialKind.Transmissive&&Number(a.PhysicsValue,0,1);
        }
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors=new List<string>();var d=level.Optics;var entities=level.Entities.Where(e=>e?.Id!=null).GroupBy(e=>e.Id).ToDictionary(g=>g.Key,g=>g.First());
            var all=new HashSet<string>();void Id(string id){if(string.IsNullOrWhiteSpace(id)||!all.Add(id))errors.Add("Optics: missing/duplicate identifier: "+id);}
            void Owner(string id){if(id!=null&&!entities.ContainsKey(id))errors.Add("Optics: unknown owning entity: "+id);}
            if(d.Sources.Count>16||d.Surfaces.Count>64||d.Materials.Count>32||d.Receivers.Count>32||d.Shadows.Count>16||d.Shadows.Where(s=>s!=null).Sum(s=>s.Samples.Count)>128)errors.Add("Optics: content exceeds source16/surface64/material32/receiver32/shadow16/total sample128 limits.");
            if(d.MaximumReflections<0||d.MaximumReflections>8||d.MaximumRays<1||d.MaximumRays>4096||d.MaximumSegments<1||d.MaximumSegments>32768||!Number(d.MaximumDistance,1,100000)||!Number(d.MinimumIntensity,.000001,1))errors.Add("Optics: invalid path/reflection/intensity limits.");
            foreach(var m in d.Materials){if(m==null){errors.Add("Optical material missing.");continue;}Id(m.Id);if(!Enum.IsDefined(typeof(OpticalMaterialKind),m.Kind)||!Color(m.Transmission)||!Number(m.Attenuation,0,1)||!Number(m.Reflectivity,0,1))errors.Add("Optics: invalid material coefficients/color.");}
            foreach(var s in d.Sources){if(s==null){errors.Add("Optical source missing.");continue;}Id(s.Id);Owner(s.OwnerId);if(!Enum.IsDefined(typeof(OpticalSourceKind),s.Kind)||!Position(s.Position)||!Number(s.Angle,-100000,100000)||!Number(s.Intensity,0,100)||!Color(s.Color)||!Number(s.Range,1,d.MaximumDistance)||!Number(s.ConeAngle,.1,360))errors.Add("Optics: invalid source type, pose, color, cone, intensity or range.");}
            foreach(var s in d.Surfaces)
            {
                if(s==null){errors.Add("Optical surface missing.");continue;}Id(s.Id);Owner(s.OwnerId);var m=d.Materials.FirstOrDefault(x=>x!=null&&x.Id==s.MaterialId);if(m==null)errors.Add("Optics: unknown surface material.");
                if(!Enum.IsDefined(typeof(OpticalShape),s.Shape)||!Position(s.Position)||!Number(s.Angle,-100000,100000)||!Number(s.Width,.01,100000)||!Number(s.Height,.01,100000)||!Number(s.Radius,.01,50000)||s.Layer<0||s.Layer>31)errors.Add("Optics: invalid surface shape/pose/dimensions/layer.");
                var shape=s.Shape;if(s.ReuseColliderId!=null)
                {var collider=s.OwnerId!=null&&entities.TryGetValue(s.OwnerId,out var owner)?owner.Physics?.Colliders.FirstOrDefault(c=>c?.Id==s.ReuseColliderId):null;
                 if(collider==null)errors.Add("Optics: collider reuse requires a known owning physical collider.");else shape=collider.Kind==PhysicsColliderKind.Circle?OpticalShape.Circle:collider.Kind==PhysicsColliderKind.Box?OpticalShape.Box:OpticalShape.Polygon;
                 if(s.Position.X!=0||s.Position.Y!=0||s.Angle!=0)errors.Add("Optics: reused collider cannot have a competing local pose.");}
                if(shape==OpticalShape.Circle&&m?.Kind==OpticalMaterialKind.Mirror)errors.Add("Optics: curved mirrors are unsupported.");
                if(s.Shape==OpticalShape.Polygon&&s.ReuseColliderId==null&&!Polygon(s.Points))errors.Add("Optics: polygon requires 3..16 finite simple noncollinear vertices.");
            }
            void SourceRefs(IEnumerable<string> ids,bool shadow){foreach(var id in ids){var source=d.Sources.FirstOrDefault(s=>s?.Id==id);if(source==null||(shadow&&source.Kind==OpticalSourceKind.Beam))errors.Add("Optics: unknown/unsupported receiver source reference: "+id);}}
            foreach(var x in d.Receivers){if(x==null){errors.Add("Optical receiver missing.");continue;}Id(x.Id);Owner(x.OwnerId);SourceRefs(x.SourceIds,false);
                if(!Position(x.Position)||!Number(x.Radius,.01,10000)||!Number(x.MinimumIntensity,.000001,1600)||!Number(x.ColorTolerance,0,1)||!Number(x.Hysteresis,0,x.MinimumIntensity)||!Number(x.Duration,0,3600)||(x.ExpectedColor.HasValue&&(!Color(x.ExpectedColor.Value)||x.ExpectedColor.Value.Intensity==0)))errors.Add("Optics: invalid receiver geometry/threshold/color/duration.");}
            foreach(var x in d.Shadows){if(x==null){errors.Add("Shadow receiver missing.");continue;}Id(x.Id);Owner(x.OwnerId);SourceRefs(x.SourceIds,true);
                if(!Position(x.Position)||x.Samples.Count<1||x.Samples.Count>32||!x.Samples.Any(s=>s.MustBeShadowed)||!Number(x.CoverageThreshold,.000001,1)||!Number(x.MinimumLight,.000001,1600)||!Number(x.Hysteresis,0,x.CoverageThreshold)||x.Samples.Any(s=>!Position(s.Position)))errors.Add("Optics: invalid shadow samples/thresholds.");}
            void Trigger(EventTriggerDefinition t)
            {if(t==null)return;if(t.SourceId!=null&&(!IsSourceEvent(t.Kind)||!d.Sources.Any(s=>s?.Id==t.SourceId)))errors.Add("Optics: invalid source event filter.");
             if(t.ReceiverId!=null){var shadow=t.Kind==PuzzleEventKind.ShadowThresholdEntered||t.Kind==PuzzleEventKind.ShadowThresholdExited;var light=t.Kind>=PuzzleEventKind.LightReceiverActivated&&t.Kind<=PuzzleEventKind.LightColorUnmatched;
              if(!(shadow&&d.Shadows.Any(s=>s?.Id==t.ReceiverId))&&!(light&&d.Receivers.Any(r=>r?.Id==t.ReceiverId)))errors.Add("Optics: invalid receiver event filter.");}}
            void Condition(ConditionDefinition c,int depth=0)
            {if(c==null||depth>16)return;if(c.Kind>=ConditionKind.LightSourceEnabled&&c.Kind<=ConditionKind.ReceiverDuration)
             {var valid=c.Kind==ConditionKind.LightSourceEnabled?d.Sources.Any(s=>s?.Id==c.ReferenceId):(c.Kind==ConditionKind.ShadowCoverage||c.Kind==ConditionKind.ShadowPatternMatches)?d.Shadows.Any(s=>s?.Id==c.ReferenceId):d.Receivers.Any(s=>s?.Id==c.ReferenceId);
              if(!valid)errors.Add("Optics: invalid condition reference.");if(c.Kind==ConditionKind.ReceiverBySource&&!d.Sources.Any(s=>s?.Id==c.StateName))errors.Add("Optics: unknown contributing source.");
              if((c.Kind==ConditionKind.ShadowCoverage||c.Kind==ConditionKind.ReceiverDuration||c.Kind==ConditionKind.ReceiverIntensity)&&c.Number<0)errors.Add("Optics: threshold must be nonnegative.");if(c.Kind==ConditionKind.ShadowCoverage&&c.Number>1)errors.Add("Optics: coverage cannot exceed one.");}foreach(var child in c.Children)Condition(child,depth+1);}
            foreach(var rule in level.Rules){if(rule==null)continue;Trigger(rule.Trigger);Condition(rule.Condition);foreach(var a in rule.Actions)if(a!=null&&IsAction(a.Kind)&&!ValidAction(level,a))errors.Add("Optics: invalid action reference/type/value.");}
            foreach(var seq in level.Sequences)if(seq!=null)foreach(var t in seq.Steps)Trigger(t);return errors;
        }
        private static bool Polygon(IReadOnlyList<OpticalVector> points)
        {
            if(points.Count<3||points.Count>16)return false;double area=0;
            for(var i=0;i<points.Count;i++){var a=points[i];var b=points[(i+1)%points.Count];if(!Position(a)||(a-b).Length<.01||Math.Abs(OpticalVector.Cross(b-a,points[(i+2)%points.Count]-b))<1e-8)return false;area+=OpticalVector.Cross(a,b);
                for(var j=i+1;j<points.Count;j++){if(j==i+1||(i==0&&j==points.Count-1))continue;var c=points[j];var d=points[(j+1)%points.Count];if(OpticalVector.Cross(b-a,c-a)*OpticalVector.Cross(b-a,d-a)<=0&&OpticalVector.Cross(d-c,a-c)*OpticalVector.Cross(d-c,b-c)<=0)return false;}}
            return Math.Abs(area)>.01;
        }
    }
}
