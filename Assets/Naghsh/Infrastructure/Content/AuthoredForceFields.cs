using System;
using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable] public sealed class AuthoredMagnetism
    {
        public MagneticPolarity polarity;public float strength=1,range=300;public bool allowPolarityChange;
        public MagneticResponseDefinition Snapshot()=>new MagneticResponseDefinition(polarity,strength,range,allowPolarityChange);
    }
    [Serializable] public sealed class AuthoredForceField
    {
        public string id;public bool enabled=true;public ForceFieldKind kind;public ForceRegion region;
        public Vector2 position;public Vector2 direction=Vector2.right;public float strength=1,range=300;public Vector2 size=new Vector2(600,600);
        public string ownerId;public List<string> entityIds=new List<string>(),categories=new List<string>(),materialIds=new List<string>();
        public ForceFalloff falloff;public float maximumForce=100,gustAmplitude,gustPeriod=2;public MagneticPolarity pole=MagneticPolarity.North;
        public ForceFieldDefinition Snapshot()=>new ForceFieldDefinition(id,kind,enabled,position.x,position.y,direction.x,direction.y,strength,range,region,size.x,size.y,
            string.IsNullOrEmpty(ownerId)?null:ownerId,entityIds,categories,materialIds,falloff,maximumForce,gustAmplitude,gustPeriod,pole);
    }
}
