using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public enum ForceFieldKind { Wind, Directional, RadialAttraction, RadialRepulsion, Magnetic }
    public enum ForceRegion { Circle, Rectangle }
    public enum ForceFalloff { Constant, Linear, InverseSquare }
    public enum MagneticPolarity { None, Attractable, North, South }
    public sealed class MagneticResponseDefinition
    {
        public MagneticPolarity Polarity { get; } public float Strength { get; } public float Range { get; } public bool AllowPolarityChange { get; }
        public MagneticResponseDefinition(MagneticPolarity polarity=MagneticPolarity.None,float strength=1,float range=300,bool allowPolarityChange=false)
        { Polarity=polarity;Strength=strength;Range=range;AllowPolarityChange=allowPolarityChange; }
    }
    public sealed class ForceFieldDefinition
    {
        public string Id { get; } public bool Enabled { get; } public ForceFieldKind Kind { get; } public ForceRegion Region { get; }
        public float X { get; } public float Y { get; } public float DirectionX { get; } public float DirectionY { get; }
        public float Strength { get; } public float Range { get; } public float Width { get; } public float Height { get; }
        public string OwnerId { get; } public ForceFalloff Falloff { get; } public float MaximumForce { get; }
        public float GustAmplitude { get; } public float GustPeriod { get; } public MagneticPolarity Pole { get; }
        public ReadOnlyCollection<string> EntityIds { get; } public ReadOnlyCollection<string> Categories { get; } public ReadOnlyCollection<string> MaterialIds { get; }
        public ForceFieldDefinition(string id,ForceFieldKind kind=ForceFieldKind.Wind,bool enabled=true,float x=0,float y=0,float directionX=1,float directionY=0,
            float strength=1,float range=300,ForceRegion region=ForceRegion.Circle,float width=600,float height=600,string ownerId=null,
            IEnumerable<string> entityIds=null,IEnumerable<string> categories=null,IEnumerable<string> materialIds=null,ForceFalloff falloff=ForceFalloff.Constant,
            float maximumForce=100,float gustAmplitude=0,float gustPeriod=2,MagneticPolarity pole=MagneticPolarity.North)
        { Id=id;Kind=kind;Enabled=enabled;X=x;Y=y;DirectionX=directionX;DirectionY=directionY;Strength=strength;Range=range;Region=region;Width=width;Height=height;OwnerId=ownerId;
          EntityIds=Array.AsReadOnly((entityIds??Array.Empty<string>()).ToArray());Categories=Array.AsReadOnly((categories??Array.Empty<string>()).ToArray());MaterialIds=Array.AsReadOnly((materialIds??Array.Empty<string>()).ToArray());
          Falloff=falloff;MaximumForce=maximumForce;GustAmplitude=gustAmplitude;GustPeriod=gustPeriod;Pole=pole; }
    }
    public sealed class ForceFieldState
    {
        public bool Enabled { get; internal set; } public float X { get; internal set; } public float Y { get; internal set; }
        public float DirectionX { get; internal set; } public float DirectionY { get; internal set; } public float Strength { get; internal set; } public float Range { get; internal set; }
        internal ForceFieldState(ForceFieldDefinition d){Enabled=d.Enabled;X=d.X;Y=d.Y;DirectionX=d.DirectionX;DirectionY=d.DirectionY;Strength=d.Strength;Range=d.Range;}
    }
    public readonly struct EnvironmentalForce
    {
        public float X { get; } public float Y { get; }
        public EnvironmentalForce(float x,float y){X=x;Y=y;}
    }
    public static class ForceMath
    {
        public static float Falloff(ForceFalloff kind,float normalizedDistance)
        {var t=Math.Max(0,normalizedDistance);if(t>1)return 0;return kind==ForceFalloff.Linear?1-t:kind==ForceFalloff.InverseSquare?(float)Math.Min(1,.01/Math.Max(.01,t*t)):1;}
        public static EnvironmentalForce Clamp(double x,double y,float maximum)
        {var length=Math.Sqrt(x*x+y*y);if(length>maximum){x=x/length*maximum;y=y/length*maximum;}return new EnvironmentalForce((float)x,(float)y);}
        public static int MagneticSign(MagneticPolarity a,MagneticPolarity b)
        {if(a==MagneticPolarity.None||b==MagneticPolarity.None||(a==MagneticPolarity.Attractable&&b==MagneticPolarity.Attractable))return 0;
         return a==b?-1:1;}
    }
}
