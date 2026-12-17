using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class ForceFieldValidator
    {
        public static bool Bounded(float v,float low,float high)=>InteractionMath.Finite(v)&&v>=low&&v<=high;
        public static bool Direction(float x,float y)=>Bounded(x,-10000,10000)&&Bounded(y,-10000,10000)&&((double)x*x+(double)y*y)>.000001;
        public static bool IsAction(ActionKind kind)=>kind>=ActionKind.EnableField&&kind<=ActionKind.SetMagneticPolarity;
        public static bool IsEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.ForceFieldEnabled&&kind<=PuzzleEventKind.MagneticPolarityChanged;
        public static bool IsFieldEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.ForceFieldEnabled&&kind<=PuzzleEventKind.EntityExitedForceField;
        public static bool IsCondition(ConditionKind kind)=>kind>=ConditionKind.FieldEnabled&&kind<=ConditionKind.MagneticDistance;
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors=new List<string>();var fields=new Dictionary<string,ForceFieldDefinition>();
            var entities=level.Entities.Where(e=>e!=null&&e.Id!=null).GroupBy(e=>e.Id).ToDictionary(g=>g.Key,g=>g.First());
            var materials=level.PhysicalMaterials.Where(m=>m!=null&&m.Id!=null).GroupBy(m=>m.Id).ToDictionary(g=>g.Key,g=>g.First());
            MagneticResponseDefinition Magnetic(string id){if(id==null||!entities.TryGetValue(id,out var e)||e.Physics==null)return null;return e.Physics.Magnetism??(materials.TryGetValue(e.Physics.MaterialId??"",out var m)?m.Magnetism:null);}
            void CheckMagnetic(MagneticResponseDefinition m){if(m==null)return;if(!Enum.IsDefined(typeof(MagneticPolarity),m.Polarity)||!Bounded(m.Strength,0,100)||!Bounded(m.Range,1,100000))errors.Add("Invalid magnetic polarity, strength [0,100], or range [1,100000].");}
            foreach(var m in level.PhysicalMaterials)if(m!=null)CheckMagnetic(m.Magnetism);
            foreach(var e in level.Entities)if(e?.Physics!=null){CheckMagnetic(e.Physics.Magnetism);if(!Bounded(e.Physics.WindResponse,0,100))errors.Add("Invalid wind response [0,100].");}
            if(!Bounded(level.MaximumEnvironmentalForce,.001f,10000))errors.Add("Maximum environmental force must be in [0.001,10000] N.");
            if(level.ForceFields.Count>32)errors.Add("At most 32 force fields per level.");
            foreach(var f in level.ForceFields)
            {
                if(f==null||string.IsNullOrWhiteSpace(f.Id)){errors.Add("Force field identifier missing.");continue;}
                if(fields.ContainsKey(f.Id))errors.Add("Duplicate force field identifier: "+f.Id);else fields.Add(f.Id,f);
                if(!Enum.IsDefined(typeof(ForceFieldKind),f.Kind)||!Enum.IsDefined(typeof(ForceRegion),f.Region)||!Enum.IsDefined(typeof(ForceFalloff),f.Falloff))errors.Add("Unsupported field type, region, or falloff.");
                if(!Bounded(f.X,-100000,100000)||!Bounded(f.Y,-100000,100000)||!Direction(f.DirectionX,f.DirectionY)||!Bounded(f.Strength,0,10000)||!Bounded(f.Range,1,100000)||!Bounded(f.Width,1,100000)||!Bounded(f.Height,1,100000)||!Bounded(f.MaximumForce,.001f,10000))errors.Add("Field "+f.Id+": invalid finite dimensions, direction, strength or maximum force.");
                if(!Bounded(f.GustAmplitude,0,1)||!Bounded(f.GustPeriod,.05f,3600)||(f.Kind!=ForceFieldKind.Wind&&f.GustAmplitude!=0))errors.Add("Gusts require Wind, amplitude [0,1], period [0.05,3600].");
                if(f.Kind==ForceFieldKind.Magnetic&&f.Pole!=MagneticPolarity.North&&f.Pole!=MagneticPolarity.South)errors.Add("Magnetic fields require a North or South pole.");
                if(f.OwnerId!=null&&!entities.ContainsKey(f.OwnerId))errors.Add("Unknown field owner: "+f.OwnerId);
                foreach(var id in f.EntityIds)if(id==null||!entities.TryGetValue(id,out var e)||e.Physics==null)errors.Add("Unknown/nonphysical field target: "+id);
                foreach(var id in f.MaterialIds)if(id==null||!materials.ContainsKey(id))errors.Add("Unknown field material: "+id);
                foreach(var category in f.Categories)if(string.IsNullOrWhiteSpace(category)||!entities.Values.Any(e=>e.Category==category))errors.Add("Unknown field category: "+category);
            }
            void Physical(string id){if(id==null||!entities.TryGetValue(id,out var e)||e.Physics==null)errors.Add("Environmental query requires a physical entity: "+id);}
            void Trigger(EventTriggerDefinition t)
            {if(t==null||!IsEvent(t.Kind))return;if(t.FieldId!=null&&(!IsFieldEvent(t.Kind)||!fields.ContainsKey(t.FieldId)))errors.Add("Invalid force-field trigger reference.");
             if(t.EntityId!=null){Physical(t.EntityId);if(t.Kind<=PuzzleEventKind.ForceFieldChanged)errors.Add("Field configuration events do not have an entity.");}}
            void Condition(ConditionDefinition c,int depth=0)
            {if(c==null||depth>16)return;if(IsCondition(c.Kind))
             {if(c.Kind<=ConditionKind.FieldDirection){if(!fields.ContainsKey(c.ReferenceId??""))errors.Add("Unknown force-field condition reference.");if(c.Kind==ConditionKind.EntityInsideField)Physical(c.EntityId);if(c.Kind==ConditionKind.FieldDirection&&(!Direction(c.X,c.Y)||c.Tolerance>180))errors.Add("Invalid field direction condition.");}
              else{Physical(c.EntityId);if(c.Kind==ConditionKind.MagneticPolarity&&(!Enum.TryParse<MagneticPolarity>(c.StateName,out var polarity)||!Enum.IsDefined(typeof(MagneticPolarity),polarity)))errors.Add("Invalid magnetic polarity condition.");if(c.Kind==ConditionKind.MagneticDistance){Physical(c.OtherEntityId);if(c.EntityId==c.OtherEntityId||c.Number<0)errors.Add("Invalid magnetic pair distance.");}}}
             foreach(var child in c.Children)Condition(child,depth+1);}
            foreach(var rule in level.Rules){if(rule==null)continue;Trigger(rule.Trigger);Condition(rule.Condition);foreach(var a in rule.Actions)
            {if(a==null||!IsAction(a.Kind))continue;if(a.Kind==ActionKind.SetMagneticPolarity){var m=Magnetic(a.EntityId);if(m==null||!m.AllowPolarityChange||!Enum.TryParse<MagneticPolarity>(a.Text,out var p)||!Enum.IsDefined(typeof(MagneticPolarity),p))errors.Add("Polarity action requires authored permission and a valid polarity.");continue;}
             if(!fields.TryGetValue(a.ReferenceId??"",out var f)){errors.Add("Unknown force-field action reference.");continue;}
             if(a.Kind==ActionKind.SetFieldStrength&&!Bounded(a.PhysicsValue,0,10000))errors.Add("Invalid field strength action.");
             if(a.Kind==ActionKind.SetFieldRange&&(f.Region!=ForceRegion.Circle||!Bounded(a.PhysicsValue,1,100000)))errors.Add("Range action requires circular field and range [1,100000].");
             if(a.Kind==ActionKind.SetFieldDirection&&(!Direction(a.X,a.Y)||(f.Kind!=ForceFieldKind.Wind&&f.Kind!=ForceFieldKind.Directional)))errors.Add("Direction action requires directional/wind field and nonzero vector.");
             if(a.Kind==ActionKind.SetFieldPosition&&(f.OwnerId!=null||!Bounded(a.X,-100000,100000)||!Bounded(a.Y,-100000,100000)))errors.Add("Position action requires unowned field and bounded position.");}}
            foreach(var seq in level.Sequences)if(seq!=null)foreach(var t in seq.Steps)Trigger(t);
            return errors;
        }
    }
}
