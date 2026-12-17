using System;
using System.Collections.Generic;
using System.Linq;
namespace Naghsh.Engine
{
    public static class LiquidValidator
    {
        public static bool Number(double value,double minimum,double maximum)=>!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=minimum&&value<=maximum;
        public static bool IsAction(ActionKind kind)=>kind>=ActionKind.EnableLiquidSource&&kind<=ActionKind.RemoveLiquid;
        public static bool IsEvent(PuzzleEventKind kind)=>kind>=PuzzleEventKind.LiquidSourceEnabled&&kind<=PuzzleEventKind.BodyExitedLiquid;
        public static bool ValidAction(LevelDefinition level,ActionDefinition a)
        {
            if(a==null||!IsAction(a.Kind))return false;var d=level.Liquids;var id=a.ReferenceId;
            if(a.Kind==ActionKind.EnableLiquidSource||a.Kind==ActionKind.DisableLiquidSource)return d.Sources.Any(x=>x?.Id==id);
            if(a.Kind==ActionKind.EnableLiquidDrain||a.Kind==ActionKind.DisableLiquidDrain)return d.Drains.Any(x=>x?.Id==id);
            if(a.Kind==ActionKind.OpenLiquidValve||a.Kind==ActionKind.CloseLiquidValve||a.Kind==ActionKind.SetLiquidValveOpening)return d.Valves.Any(x=>x?.Id==id)&&(a.Kind!=ActionKind.SetLiquidValveOpening||Number(a.PhysicsValue,0,1));
            if(a.Kind==ActionKind.EnableLiquidConnection||a.Kind==ActionKind.DisableLiquidConnection)return d.Connections.Any(x=>x?.Id==id);
            if(a.Kind==ActionKind.SetLiquidFlowRate)return Number(a.PhysicsValue,0,100000)&&(d.Sources.Any(x=>x?.Id==id)||d.Drains.Any(x=>x?.Id==id)||d.Connections.Any(x=>x?.Id==id));
            if(a.Kind==ActionKind.TransferLiquid||a.Kind==ActionKind.TransferLiquidUntilBlocked)return d.Connections.Any(x=>x?.Id==id&&x.Mode==LiquidFlowMode.Commanded)&&(a.Kind==ActionKind.TransferLiquidUntilBlocked||Number(a.PhysicsValue,.00000001,1000000));
            return d.Containers.Any(x=>x?.Id==id)&&Number(a.PhysicsValue,.00000001,1000000);
        }
        public static bool ValidTrigger(LevelDefinition level,EventTriggerDefinition t)
        {
            if(t==null)return false;if(!IsEvent(t.Kind))return t.LiquidTargetId==null;var d=level.Liquids;var id=t.LiquidTargetId;var body=t.Kind==PuzzleEventKind.BodyEnteredLiquid||t.Kind==PuzzleEventKind.BodyExitedLiquid;
            if(t.EntityId!=null&&(!body||!level.Entities.Any(e=>e?.Id==t.EntityId&&e.Physics!=null)))return false;
            if(id==null)return true;
            switch(t.Kind)
            {case PuzzleEventKind.LiquidSourceEnabled:case PuzzleEventKind.LiquidSourceDisabled:return d.Sources.Any(x=>x?.Id==id);
             case PuzzleEventKind.ValveStateChanged:return d.Valves.Any(x=>x?.Id==id);
             case PuzzleEventKind.LiquidThresholdEntered:case PuzzleEventKind.LiquidThresholdExited:return d.Receivers.Any(x=>x?.Id==id);
             case PuzzleEventKind.LiquidFlowStarted:case PuzzleEventKind.LiquidFlowStopped:return d.Connections.Any(x=>x?.Id==id)||d.Sources.Any(x=>x?.Id==id)||d.Drains.Any(x=>x?.Id==id);
             case PuzzleEventKind.LiquidControlChanged:return d.Connections.Any(x=>x?.Id==id)||d.Sources.Any(x=>x?.Id==id)||d.Drains.Any(x=>x?.Id==id);
             default:return d.Containers.Any(x=>x?.Id==id);}
        }
        public static IReadOnlyList<string> Validate(LevelDefinition level)
        {
            var errors=new List<string>();var d=level.Liquids;var ids=new HashSet<string>();
            var entities=level.Entities.Where(e=>e?.Id!=null).GroupBy(e=>e.Id).ToDictionary(g=>g.Key,g=>g.First());var containers=d.Containers.Where(c=>c?.Id!=null).GroupBy(c=>c.Id).ToDictionary(g=>g.Key,g=>g.First());var connections=d.Connections.Where(c=>c?.Id!=null).GroupBy(c=>c.Id).ToDictionary(g=>g.Key,g=>g.First());
            void Id(string id){if(string.IsNullOrWhiteSpace(id)||!ids.Add(id))errors.Add("Liquids: missing/duplicate identifier: "+id);}
            void Owner(string id){if(id!=null&&!entities.ContainsKey(id))errors.Add("Liquids: unknown owning entity: "+id);}
            void Container(string id){if(id==null||!containers.ContainsKey(id))errors.Add("Liquids: unknown container: "+id);}
            void Response(LiquidResponseDefinition b){if(b==null)return;if(!Number(b.DisplacedVolume,.000001,10000)||!Number(b.Width,.01,10000)||!Number(b.Height,.01,10000)||!Number(b.Multiplier,0,100)||!Number(b.Resistance,0,1000)||!Number(b.MaximumForce,.001,10000))errors.Add("Liquids: invalid displaced volume, submerged geometry, response/resistance or force cap.");}
            if(d.Liquids.Count>1||(d.Containers.Count>0&&d.Liquids.Count!=1))errors.Add("Liquids: one water-model liquid is supported; mixing is unsupported.");
            if(d.Containers.Count>32||d.Sources.Count>16||d.Drains.Count>16||d.Connections.Count>96||d.Valves.Count>32||d.Receivers.Count>64)errors.Add("Liquids: exceeds container32/source16/drain16/connection96/valve32/receiver64 limits.");
            foreach(var l in d.Liquids){if(l==null){errors.Add("Liquid definition missing.");continue;}Id(l.Id);if(!OpticalValidator.Color(l.Color)||!Number(l.Density,.000001,100)||!Number(l.FlowMultiplier,0,100))errors.Add("Liquids: invalid liquid color/density/flow multiplier.");}
            foreach(var c in d.Containers)
            {
                if(c==null){errors.Add("Liquid container missing.");continue;}Id(c.Id);Owner(c.OwnerId);
                if(!d.Liquids.Any(l=>l?.Id==c.LiquidId)||!Number(c.Capacity,.000001,1000000)||!Number(c.InitialVolume,0,c.Capacity)||!Number(c.X,-100000,100000)||!Number(c.Y,-100000,100000)||!Number(c.Width,.01,100000)||!Number(c.Height,.01,100000)||!Enum.IsDefined(typeof(LiquidOverflow),c.Overflow))errors.Add("Liquids: invalid capacity/volume/region/liquid/overflow.");
                if(c.OwnerId!=null&&entities.TryGetValue(c.OwnerId,out var e))
                {if(Math.Abs(InteractionMath.DeltaAngle(e.Rotation,0))>.001||e.Interactions.Rotation!=null||(e.Physics!=null&&e.Physics.Mode!=PhysicsBodyMode.Static&&!e.Physics.FreezeRotation))errors.Add("Liquids: container must remain upright; disable rotation and constrain native rotation.");
                 foreach(var t in level.SnapTargets)if(t!=null&&(t.Id==e.InitialSnapTargetId||e.Interactions.Snap?.TargetIds.Contains(t.Id)==true)&&t.Rotation.HasValue&&Math.Abs(InteractionMath.DeltaAngle(t.Rotation.Value,0))>.001)errors.Add("Liquids: tilted container snap target is unsupported.");}
                if(c.Overflow==LiquidOverflow.Route){if(c.OverflowConnectionId==null||!connections.TryGetValue(c.OverflowConnectionId,out var route)||route.Mode!=LiquidFlowMode.Overflow||route.SourceId!=c.Id)errors.Add("Liquids: overflow requires its own overflow-mode connection.");}
                else if(c.OverflowConnectionId!=null)errors.Add("Liquids: only Route may reference an overflow connection.");
            }
            foreach(var s in d.Sources){if(s==null){errors.Add("Liquid source missing.");continue;}Id(s.Id);Owner(s.OwnerId);Container(s.TargetId);if(!d.Liquids.Any(l=>l?.Id==s.LiquidId)||!Number(s.Rate,0,100000)||!Number(s.Supply,0,1000000)||(s.Infinite&&s.Supply!=0))errors.Add("Liquids: invalid source rate/supply/liquid; explicitly infinite sources require supply zero.");if(containers.TryGetValue(s.TargetId??"",out var target)&&target.LiquidId!=s.LiquidId)errors.Add("Liquids: mixed source liquid is unsupported.");}
            foreach(var v in d.Valves){if(v==null){errors.Add("Liquid valve missing.");continue;}Id(v.Id);Owner(v.OwnerId);if(!Number(v.Opening,0,1)||!Number(v.MaximumRate,0,100000))errors.Add("Liquids: invalid valve opening/rate.");}
            foreach(var c in d.Connections){if(c==null){errors.Add("Liquid connection missing.");continue;}Id(c.Id);Container(c.SourceId);Container(c.DestinationId);if(c.SourceId==c.DestinationId||!Number(c.Rate,0,100000)||!Enum.IsDefined(typeof(LiquidFlowMode),c.Mode)||(c.ValveId!=null&&!d.Valves.Any(v=>v?.Id==c.ValveId)))errors.Add("Liquids: invalid connection mode/rate/valve or self loop.");if(containers.TryGetValue(c.SourceId??"",out var a)&&containers.TryGetValue(c.DestinationId??"",out var b)&&a.LiquidId!=b.LiquidId)errors.Add("Liquids: mixed connections are unsupported.");if(c.Mode==LiquidFlowMode.Overflow&&!d.Containers.Any(x=>x?.OverflowConnectionId==c.Id))errors.Add("Liquids: unused overflow route.");}
            if(d.Connections.Where(c=>c?.ValveId!=null).GroupBy(c=>c.ValveId).Any(g=>g.Count()>1))errors.Add("Liquids: each valve controls one connection; use separate valves for branches.");
            foreach(var dr in d.Drains){if(dr==null){errors.Add("Liquid drain missing.");continue;}Id(dr.Id);Owner(dr.OwnerId);Container(dr.SourceId);if(dr.DestinationId!=null)Container(dr.DestinationId);if(dr.SourceId==dr.DestinationId||!Number(dr.Rate,0,100000))errors.Add("Liquids: invalid drain rate/self destination.");}
            foreach(var c in d.Containers){if(c==null)continue;var seen=new HashSet<string>();var at=c;while(at?.Overflow==LiquidOverflow.Route){if(!seen.Add(at.Id)){errors.Add("Liquids: cyclic overflow routes are unsupported; use bounded ordinary connections for cycles.");break;}if(at.OverflowConnectionId==null||!connections.TryGetValue(at.OverflowConnectionId,out var route)||!containers.TryGetValue(route.DestinationId??"",out at))break;}}
            LiquidResponseDefinition Body(string id){if(id==null||!entities.TryGetValue(id,out var e)||e.Physics==null)return null;return e.Physics.LiquidResponse??level.PhysicalMaterials.FirstOrDefault(m=>m?.Id==e.Physics.MaterialId)?.LiquidResponse;}
            var bodyCount=0;foreach(var m in level.PhysicalMaterials)if(m!=null)Response(m.LiquidResponse);foreach(var e in level.Entities)if(e?.Physics!=null){Response(e.Physics.LiquidResponse);if(Body(e.Id)?.Enabled==true)bodyCount++;}if(bodyCount>64)errors.Add("Liquids: at most 64 buoyancy participants.");
            foreach(var receiver in d.Receivers){if(receiver==null){errors.Add("Liquid receiver missing.");continue;}Id(receiver.Id);if(!Enum.IsDefined(typeof(LiquidReceiverKind),receiver.Kind)||!Enum.IsDefined(typeof(ComparisonOperator),receiver.Comparison)||!Number(receiver.Threshold,0,1000000)||!Number(receiver.Tolerance,0,1))errors.Add("Liquids: invalid receiver threshold/comparison.");if(receiver.Kind==LiquidReceiverKind.Flow){if(!connections.ContainsKey(receiver.TargetId??""))errors.Add("Liquids: unknown receiver flow.");}else{Container(receiver.TargetId);if((receiver.Kind==LiquidReceiverKind.FillRatio||receiver.Kind==LiquidReceiverKind.Submerged)&&receiver.Threshold>1)errors.Add("Liquids: ratio threshold exceeds one.");if(receiver.Kind==LiquidReceiverKind.Submerged&&Body(receiver.EntityId)?.Enabled!=true)errors.Add("Liquids: submerged receiver requires a physical opted-in body.");}}
            void Condition(ConditionDefinition c,int depth=0)
            {if(c==null||depth>16)return;if(c.Kind>=ConditionKind.LiquidVolume&&c.Kind<=ConditionKind.LiquidSubmerged)
             {var valid=c.Kind==ConditionKind.LiquidSourceEnabled||c.Kind==ConditionKind.LiquidSupply?d.Sources.Any(s=>s?.Id==c.ReferenceId):c.Kind==ConditionKind.LiquidValveOpen?d.Valves.Any(v=>v?.Id==c.ReferenceId):c.Kind==ConditionKind.LiquidFlowActive?connections.ContainsKey(c.ReferenceId??""):containers.ContainsKey(c.ReferenceId??"");if(!valid)errors.Add("Liquids: invalid condition reference.");if(c.Kind==ConditionKind.BodyInsideLiquid||c.Kind==ConditionKind.LiquidSubmerged){if(Body(c.EntityId)?.Enabled!=true)errors.Add("Liquids: body query requires opted-in physics body.");}if(c.Number<0||((c.Kind==ConditionKind.LiquidFillRatio||c.Kind==ConditionKind.LiquidSubmerged)&&c.Number>1))errors.Add("Liquids: invalid condition threshold.");}foreach(var child in c.Children)Condition(child,depth+1);}
            foreach(var rule in level.Rules){if(rule==null)continue;if(!ValidTrigger(level,rule.Trigger)&&rule.Trigger!=null&&(IsEvent(rule.Trigger.Kind)||rule.Trigger.LiquidTargetId!=null))errors.Add("Liquids: invalid trigger reference/type.");Condition(rule.Condition);foreach(var a in rule.Actions)if(a!=null&&IsAction(a.Kind)&&!ValidAction(level,a))errors.Add("Liquids: invalid action reference/value/mode.");}
            foreach(var seq in level.Sequences)if(seq!=null)foreach(var t in seq.Steps)if(t!=null&&(IsEvent(t.Kind)||t.LiquidTargetId!=null)&&!ValidTrigger(level,t))errors.Add("Liquids: invalid sequence trigger.");
            return errors;
        }
        public static IEnumerable<string> Warnings(LevelDefinition level)
        {var edges=level.Liquids.Connections.Where(c=>c!=null&&c.Mode!=LiquidFlowMode.Overflow).ToArray();foreach(var e in edges)if(edges.Any(x=>x.SourceId==e.DestinationId))yield return "Liquid connections can form chains/cycles; only snapshot-start volume and capacity are allocated each step, with stable ID priority.";}
    }
}
