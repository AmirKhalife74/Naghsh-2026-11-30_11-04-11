using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable]public sealed class AuthoredLiquidResponse
    {public bool enabled;public double displacedVolume=1,multiplier=1,resistance=1;public Vector2 size=new Vector2(40,40);public float maximumForce=100;public LiquidResponseDefinition Snapshot()=>new LiquidResponseDefinition(enabled,displacedVolume,size.x,size.y,multiplier,resistance,maximumForce);}
    [Serializable]public sealed class AuthoredLiquid
    {public string id="water";public Vector3 rgb=new Vector3(.15f,.55f,1);public double density=1,flowMultiplier=1;public LiquidDefinition Snapshot()=>new LiquidDefinition(id,new OpticalColor(rgb.x,rgb.y,rgb.z),density,flowMultiplier);}
    [Serializable]public sealed class AuthoredLiquidContainer
    {public string id,liquidId="water",ownerId,overflowConnectionId;public double capacity=10,initialVolume;public Vector2 position;public Vector2 size=new Vector2(120,180);public LiquidOverflow overflow;
     public LiquidContainerDefinition Snapshot()=>new LiquidContainerDefinition(id,capacity,initialVolume,liquidId,position.x,position.y,size.x,size.y,AuthoredOptics.Optional(ownerId),overflow,AuthoredOptics.Optional(overflowConnectionId));}
    [Serializable]public sealed class AuthoredLiquidSource
    {public string id,targetId,liquidId="water",ownerId;public bool enabled=true,infinite;public double rate=1,supply=10;public LiquidSourceDefinition Snapshot()=>new LiquidSourceDefinition(id,targetId,rate,supply,infinite,enabled,liquidId,AuthoredOptics.Optional(ownerId));}
    [Serializable]public sealed class AuthoredLiquidDrain
    {public string id,sourceId,destinationId,ownerId;public bool enabled=true;public double rate=1;public LiquidDrainDefinition Snapshot()=>new LiquidDrainDefinition(id,sourceId,rate,enabled,AuthoredOptics.Optional(destinationId),AuthoredOptics.Optional(ownerId));}
    [Serializable]public sealed class AuthoredLiquidConnection
    {public string id,sourceId,destinationId,valveId;public bool enabled=true;public double rate=1;public LiquidFlowMode mode;public LiquidConnectionDefinition Snapshot()=>new LiquidConnectionDefinition(id,sourceId,destinationId,rate,enabled,AuthoredOptics.Optional(valveId),mode);}
    [Serializable]public sealed class AuthoredLiquidValve
    {public string id,ownerId;public double opening=1,maximumRate=100;public ValveDefinition Snapshot()=>new ValveDefinition(id,opening,maximumRate,AuthoredOptics.Optional(ownerId));}
    [Serializable]public sealed class AuthoredLiquidReceiver
    {public string id,targetId,entityId;public LiquidReceiverKind kind;public double threshold,tolerance=.000001;public ComparisonOperator comparison=ComparisonOperator.GreaterOrEqual;public LiquidReceiverDefinition Snapshot()=>new LiquidReceiverDefinition(id,kind,targetId,threshold,comparison,tolerance,AuthoredOptics.Optional(entityId));}
    [Serializable]public sealed class AuthoredLiquids
    {
        public List<AuthoredLiquid> liquids=new List<AuthoredLiquid>();public List<AuthoredLiquidContainer> containers=new List<AuthoredLiquidContainer>();public List<AuthoredLiquidSource> sources=new List<AuthoredLiquidSource>();public List<AuthoredLiquidDrain> drains=new List<AuthoredLiquidDrain>();public List<AuthoredLiquidConnection> connections=new List<AuthoredLiquidConnection>();public List<AuthoredLiquidValve> valves=new List<AuthoredLiquidValve>();public List<AuthoredLiquidReceiver> receivers=new List<AuthoredLiquidReceiver>();
        public LiquidSystemDefinition Snapshot()=>new LiquidSystemDefinition((liquids??new List<AuthoredLiquid>()).Select(x=>x?.Snapshot()),(containers??new List<AuthoredLiquidContainer>()).Select(x=>x?.Snapshot()),(sources??new List<AuthoredLiquidSource>()).Select(x=>x?.Snapshot()),(drains??new List<AuthoredLiquidDrain>()).Select(x=>x?.Snapshot()),(connections??new List<AuthoredLiquidConnection>()).Select(x=>x?.Snapshot()),(valves??new List<AuthoredLiquidValve>()).Select(x=>x?.Snapshot()),(receivers??new List<AuthoredLiquidReceiver>()).Select(x=>x?.Snapshot()));
    }
}
