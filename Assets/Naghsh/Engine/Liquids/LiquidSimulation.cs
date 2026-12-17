using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Diagnostics;
namespace Naghsh.Engine
{
    public sealed class LiquidSimulation:IDisposable
    {
        private readonly LevelDefinition level;private readonly LevelState state;private readonly PhysicsSystem physics;private readonly Action<PuzzleEvent> publish;private readonly Func<bool> boundary;
        private readonly LiquidSystemDefinition definition;private readonly Dictionary<string,int> indices=new Dictionary<string,int>();private readonly Dictionary<string,LiquidContainerState> containers=new Dictionary<string,LiquidContainerState>();
        private readonly Dictionary<string,LiquidSourceState> sources=new Dictionary<string,LiquidSourceState>();private readonly Dictionary<string,LiquidDrainState> drains=new Dictionary<string,LiquidDrainState>();private readonly Dictionary<string,LiquidConnectionState> connections=new Dictionary<string,LiquidConnectionState>();private readonly Dictionary<string,ValveState> valves=new Dictionary<string,ValveState>();private readonly Dictionary<string,bool> receivers=new Dictionary<string,bool>();
        private readonly Dictionary<string,LiquidConnectionDefinition> connectionDefinitions=new Dictionary<string,LiquidConnectionDefinition>();private readonly Dictionary<string,ValveDefinition> valveDefinitions=new Dictionary<string,ValveDefinition>();private readonly Dictionary<string,LiquidResponseDefinition> bodies=new Dictionary<string,LiquidResponseDefinition>();private readonly Dictionary<string,PhysicsBodyDefinition> bodyDefinitions=new Dictionary<string,PhysicsBodyDefinition>();private readonly HashSet<string> ownedEntities=new HashSet<string>();
        public bool UsesEntity(string id)=>ownedEntities.Contains(id);
        private readonly Dictionary<string,double> flows=new Dictionary<string,double>();private readonly Dictionary<string,bool> lastFlow=new Dictionary<string,bool>();
        private readonly List<Operation> operations=new List<Operation>();private readonly List<LiquidEvent> pending=new List<LiquidEvent>();private readonly double[] available,space,incoming,outgoing,sourceUse,lastNotified;private readonly bool[] lastFull,lastEmpty;private readonly Dictionary<string,double> commandPulses=new Dictionary<string,double>();private readonly Dictionary<string,double> overflowBudget=new Dictionary<string,double>();private readonly bool[,] membership;
        private bool disposed,stepping,publishing;private double accumulator,planAdded,planDrained,planSpilled;private readonly double initialTotal;
        private sealed class Operation { public string Id;public int Kind,Source,Destination;public LiquidSourceDefinition SourceDefinition;public LiquidDrainDefinition DrainDefinition;public LiquidConnectionDefinition Connection; }
        public ReadOnlyDictionary<string,LiquidContainerState> Containers { get; } public ReadOnlyDictionary<string,LiquidSourceState> Sources { get; } public ReadOnlyDictionary<string,LiquidDrainState> Drains { get; } public ReadOnlyDictionary<string,LiquidConnectionState> Connections { get; } public ReadOnlyDictionary<string,ValveState> Valves { get; } public ReadOnlyDictionary<string,bool> Receivers { get; } public ReadOnlyDictionary<string,double> LastFlows { get; }
        public double Added { get; private set; } public double Drained { get; private set; } public double Spilled { get; private set; } public double InitialTotal=>initialTotal;
        public long Revision { get; private set; } public bool Faulted { get; private set; } public string Diagnostic { get; private set; } public double DroppedSeconds { get; private set; }
        public double LastFlowMilliseconds { get; private set; } public double LastBuoyancyMilliseconds { get; private set; }
        public bool HasContent=>definition.Containers.Count>0;public bool Active=>!disposed&&!Faulted&&!physics.Disposed&&!physics.Faulted&&!physics.IsPaused&&state.Status==LevelStatus.Started;
        public double ConservationError=>TotalStored()+Drained+Spilled-Added-initialTotal;
        public double ConservationTolerance=>1e-7+1e-10*Math.Max(1,initialTotal+Added);
        public LiquidSimulation(LevelDefinition level,LevelState state,PhysicsSystem physics,Action<PuzzleEvent> publish,Func<bool> boundary=null)
        {
            this.level=level;this.state=state;this.physics=physics;this.publish=publish;this.boundary=boundary??(()=>true);definition=level.Liquids;
            var count=definition.Containers.Count;available=new double[count];space=new double[count];incoming=new double[count];outgoing=new double[count];lastNotified=new double[count];lastFull=new bool[count];lastEmpty=new bool[count];sourceUse=new double[definition.Sources.Count];
            for(var i=0;i<count;i++){var d=definition.Containers[i];indices.Add(d.Id,i);var s=new LiquidContainerState(d);containers.Add(d.Id,s);lastNotified[i]=s.Volume;lastFull[i]=s.Full;lastEmpty[i]=s.Empty;initialTotal+=s.Volume;}
            for(var i=0;i<definition.Sources.Count;i++){var d=definition.Sources[i];sources.Add(d.Id,new LiquidSourceState(d));if(!d.Infinite)initialTotal+=d.Supply;operations.Add(new Operation{Id=d.Id,Kind=0,Source=i,Destination=indices[d.TargetId],SourceDefinition=d});flows.Add(d.Id,0);lastFlow.Add(d.Id,false);}
            foreach(var d in definition.Drains){drains.Add(d.Id,new LiquidDrainState(d));operations.Add(new Operation{Id=d.Id,Kind=1,Source=indices[d.SourceId],Destination=d.DestinationId==null?-1:indices[d.DestinationId],DrainDefinition=d});flows.Add(d.Id,0);lastFlow.Add(d.Id,false);}
            foreach(var d in definition.Connections){connections.Add(d.Id,new LiquidConnectionState(d));connectionDefinitions.Add(d.Id,d);flows.Add(d.Id,0);lastFlow.Add(d.Id,false);if(d.Mode==LiquidFlowMode.Commanded)commandPulses.Add(d.Id,0);if(d.Mode==LiquidFlowMode.Overflow)overflowBudget.Add(d.Id,0);else operations.Add(new Operation{Id=d.Id,Kind=2,Source=indices[d.SourceId],Destination=indices[d.DestinationId],Connection=d});}
            foreach(var d in definition.Valves){valves.Add(d.Id,new ValveState(d));valveDefinitions.Add(d.Id,d);}foreach(var d in definition.Receivers)receivers.Add(d.Id,false);
            operations.Sort((a,b)=>string.CompareOrdinal(a.Id,b.Id));
            foreach(var e in level.Entities)if(e.Physics!=null){var response=e.Physics.LiquidResponse;if(response==null)foreach(var m in level.PhysicalMaterials)if(m.Id==e.Physics.MaterialId){response=m.LiquidResponse;break;}if(response?.Enabled==true){bodies.Add(e.Id,response);bodyDefinitions.Add(e.Id,e.Physics);ownedEntities.Add(e.Id);}}
            foreach(var c in definition.Containers)if(c.OwnerId!=null)ownedEntities.Add(c.OwnerId);
            membership=new bool[bodies.Count,count];Containers=new ReadOnlyDictionary<string,LiquidContainerState>(containers);Sources=new ReadOnlyDictionary<string,LiquidSourceState>(sources);Drains=new ReadOnlyDictionary<string,LiquidDrainState>(drains);Connections=new ReadOnlyDictionary<string,LiquidConnectionState>(connections);Valves=new ReadOnlyDictionary<string,ValveState>(valves);Receivers=new ReadOnlyDictionary<string,bool>(receivers);LastFlows=new ReadOnlyDictionary<string,double>(flows);
        }
        private bool Visible(string owner)=>owner==null||state.Entities[owner].Visible;
        public void Region(string id,out double left,out double bottom,out double width,out double height)
        {var d=definition.Containers[indices[id]];var owner=d.OwnerId==null?null:state.Entities[d.OwnerId];left=d.X-d.Width/2+(owner?.X??0);bottom=d.Y+(owner?.Y??0);width=d.Width;height=d.Height;}
        public double SurfaceHeight(string id){Region(id,out _,out var bottom,out _,out var height);return bottom+height*containers[id].FillRatio;}
        private double Rate(LiquidConnectionDefinition d)
        {var c=connections[d.Id];if(!c.Enabled||!Visible(definition.Containers[indices[d.SourceId]].OwnerId)||!Visible(definition.Containers[indices[d.DestinationId]].OwnerId))return 0;if(d.ValveId==null)return c.Rate;var valve=valves[d.ValveId];return Math.Min(c.Rate,valveDefinitions[d.ValveId].MaximumRate)*valve.Opening;}
        private double Multiplier=>definition.Liquids.Count==0?1:definition.Liquids[0].FlowMultiplier;
        private void Prepare(double seconds,bool preserveContinuousFlow=false)
        {
            for(var i=0;i<definition.Containers.Count;i++){var d=definition.Containers[i];var c=containers[d.Id];available[i]=c.Volume;space[i]=c.Capacity-c.Volume;incoming[i]=outgoing[i]=0;}
            Array.Clear(sourceUse,0,sourceUse.Length);planAdded=planDrained=planSpilled=0;
            if(!preserveContinuousFlow){foreach(var d in definition.Sources)flows[d.Id]=0;foreach(var d in definition.Drains)flows[d.Id]=0;}foreach(var d in definition.Connections){if(d.Mode==LiquidFlowMode.Commanded)flows[d.Id]=commandPulses[d.Id];else if(!preserveContinuousFlow)flows[d.Id]=0;if(d.Mode==LiquidFlowMode.Overflow)overflowBudget[d.Id]=Rate(d)*seconds*Multiplier;}
        }
        // Explicit overflow is the sole bounded cascade. Ordinary new arrivals cannot feed another edge this step.
        private double Receive(int destination,double requested,bool overflow)
        {
            var accepted=0.0;var remaining=requested;var at=destination;
            for(var hop=0;hop<=definition.Containers.Count&&remaining>0;hop++)
            {
                var d=definition.Containers[at];if(!Visible(d.OwnerId))break;var fill=Math.Min(remaining,space[at]);space[at]-=fill;incoming[at]+=fill;accepted+=fill;remaining-=fill;
                if(remaining<=0||!overflow||d.Overflow==LiquidOverflow.Stop)break;
                if(d.Overflow==LiquidOverflow.Spill){planSpilled+=remaining;accepted+=remaining;break;}
                var route=connectionDefinitions[d.OverflowConnectionId];var request=Math.Min(remaining,overflowBudget[route.Id]);if(request<=0)break;
                // Reserve only the downstream accepted portion. Route graph is acyclic and bounded by validation.
                var routed=ReceiveOverflow(indices[route.DestinationId],request,hop+1);overflowBudget[route.Id]-=routed;flows[route.Id]+=routed;accepted+=routed;break;
            }
            return accepted;
        }
        private double ReceiveOverflow(int destination,double requested,int depth)
        {
            // At most 32 overflow nodes; no ordinary flow reprocessing. Validation rejects overflow cycles.
            if(depth>definition.Containers.Count){Fail("Overflow routing depth exceeded.");return 0;}
            var d=definition.Containers[destination];if(!Visible(d.OwnerId))return 0;var fill=Math.Min(requested,space[destination]);space[destination]-=fill;incoming[destination]+=fill;var excess=requested-fill;
            if(excess<=0||d.Overflow==LiquidOverflow.Stop)return fill;if(d.Overflow==LiquidOverflow.Spill){planSpilled+=excess;return requested;}
            var route=connectionDefinitions[d.OverflowConnectionId];var limit=Math.Min(excess,overflowBudget[route.Id]);var routed=limit<=0?0:ReceiveOverflow(indices[route.DestinationId],limit,depth+1);overflowBudget[route.Id]-=routed;flows[route.Id]+=routed;return fill+routed;
        }
        private bool Commit()
        {
            if(Faulted)return false;var before=TotalStored();var predicted=0.0;
            for(var i=0;i<definition.Containers.Count;i++){var c=containers[definition.Containers[i].Id];var value=c.Volume-outgoing[i]+incoming[i];if(!LiquidValidator.Number(value,0,c.Capacity)){Fail("Liquid plan violates capacity/nonnegative bounds; previous committed volumes retained.");return false;}predicted+=value;}
            for(var i=0;i<definition.Sources.Count;i++){var d=definition.Sources[i];if(d.Infinite)continue;var remain=sources[d.Id].Remaining-sourceUse[i];if(remain<0||!LiquidValidator.Number(remain,0,1000000)){Fail("Finite liquid supply overdrawn.");return false;}predicted+=remain;}
            if(Math.Abs(predicted+planDrained+planSpilled-planAdded-before)>ConservationTolerance){Fail("Liquid plan failed conservation audit; previous committed volumes retained.");return false;}
            for(var i=0;i<definition.Containers.Count;i++)containers[definition.Containers[i].Id].Volume=containers[definition.Containers[i].Id].Volume-outgoing[i]+incoming[i];
            for(var i=0;i<definition.Sources.Count;i++)if(!definition.Sources[i].Infinite)sources[definition.Sources[i].Id].Remaining-=sourceUse[i];
            Added+=planAdded;Drained+=planDrained;Spilled+=planSpilled;var changed=planAdded!=0||planDrained!=0||planSpilled!=0;for(var i=0;i<incoming.Length;i++)changed|=incoming[i]!=outgoing[i];foreach(var used in sourceUse)changed|=used!=0;foreach(var flow in flows)changed|=(flow.Value>LiquidMath.Epsilon)!=lastFlow[flow.Key];foreach(var d in definition.Connections){changed|=connections[d.Id].LastTransferred!=flows[d.Id];connections[d.Id].LastTransferred=flows[d.Id];}if(changed)Revision++;return true;
        }
        public void Step(float seconds)
        {
            if(!Active||stepping||publishing||!boundary()||!HasContent)return;if(Math.Abs(seconds-level.PhysicsWorld.TimeStep)>1e-6)throw new ArgumentOutOfRangeException(nameof(seconds));stepping=true;var start=Stopwatch.GetTimestamp();
            try
            {
                Prepare(seconds);
                foreach(var op in operations)
                {
                    if(op.Kind==0){var d=op.SourceDefinition;var s=sources[d.Id];if(!s.Enabled||!Visible(d.OwnerId))continue;var requested=s.Rate*seconds*Multiplier;if(!s.Infinite)requested=Math.Min(requested,s.Remaining);var accepted=Receive(op.Destination,requested,true);if(s.Infinite)planAdded+=accepted;else sourceUse[op.Source]+=accepted;flows[d.Id]+=accepted;}
                    else if(op.Kind==1){var d=op.DrainDefinition;var s=drains[d.Id];if(!s.Enabled||!Visible(d.OwnerId)||!Visible(definition.Containers[op.Source].OwnerId))continue;var requested=Math.Min(available[op.Source],s.Rate*seconds*Multiplier);var accepted=op.Destination<0?requested:Receive(op.Destination,requested,true);if(op.Destination<0)planDrained+=accepted;available[op.Source]-=accepted;outgoing[op.Source]+=accepted;flows[d.Id]+=accepted;}
                    else{var d=op.Connection;if(d.Mode==LiquidFlowMode.Commanded)continue;var requested=Math.Min(available[op.Source],Rate(d)*seconds*Multiplier);
                        if(d.Mode==LiquidFlowMode.Gravity){var head=SurfaceHeight(d.SourceId)-SurfaceHeight(d.DestinationId);var a=definition.Containers[op.Source];var b=definition.Containers[op.Destination];requested=Math.Min(requested,Math.Max(0,head/(a.Height/a.Capacity+b.Height/b.Capacity)));}
                        var accepted=Receive(op.Destination,requested,true);available[op.Source]-=accepted;outgoing[op.Source]+=accepted;flows[d.Id]+=accepted;}
                }
                Commit();
            }
            finally{stepping=false;LastFlowMilliseconds=1000.0*(Stopwatch.GetTimestamp()-start)/Stopwatch.Frequency;}
        }
        public int Advance(double seconds,Action<float> committed)
        {
            if(!Active){accumulator=0;return 0;}if(!LiquidValidator.Number(seconds,0,double.MaxValue))throw new ArgumentOutOfRangeException(nameof(seconds));var accepted=Math.Min(.1,seconds);DroppedSeconds+=seconds-accepted;accumulator+=accepted;var count=0;var d=level.PhysicsWorld;
            while(Active&&accumulator+1e-9>=d.TimeStep&&count<d.MaximumSubsteps){accumulator-=d.TimeStep;Step(d.TimeStep);if(Faulted)break;count++;committed?.Invoke(d.TimeStep);}if(accumulator>=d.TimeStep){var drop=Math.Floor(accumulator/d.TimeStep)*d.TimeStep;DroppedSeconds+=drop;accumulator-=drop;}return count;
        }
        public void ClearBacklog()=>accumulator=0;
        public double TotalStored(){double total=0;foreach(var c in containers.Values)total+=c.Volume;foreach(var s in sources.Values)if(!s.Infinite)total+=s.Remaining;return total;}
        private double FractionIn(string entity,LiquidResponseDefinition body,LiquidContainerDefinition d)
        {if(!Visible(d.OwnerId))return 0;var pose=state.Entities[entity];Region(d.Id,out var left,out var bottom,out var width,out var height);return LiquidMath.Submerged(pose.X,pose.Y,body.Width,body.Height,left,bottom,width,height*containers[d.Id].FillRatio);}
        public double SubmergedFraction(string entity,string container=null)
        {if(disposed||!bodies.TryGetValue(entity??"",out var body)||!state.Entities[entity].Visible)return 0;if(container!=null)return indices.TryGetValue(container,out var i)?FractionIn(entity,body,definition.Containers[i]):0;var best=0.0;foreach(var d in definition.Containers)best=Math.Max(best,FractionIn(entity,body,d));return best;}
        public EnvironmentalForce CalculateBuoyancy(string entity)
        {
            if(!bodies.TryGetValue(entity??"",out var d))return default;var b=state.PhysicsBodies[entity];var e=state.Entities[entity];if(!e.Visible||physics.DesiredMode(entity)!=PhysicsBodyMode.Dynamic||b.Held||b.Frozen||e.Locked||!string.IsNullOrEmpty(e.SnapTargetId))return default;
            var fraction=SubmergedFraction(entity);var density=definition.Liquids.Count==0?0:definition.Liquids[0].Density;var g=b.GravityEnabled?b.GravityScale:0;var force=LiquidMath.Buoyancy(d,fraction,density,level.PhysicsWorld.GravityX*g,level.PhysicsWorld.GravityY*g,b.VelocityX,b.VelocityY);
            var bodyDefinition=bodyDefinitions[entity];return new EnvironmentalForce(bodyDefinition.FreezeX?0:force.X,bodyDefinition.FreezeY?0:force.Y);
        }
        public void ApplyBuoyancy()
        {if(!Active)return;var start=Stopwatch.GetTimestamp();foreach(var pair in bodies){var force=CalculateBuoyancy(pair.Key);if(force.X!=0||force.Y!=0)physics.Execute(new PhysicsCommand(PhysicsCommandKind.ApplyForce,pair.Key,force.X,force.Y));}LastBuoyancyMilliseconds=1000.0*(Stopwatch.GetTimestamp()-start)/Stopwatch.Frequency;}
        private bool EvaluateReceiver(LiquidReceiverDefinition d)
        {switch(d.Kind){case LiquidReceiverKind.Volume:return RuleComparison.Compare(containers[d.TargetId].Volume,d.Threshold,d.Comparison,d.Tolerance);case LiquidReceiverKind.FillRatio:return RuleComparison.Compare(containers[d.TargetId].FillRatio,d.Threshold,d.Comparison,d.Tolerance);case LiquidReceiverKind.Empty:return containers[d.TargetId].Empty;case LiquidReceiverKind.Full:return containers[d.TargetId].Full;case LiquidReceiverKind.Flow:return connections[d.TargetId].Active;case LiquidReceiverKind.Submerged:return RuleComparison.Compare(SubmergedFraction(d.EntityId,d.TargetId),d.Threshold,d.Comparison,d.Tolerance);default:return false;}}
        public void PublishBoundary()
        {
            if(!Active||stepping||publishing||!boundary())return;publishing=true;
            try
            {
                for(var i=0;i<definition.Containers.Count;i++){var d=definition.Containers[i];var c=containers[d.Id];if(Math.Abs(c.Volume-lastNotified[i])>=.01||c.Full!=lastFull[i]||c.Empty!=lastEmpty[i]){Queue(new LiquidEvent(PuzzleEventKind.LiquidVolumeChanged,level.Id,d.Id,c.Volume,lastNotified[i]));lastNotified[i]=c.Volume;}
                    if(c.Full&&!lastFull[i])Queue(new LiquidEvent(PuzzleEventKind.LiquidContainerFilled,level.Id,d.Id,c.Volume));if(c.Empty&&!lastEmpty[i])Queue(new LiquidEvent(PuzzleEventKind.LiquidContainerEmptied,level.Id,d.Id));lastFull[i]=c.Full;lastEmpty[i]=c.Empty;}
                foreach(var pair in flows){var active=pair.Value>LiquidMath.Epsilon;if(active!=lastFlow[pair.Key])Queue(new LiquidEvent(active?PuzzleEventKind.LiquidFlowStarted:PuzzleEventKind.LiquidFlowStopped,level.Id,pair.Key,pair.Value));lastFlow[pair.Key]=active;}
                foreach(var d in definition.Receivers){var value=EvaluateReceiver(d);if(value!=receivers[d.Id])Queue(new LiquidEvent(value?PuzzleEventKind.LiquidThresholdEntered:PuzzleEventKind.LiquidThresholdExited,level.Id,d.Id,value?1:0));receivers[d.Id]=value;}
                var b=0;foreach(var pair in bodies){for(var c=0;c<definition.Containers.Count;c++){var id=definition.Containers[c].Id;var fraction=SubmergedFraction(pair.Key,id);var inside=fraction>LiquidMath.Epsilon;if(inside!=membership[b,c])Queue(new LiquidEvent(inside?PuzzleEventKind.BodyEnteredLiquid:PuzzleEventKind.BodyExitedLiquid,level.Id,id,fraction,entity:pair.Key));membership[b,c]=inside;}b++;}
                foreach(var d in definition.Connections)if(d.Mode==LiquidFlowMode.Commanded)commandPulses[d.Id]=0;
                var batch=pending.Count;for(var i=0;i<batch&&Active;i++)publish(pending[i]);if(disposed||Faulted)pending.Clear();else pending.RemoveRange(0,batch);
            }
            finally{publishing=false;}
        }
        public bool Execute(ActionDefinition a)
        {
            if(!Active||stepping||!LiquidValidator.ValidAction(level,a))return false;var id=a.ReferenceId;
            if(a.Kind==ActionKind.TransferLiquid||a.Kind==ActionKind.TransferLiquidUntilBlocked)
            {var d=connectionDefinitions[id];if(Rate(d)<=0)return false;Prepare(0,true);var source=indices[d.SourceId];var requested=Math.Min(available[source],a.Kind==ActionKind.TransferLiquidUntilBlocked?available[source]:a.PhysicsValue);var accepted=Receive(indices[d.DestinationId],requested,false);outgoing[source]+=accepted;available[source]-=accepted;flows[id]+=accepted;var committed=Commit();if(committed)commandPulses[id]+=accepted;return committed;}
            if(a.Kind==ActionKind.AddLiquid||a.Kind==ActionKind.RemoveLiquid)
            {Prepare(0,true);var i=indices[id];if(a.Kind==ActionKind.AddLiquid){var accepted=Receive(i,a.PhysicsValue,false);planAdded+=accepted;}else{var removed=Math.Min(available[i],a.PhysicsValue);outgoing[i]=removed;planDrained+=removed;}return Commit();}
            PuzzleEventKind kind=PuzzleEventKind.LiquidControlChanged;double value=0,previous=0;
            switch(a.Kind)
            {case ActionKind.EnableLiquidSource:case ActionKind.DisableLiquidSource:var s=sources[id];previous=s.Enabled?1:0;s.Enabled=a.Kind==ActionKind.EnableLiquidSource;value=s.Enabled?1:0;kind=s.Enabled?PuzzleEventKind.LiquidSourceEnabled:PuzzleEventKind.LiquidSourceDisabled;break;
             case ActionKind.EnableLiquidDrain:case ActionKind.DisableLiquidDrain:var dr=drains[id];previous=dr.Enabled?1:0;dr.Enabled=a.Kind==ActionKind.EnableLiquidDrain;value=dr.Enabled?1:0;break;
             case ActionKind.EnableLiquidConnection:case ActionKind.DisableLiquidConnection:var c=connections[id];previous=c.Enabled?1:0;c.Enabled=a.Kind==ActionKind.EnableLiquidConnection;value=c.Enabled?1:0;break;
             case ActionKind.OpenLiquidValve:case ActionKind.CloseLiquidValve:case ActionKind.SetLiquidValveOpening:var v=valves[id];previous=v.Opening;v.Opening=a.Kind==ActionKind.SetLiquidValveOpening?a.PhysicsValue:a.Kind==ActionKind.OpenLiquidValve?1:0;value=v.Opening;kind=PuzzleEventKind.ValveStateChanged;break;
             case ActionKind.SetLiquidFlowRate:if(sources.TryGetValue(id,out var src)){previous=src.Rate;src.Rate=a.PhysicsValue;}else if(drains.TryGetValue(id,out var drain)){previous=drain.Rate;drain.Rate=a.PhysicsValue;}else{previous=connections[id].Rate;connections[id].Rate=a.PhysicsValue;}value=a.PhysicsValue;break;default:return false;}
            if(previous!=value){Queue(new LiquidEvent(kind,level.Id,id,value,previous));Revision++;}return true;
        }
        private void Queue(LiquidEvent e){if(disposed||Faulted)return;if(pending.Count>=level.RuleLimits.MaximumQueuedEvents){Fail("Liquid event budget exceeded; reset the level.");return;}pending.Add(e);}
        public void Fail(string message){if(Faulted||disposed)return;Faulted=true;Diagnostic=message;pending.Clear();physics.Fail(message);}
        public void Dispose(){disposed=true;pending.Clear();accumulator=0;}
    }
}
