using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
namespace Naghsh.Engine
{
    // Bounded level-local calculation; only PhysicsSystem sends commands to the existing native driver.
    public sealed class ForceFieldSystem : IDisposable
    {
        private readonly LevelDefinition definition;private readonly LevelState state;private readonly PhysicsSystem physics;private readonly Action<PuzzleEvent> publish;
        private readonly List<EntityDefinition> bodies=new List<EntityDefinition>();private readonly Dictionary<string,MagneticResponseDefinition> magnetic=new Dictionary<string,MagneticResponseDefinition>();
        private readonly Dictionary<string,MagneticPolarity> poles=new Dictionary<string,MagneticPolarity>();private readonly Dictionary<string,ForceFieldState> fields=new Dictionary<string,ForceFieldState>();
        private readonly Dictionary<string,ForceFieldDefinition> definitions=new Dictionary<string,ForceFieldDefinition>();
        private readonly double[] fx,fy;private readonly bool[,] members,previous;private readonly bool[,] pairs,previousPairs;
        private bool disposed;private readonly List<PuzzleEvent> pending=new List<PuzzleEvent>();
        public ReadOnlyDictionary<string,ForceFieldState> Fields { get; } public ReadOnlyDictionary<string,MagneticPolarity> Polarities { get; }
        public double SimulationTime { get; private set; } public int PairEvaluations { get; private set; }
        public ForceFieldSystem(LevelDefinition definition,LevelState state,PhysicsSystem physics,Action<PuzzleEvent> publish)
        {
            this.definition=definition;this.state=state;this.physics=physics;this.publish=publish;
            foreach(var d in definition.ForceFields){fields.Add(d.Id,new ForceFieldState(d));definitions.Add(d.Id,d);}
            foreach(var e in definition.Entities)if(e.Physics!=null){bodies.Add(e);var m=e.Physics.Magnetism;
                if(m==null)foreach(var material in definition.PhysicalMaterials)if(material.Id==e.Physics.MaterialId){m=material.Magnetism;break;}
                magnetic.Add(e.Id,m);poles.Add(e.Id,m.Polarity);}
            Fields=new ReadOnlyDictionary<string,ForceFieldState>(fields);Polarities=new ReadOnlyDictionary<string,MagneticPolarity>(poles);
            fx=new double[bodies.Count];fy=new double[bodies.Count];members=new bool[definition.ForceFields.Count,bodies.Count];previous=new bool[definition.ForceFields.Count,bodies.Count];pairs=new bool[bodies.Count,bodies.Count];previousPairs=new bool[bodies.Count,bodies.Count];
        }
        public bool Active=>!disposed&&!physics.Disposed&&!physics.Faulted&&!physics.IsPaused&&state.Status==LevelStatus.Started;
        public bool MagneticInRange(string a,string b)
        {if(disposed||a==b||!poles.ContainsKey(a??"")||!poles.ContainsKey(b??""))return false;var pa=state.Entities[a];var pb=state.Entities[b];return pa.Visible&&pb.Visible&&ForceMath.MagneticSign(poles[a],poles[b])!=0&&InteractionMath.Distance(pa.X,pa.Y,pb.X,pb.Y)<=Math.Min(magnetic[a].Range,magnetic[b].Range);}
        public bool HasResponse(string id)=>poles.TryGetValue(id??"",out var p)&&p!=MagneticPolarity.None;
        public bool TryWorldField(string id,out float x,out float y,out float dx,out float dy)
        {
            x=y=dx=dy=0;if(disposed||!fields.TryGetValue(id??"",out var f))return false;var d=definitions[id];x=f.X;y=f.Y;dx=f.DirectionX;dy=f.DirectionY;
            if(d.OwnerId!=null){var owner=state.Entities[d.OwnerId];if(!owner.Visible)return false;var a=owner.Rotation*Math.PI/180;var c=Math.Cos(a);var s=Math.Sin(a);
                x=owner.X+(float)(f.X*c-f.Y*s);y=owner.Y+(float)(f.X*s+f.Y*c);dx=(float)(f.DirectionX*c-f.DirectionY*s);dy=(float)(f.DirectionX*s+f.DirectionY*c);}
            return f.Enabled;
        }
        private bool Filter(ForceFieldDefinition d,EntityDefinition e)
        {return e.Id!=d.OwnerId&&(d.EntityIds.Count==0||d.EntityIds.Contains(e.Id))&&(d.Categories.Count==0||d.Categories.Contains(e.Category))&&(d.MaterialIds.Count==0||d.MaterialIds.Contains(e.Physics.MaterialId));}
        private bool Geometry(ForceFieldDefinition d,ForceFieldState f,EntityDefinition e,out float vx,out float vy,out float t)
        {
            vx=vy=t=0;if(!Filter(d,e)||!state.Entities[e.Id].Visible||!TryWorldField(d.Id,out var x,out var y,out _,out _))return false;
            var pose=state.Entities[e.Id];vx=x-pose.X;vy=y-pose.Y;
            if(d.Region==ForceRegion.Circle)t=InteractionMath.Distance(x,y,pose.X,pose.Y)/f.Range;
            else{double a=d.OwnerId==null?0:-state.Entities[d.OwnerId].Rotation*Math.PI/180;var c=Math.Cos(a);var s=Math.Sin(a);t=(float)Math.Max(Math.Abs(vx*c-vy*s)/(d.Width/2),Math.Abs(vx*s+vy*c)/(d.Height/2));}
            return t<=1;
        }
        public bool Inside(string field,string entity)
        {if(disposed||!definitions.TryGetValue(field??"",out var d))return false;foreach(var e in bodies)if(e.Id==entity)return Geometry(d,fields[field],e,out _,out _,out _)&&(d.Kind!=ForceFieldKind.Magnetic||ForceMath.MagneticSign(d.Pole,poles[e.Id])!=0);return false;}
        public EnvironmentalForce Calculate(string field,string entity)
        {
            if(!definitions.TryGetValue(field??"",out var d))return default;EntityDefinition e=null;foreach(var b in bodies)if(b.Id==entity){e=b;break;}if(e==null)return default;
            return Calculate(d,fields[field],e);
        }
        private EnvironmentalForce Calculate(ForceFieldDefinition d,ForceFieldState f,EntityDefinition e)
        {
            if(!Geometry(d,f,e,out var vx,out var vy,out var t))return default;
            float dx,dy;var sign=1;
            if(d.Kind==ForceFieldKind.Wind||d.Kind==ForceFieldKind.Directional){TryWorldField(d.Id,out _,out _,out dx,out dy);}
            else{dx=vx;dy=vy;if(d.Kind==ForceFieldKind.RadialRepulsion)sign=-1;if(d.Kind==ForceFieldKind.Magnetic)sign=ForceMath.MagneticSign(d.Pole,poles[e.Id]);}
            var length=Math.Sqrt((double)dx*dx+(double)dy*dy);if(length<.000001||sign==0)return default;
            var strength=(double)f.Strength*ForceMath.Falloff(d.Falloff,t)*sign;
            if(d.Kind==ForceFieldKind.Wind){strength*=e.Physics.WindResponse;strength*=1+d.GustAmplitude*Math.Sin(SimulationTime*2*Math.PI/d.GustPeriod);}
            if(d.Kind==ForceFieldKind.Magnetic)strength*=magnetic[e.Id].Strength;
            return ForceMath.Clamp(dx/length*strength,dy/length*strength,d.MaximumForce);
        }
        private bool Eligible(int i)
        {var id=bodies[i].Id;var e=state.Entities[id];var b=state.PhysicsBodies[id];return e.Visible&&physics.DesiredMode(id)==PhysicsBodyMode.Dynamic&&!b.Held&&!b.Frozen&&!e.Locked&&string.IsNullOrEmpty(e.SnapTargetId);}
        public void AccumulateAndApply()
        {
            if(!Active)return;Array.Clear(fx,0,fx.Length);Array.Clear(fy,0,fy.Length);PairEvaluations=0;
            foreach(var d in definition.ForceFields){var f=fields[d.Id];for(var i=0;i<bodies.Count;i++){if(!Eligible(i))continue;var force=Calculate(d,f,bodies[i]);fx[i]+=force.X;fy[i]+=force.Y;}}
            // Hard cap of 128 authored bodies bounds this to 8128 unordered candidates; no scene searches.
            for(var i=0;i<bodies.Count;i++)for(var j=i+1;j<bodies.Count;j++)
            {
                var a=bodies[i].Id;var b=bodies[j].Id;var sign=ForceMath.MagneticSign(poles[a],poles[b]);if(sign==0||!state.Entities[a].Visible||!state.Entities[b].Visible)continue;
                PairEvaluations++;var pa=state.Entities[a];var pb=state.Entities[b];var dx=(double)pb.X-pa.X;var dy=(double)pb.Y-pa.Y;var distance=Math.Sqrt(dx*dx+dy*dy);var ma=magnetic[a];var mb=magnetic[b];var range=Math.Min(ma.Range,mb.Range);
                if(distance>range||distance<.000001)continue;var strength=(double)ma.Strength*mb.Strength*ForceMath.Falloff(ForceFalloff.InverseSquare,(float)(distance/range))*sign;
                var force=ForceMath.Clamp(dx/distance*strength,dy/distance*strength,definition.MaximumEnvironmentalForce);
                if(Eligible(i)){fx[i]+=force.X;fy[i]+=force.Y;}if(Eligible(j)){fx[j]-=force.X;fy[j]-=force.Y;}
            }
            for(var i=0;i<bodies.Count;i++)if(Eligible(i))
            {var d=bodies[i].Physics;var force=ForceMath.Clamp(d.FreezeX?0:fx[i],d.FreezeY?0:fy[i],definition.MaximumEnvironmentalForce);
             if(force.X!=0||force.Y!=0)physics.Execute(new PhysicsCommand(PhysicsCommandKind.ApplyForce,bodies[i].Id,force.X,force.Y));}
        }
        // Called after native snapshots commit, before PhysicsSystem publishes pose/contact events.
        public void CommitMembership(float seconds)
        {
            if(!Active)return;SimulationTime+=seconds;pending.Clear();
            for(var f=0;f<definition.ForceFields.Count;f++)for(var i=0;i<bodies.Count;i++)
            {var d=definition.ForceFields[f];members[f,i]=Inside(d.Id,bodies[i].Id);if(members[f,i]!=previous[f,i])pending.Add(new ForceFieldEvent(members[f,i]?PuzzleEventKind.EntityEnteredForceField:PuzzleEventKind.EntityExitedForceField,definition.Id,d.Id,bodies[i].Id));previous[f,i]=members[f,i];}
            for(var i=0;i<bodies.Count;i++)for(var j=i+1;j<bodies.Count;j++)
            {var a=bodies[i].Id;var b=bodies[j].Id;var pa=state.Entities[a];var pb=state.Entities[b];pairs[i,j]=state.Entities[a].Visible&&state.Entities[b].Visible&&ForceMath.MagneticSign(poles[a],poles[b])!=0&&InteractionMath.Distance(pa.X,pa.Y,pb.X,pb.Y)<=Math.Min(magnetic[a].Range,magnetic[b].Range);
             if(pairs[i,j]!=previousPairs[i,j]){var first=string.CompareOrdinal(a,b)<0?a:b;var second=first==a?b:a;pending.Add(new MagneticRangeEvent(pairs[i,j]?PuzzleEventKind.MagneticRangeEntered:PuzzleEventKind.MagneticRangeExited,definition.Id,first,second));}previousPairs[i,j]=pairs[i,j];}
        }
        public void PublishMembership(){for(var i=0;i<pending.Count&&Active;i++)publish(pending[i]);pending.Clear();}
        public bool Execute(ActionDefinition a)
        {
            if(!Active)return false;
            if(a.Kind==ActionKind.SetMagneticPolarity)
            {if(!magnetic.TryGetValue(a.EntityId??"",out var m)||!m.AllowPolarityChange||!Enum.TryParse<MagneticPolarity>(a.Text,out var p)||!Enum.IsDefined(typeof(MagneticPolarity),p))return false;
             if(poles[a.EntityId]==p)return true;var previousPole=poles[a.EntityId];poles[a.EntityId]=p;publish(new MagneticPolarityChangedEvent(definition.Id,a.EntityId,previousPole,p));return true;}
            if(!fields.TryGetValue(a.ReferenceId??"",out var f))return false;var d=definitions[a.ReferenceId];var changed=false;var kind=PuzzleEventKind.ForceFieldChanged;
            switch(a.Kind)
            {
                case ActionKind.EnableField:case ActionKind.DisableField:var enabled=a.Kind==ActionKind.EnableField;changed=f.Enabled!=enabled;f.Enabled=enabled;kind=enabled?PuzzleEventKind.ForceFieldEnabled:PuzzleEventKind.ForceFieldDisabled;break;
                case ActionKind.SetFieldStrength:if(!ForceFieldValidator.Bounded(a.PhysicsValue,0,10000))return false;changed=f.Strength!=a.PhysicsValue;f.Strength=a.PhysicsValue;break;
                case ActionKind.SetFieldDirection:if(!ForceFieldValidator.Direction(a.X,a.Y)||!(d.Kind==ForceFieldKind.Wind||d.Kind==ForceFieldKind.Directional))return false;changed=f.DirectionX!=a.X||f.DirectionY!=a.Y;f.DirectionX=a.X;f.DirectionY=a.Y;break;
                case ActionKind.SetFieldRange:if(d.Region!=ForceRegion.Circle||!ForceFieldValidator.Bounded(a.PhysicsValue,1,100000))return false;changed=f.Range!=a.PhysicsValue;f.Range=a.PhysicsValue;break;
                case ActionKind.SetFieldPosition:if(d.OwnerId!=null||!ForceFieldValidator.Bounded(a.X,-100000,100000)||!ForceFieldValidator.Bounded(a.Y,-100000,100000))return false;changed=f.X!=a.X||f.Y!=a.Y;f.X=a.X;f.Y=a.Y;break;
                default:return false;
            }
            if(changed)publish(new ForceFieldEvent(kind,definition.Id,a.ReferenceId));return true;
        }
        public void Dispose(){disposed=true;pending.Clear();Array.Clear(previous,0,previous.Length);Array.Clear(previousPairs,0,previousPairs.Length);}
    }
}
