using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable]public sealed class AuthoredOptics
    {
        public List<AuthoredOpticalSource> sources=new List<AuthoredOpticalSource>();public List<AuthoredOpticalSurface> surfaces=new List<AuthoredOpticalSurface>();
        public List<OpticalMaterialAsset> materials=new List<OpticalMaterialAsset>();public List<AuthoredLightReceiver> receivers=new List<AuthoredLightReceiver>();public List<AuthoredShadowReceiver> shadows=new List<AuthoredShadowReceiver>();
        public int maximumReflections=4,maximumRays=2048,maximumSegments=8192;public float maximumDistance=10000,minimumIntensity=.001f;
        public OpticalDefinition Snapshot()=>new OpticalDefinition((sources??new List<AuthoredOpticalSource>()).Select(s=>s?.Snapshot()),(surfaces??new List<AuthoredOpticalSurface>()).Select(s=>s?.Snapshot()),(materials??new List<OpticalMaterialAsset>()).Select(m=>m==null?null:m.Snapshot()),(receivers??new List<AuthoredLightReceiver>()).Select(r=>r?.Snapshot()),(shadows??new List<AuthoredShadowReceiver>()).Select(s=>s?.Snapshot()),maximumReflections,maximumRays,maximumSegments,maximumDistance,minimumIntensity);
        internal static string Optional(string s)=>string.IsNullOrEmpty(s)?null:s;
        internal static OpticalColor RGB(Vector3 c)=>new OpticalColor(c.x,c.y,c.z);
    }
    [Serializable]public sealed class AuthoredOpticalSource
    {
        public string id,ownerId;public OpticalSourceKind kind;public bool enabled=true;public Vector2 position;public float angle,intensity=1,range=1000,coneAngle=60;public Vector3 rgb=Vector3.one;public uint visibilityMask=uint.MaxValue;
        public OpticalSourceDefinition Snapshot()=>new OpticalSourceDefinition(id,kind,enabled,position.x,position.y,angle,intensity,AuthoredOptics.RGB(rgb),range,coneAngle,AuthoredOptics.Optional(ownerId),visibilityMask);
    }
    [Serializable]public sealed class AuthoredOpticalSurface
    {
        public string id,materialId,ownerId,reuseColliderId;public OpticalShape shape;public bool enabled=true,castsShadow=true;public Vector2 position;public float angle,width=100,height=100,radius=50;public int layer;public List<Vector2> points=new List<Vector2>();
        public OpticalSurfaceDefinition Snapshot()=>new OpticalSurfaceDefinition(id,materialId,shape,position.x,position.y,angle,width,height,radius,(points??new List<Vector2>()).Select(p=>new OpticalVector(p.x,p.y)),AuthoredOptics.Optional(ownerId),enabled,layer,castsShadow,AuthoredOptics.Optional(reuseColliderId));
    }
    [Serializable]public sealed class AuthoredLightReceiver
    {
        public string id,ownerId;public Vector2 position;public float radius=18,minimumIntensity=.1f,colorTolerance=.1f,hysteresis=.01f;public bool expectColor;public Vector3 expectedColor=Vector3.one;public double duration;public List<string> sourceIds=new List<string>();
        public LightReceiverDefinition Snapshot()=>new LightReceiverDefinition(id,position.x,position.y,radius,minimumIntensity,expectColor?AuthoredOptics.RGB(expectedColor):(OpticalColor?)null,colorTolerance,hysteresis,duration,AuthoredOptics.Optional(ownerId),sourceIds);
    }
    [Serializable]public sealed class AuthoredShadowSample
    {public Vector2 position;public bool mustBeShadowed=true;public ShadowSample Snapshot()=>new ShadowSample(position.x,position.y,mustBeShadowed);}
    [Serializable]public sealed class AuthoredShadowReceiver
    {
        public string id,ownerId;public Vector2 position;public float coverageThreshold=1,minimumLight=.1f,hysteresis=.02f;public List<AuthoredShadowSample> samples=new List<AuthoredShadowSample>();public List<string> sourceIds=new List<string>();
        public ShadowReceiverDefinition Snapshot()=>new ShadowReceiverDefinition(id,(samples??new List<AuthoredShadowSample>()).Select(s=>s?.Snapshot()??throw new ArgumentException("Null optical shadow sample.")),position.x,position.y,coverageThreshold,minimumLight,hysteresis,AuthoredOptics.Optional(ownerId),sourceIds);
    }
}
