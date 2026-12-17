using System;
namespace Naghsh.Engine
{
    public static class OpticalGeometry
    {
        public const double Epsilon=.001;
        public static OpticalVector Reflect(OpticalVector direction,OpticalVector normal)
        {var d=direction.Normalized;var n=normal.Normalized;return (d-n*(2*OpticalVector.Dot(d,n))).Normalized;}
        public static bool Segment(OpticalVector origin,OpticalVector direction,OpticalVector a,OpticalVector b,out double distance,out OpticalVector normal)
        {
            distance=0;normal=default;var edge=b-a;var denominator=OpticalVector.Cross(direction,edge);if(Math.Abs(denominator)<1e-10)return false;
            var offset=a-origin;var t=OpticalVector.Cross(offset,edge)/denominator;var u=OpticalVector.Cross(offset,direction)/denominator;
            if(t<Epsilon||u< -1e-9||u>1+1e-9)return false;distance=t;normal=new OpticalVector(-edge.Y,edge.X).Normalized;return true;
        }
        public static bool Circle(OpticalVector origin,OpticalVector direction,OpticalVector centre,double radius,out double distance,out OpticalVector normal)
        {
            distance=0;normal=default;var v=origin-centre;var b=OpticalVector.Dot(v,direction);var c=OpticalVector.Dot(v,v)-radius*radius;var discriminant=b*b-c;
            if(discriminant< -1e-9)return false;var root=Math.Sqrt(Math.Max(0,discriminant));var t=-b-root;if(t<Epsilon)t=-b+root;if(t<Epsilon)return false;
            distance=t;normal=(origin+direction*t-centre).Normalized;return true;
        }
        public static double DistanceToSegment(OpticalVector point,OpticalVector a,OpticalVector b)
        {var edge=b-a;var length=OpticalVector.Dot(edge,edge);var t=length<1e-12?0:Math.Max(0,Math.Min(1,OpticalVector.Dot(point-a,edge)/length));return (point-(a+edge*t)).Length;}
    }
    internal sealed class OpticalWorldSurface
    {
        public OpticalSurfaceDefinition Definition;public OpticalShape Shape;public OpticalVector Centre;public OpticalVector[] Local,World;public double Radius;public bool Active;public double Winding=1;public OpticalMaterialState Material;
        public bool Hit(OpticalVector origin,OpticalVector direction,out double distance,out OpticalVector normal)
        {
            if(Shape==OpticalShape.Circle)return OpticalGeometry.Circle(origin,direction,Centre,Radius,out distance,out normal);
            distance=double.MaxValue;normal=default;var hit=false;var edges=Shape==OpticalShape.Segment?1:World.Length;
            for(var i=0;i<edges;i++)if(OpticalGeometry.Segment(origin,direction,World[i],World[(i+1)%World.Length],out var t,out var n)&&t<distance-1e-9){distance=t;normal=Shape==OpticalShape.Segment?n:n*(Winding>0?-1:1);hit=true;}
            return hit;
        }
        public bool Contains(OpticalVector point)
        {
            if(Shape==OpticalShape.Segment)return false;
            if(Shape==OpticalShape.Circle)return (point-Centre).Length<Radius-OpticalGeometry.Epsilon;
            var inside=false;for(var i=0;i<World.Length;i++){var a=World[i];var b=World[(i+1)%World.Length];if(OpticalGeometry.DistanceToSegment(point,a,b)<=OpticalGeometry.Epsilon)return false;
                if((a.Y>point.Y)!=(b.Y>point.Y)&&point.X<(b.X-a.X)*(point.Y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;}return inside;
        }
    }
}
