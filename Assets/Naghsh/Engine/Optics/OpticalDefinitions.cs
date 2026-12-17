using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
namespace Naghsh.Engine
{
    public readonly struct OpticalVector
    {
        public double X { get; } public double Y { get; }
        public OpticalVector(double x,double y){X=x;Y=y;}
        public double Length=>Math.Sqrt(X*X+Y*Y);
        public OpticalVector Normalized=>Length<1e-12?default:new OpticalVector(X/Length,Y/Length);
        public static OpticalVector operator +(OpticalVector a,OpticalVector b)=>new OpticalVector(a.X+b.X,a.Y+b.Y);
        public static OpticalVector operator -(OpticalVector a,OpticalVector b)=>new OpticalVector(a.X-b.X,a.Y-b.Y);
        public static OpticalVector operator *(OpticalVector a,double f)=>new OpticalVector(a.X*f,a.Y*f);
        public static double Dot(OpticalVector a,OpticalVector b)=>a.X*b.X+a.Y*b.Y;
        public static double Cross(OpticalVector a,OpticalVector b)=>a.X*b.Y-a.Y*b.X;
        public static OpticalVector Direction(double angle)=>new OpticalVector(Math.Cos(angle*Math.PI/180),Math.Sin(angle*Math.PI/180));
        public OpticalVector Rotated(double angle){var d=Direction(angle);return new OpticalVector(X*d.X-Y*d.Y,X*d.Y+Y*d.X);}
    }
    // Linear gameplay RGB energy, independent of Unity Color / display gamma.
    public readonly struct OpticalColor
    {
        public double R { get; } public double G { get; } public double B { get; }
        public OpticalColor(double r,double g,double b){R=r;G=g;B=b;}
        public static OpticalColor White=>new OpticalColor(1,1,1);
        public double Intensity=>Math.Max(R,Math.Max(G,B));
        public OpticalColor Chromaticity=>Intensity<=1e-12?default:this*(1/Intensity);
        public static OpticalColor operator +(OpticalColor a,OpticalColor b)=>new OpticalColor(a.R+b.R,a.G+b.G,a.B+b.B);
        public static OpticalColor operator *(OpticalColor a,OpticalColor b)=>new OpticalColor(a.R*b.R,a.G*b.G,a.B*b.B);
        public static OpticalColor operator *(OpticalColor a,double k)=>new OpticalColor(a.R*k,a.G*k,a.B*k);
        public bool Matches(OpticalColor expected,double tolerance){var a=Chromaticity;var b=expected.Chromaticity;return Intensity>0&&Math.Max(Math.Abs(a.R-b.R),Math.Max(Math.Abs(a.G-b.G),Math.Abs(a.B-b.B)))<=tolerance;}
    }
    public enum OpticalSourceKind { Point, Directional, Cone, Beam }
    public enum OpticalShape { Segment, Box, Circle, Polygon }
    public enum OpticalMaterialKind { Opaque, Transmissive, Mirror }
    public sealed class OpticalMaterialDefinition
    {
        public string Id { get; } public OpticalMaterialKind Kind { get; } public OpticalColor Transmission { get; } public float Attenuation { get; } public float Reflectivity { get; } public bool TwoSided { get; }
        public OpticalMaterialDefinition(string id,OpticalMaterialKind kind=OpticalMaterialKind.Opaque,OpticalColor? transmission=null,float attenuation=1,float reflectivity=1,bool twoSided=true)
        {Id=id;Kind=kind;Transmission=transmission??OpticalColor.White;Attenuation=attenuation;Reflectivity=reflectivity;TwoSided=twoSided;}
    }
    public sealed class OpticalSourceDefinition
    {
        public string Id { get; } public OpticalSourceKind Kind { get; } public bool Enabled { get; } public OpticalVector Position { get; } public float Angle { get; }
        public float Intensity { get; } public OpticalColor Color { get; } public float Range { get; } public float ConeAngle { get; } public string OwnerId { get; } public uint VisibilityMask { get; }
        public OpticalSourceDefinition(string id,OpticalSourceKind kind=OpticalSourceKind.Point,bool enabled=true,float x=0,float y=0,float angle=0,float intensity=1,OpticalColor? color=null,float range=1000,float coneAngle=60,string ownerId=null,uint visibilityMask=uint.MaxValue)
        {Id=id;Kind=kind;Enabled=enabled;Position=new OpticalVector(x,y);Angle=angle;Intensity=intensity;Color=color??OpticalColor.White;Range=range;ConeAngle=coneAngle;OwnerId=ownerId;VisibilityMask=visibilityMask;}
    }
    public sealed class OpticalSurfaceDefinition
    {
        public string Id { get; } public string MaterialId { get; } public string OwnerId { get; } public bool Enabled { get; } public OpticalShape Shape { get; }
        public OpticalVector Position { get; } public float Angle { get; } public float Width { get; } public float Height { get; } public float Radius { get; } public int Layer { get; } public bool CastsShadow { get; }
        public ReadOnlyCollection<OpticalVector> Points { get; } public string ReuseColliderId { get; }
        public OpticalSurfaceDefinition(string id,string materialId,OpticalShape shape=OpticalShape.Segment,float x=0,float y=0,float angle=0,float width=100,float height=100,float radius=50,
            IEnumerable<OpticalVector> points=null,string ownerId=null,bool enabled=true,int layer=0,bool castsShadow=true,string reuseColliderId=null)
        {Id=id;MaterialId=materialId;Shape=shape;Position=new OpticalVector(x,y);Angle=angle;Width=width;Height=height;Radius=radius;Points=Array.AsReadOnly((points??Array.Empty<OpticalVector>()).ToArray());OwnerId=ownerId;Enabled=enabled;Layer=layer;CastsShadow=castsShadow;ReuseColliderId=reuseColliderId;}
    }
    public sealed class LightReceiverDefinition
    {
        public string Id { get; } public string OwnerId { get; } public OpticalVector Position { get; } public float Radius { get; } public float MinimumIntensity { get; }
        public OpticalColor? ExpectedColor { get; } public float ColorTolerance { get; } public float Hysteresis { get; } public double Duration { get; } public ReadOnlyCollection<string> SourceIds { get; }
        public LightReceiverDefinition(string id,float x=0,float y=0,float radius=15,float minimumIntensity=.1f,OpticalColor? expectedColor=null,float colorTolerance=.1f,float hysteresis=.01f,double duration=0,string ownerId=null,IEnumerable<string> sourceIds=null)
        {Id=id;Position=new OpticalVector(x,y);Radius=radius;MinimumIntensity=minimumIntensity;ExpectedColor=expectedColor;ColorTolerance=colorTolerance;Hysteresis=hysteresis;Duration=duration;OwnerId=ownerId;SourceIds=Array.AsReadOnly((sourceIds??Array.Empty<string>()).ToArray());}
    }
    public readonly struct ShadowSample
    {public OpticalVector Position { get; } public bool MustBeShadowed { get; } public ShadowSample(float x,float y,bool mustBeShadowed=true){Position=new OpticalVector(x,y);MustBeShadowed=mustBeShadowed;}}
    public sealed class ShadowReceiverDefinition
    {
        public string Id { get; } public string OwnerId { get; } public OpticalVector Position { get; } public ReadOnlyCollection<ShadowSample> Samples { get; } public ReadOnlyCollection<string> SourceIds { get; }
        public float CoverageThreshold { get; } public float MinimumLight { get; } public float Hysteresis { get; }
        public ShadowReceiverDefinition(string id,IEnumerable<ShadowSample> samples,float x=0,float y=0,float coverageThreshold=1,float minimumLight=.1f,float hysteresis=.02f,string ownerId=null,IEnumerable<string> sourceIds=null)
        {Id=id;Samples=Array.AsReadOnly((samples??Array.Empty<ShadowSample>()).ToArray());Position=new OpticalVector(x,y);CoverageThreshold=coverageThreshold;MinimumLight=minimumLight;Hysteresis=hysteresis;OwnerId=ownerId;SourceIds=Array.AsReadOnly((sourceIds??Array.Empty<string>()).ToArray());}
    }
    public sealed class OpticalDefinition
    {
        public ReadOnlyCollection<OpticalSourceDefinition> Sources { get; } public ReadOnlyCollection<OpticalSurfaceDefinition> Surfaces { get; } public ReadOnlyCollection<OpticalMaterialDefinition> Materials { get; }
        public ReadOnlyCollection<LightReceiverDefinition> Receivers { get; } public ReadOnlyCollection<ShadowReceiverDefinition> Shadows { get; }
        public int MaximumReflections { get; } public int MaximumRays { get; } public int MaximumSegments { get; } public float MaximumDistance { get; } public float MinimumIntensity { get; }
        public OpticalDefinition(IEnumerable<OpticalSourceDefinition> sources=null,IEnumerable<OpticalSurfaceDefinition> surfaces=null,IEnumerable<OpticalMaterialDefinition> materials=null,IEnumerable<LightReceiverDefinition> receivers=null,IEnumerable<ShadowReceiverDefinition> shadows=null,
            int maximumReflections=4,int maximumRays=2048,int maximumSegments=8192,float maximumDistance=10000,float minimumIntensity=.001f)
        {Sources=Array.AsReadOnly((sources??Array.Empty<OpticalSourceDefinition>()).ToArray());Surfaces=Array.AsReadOnly((surfaces??Array.Empty<OpticalSurfaceDefinition>()).ToArray());Materials=Array.AsReadOnly((materials??Array.Empty<OpticalMaterialDefinition>()).ToArray());Receivers=Array.AsReadOnly((receivers??Array.Empty<LightReceiverDefinition>()).ToArray());Shadows=Array.AsReadOnly((shadows??Array.Empty<ShadowReceiverDefinition>()).ToArray());MaximumReflections=maximumReflections;MaximumRays=maximumRays;MaximumSegments=maximumSegments;MaximumDistance=maximumDistance;MinimumIntensity=minimumIntensity;}
    }
}
