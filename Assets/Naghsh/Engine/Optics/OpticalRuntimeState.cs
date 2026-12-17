using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
namespace Naghsh.Engine
{
    public sealed class OpticalSourceState
    {
        public bool Enabled { get; internal set; } public float Intensity { get; internal set; } public OpticalColor Color { get; internal set; } public float Angle { get; internal set; } public float Range { get; internal set; }
        internal OpticalSourceState(OpticalSourceDefinition d){Enabled=d.Enabled;Intensity=d.Intensity;Color=d.Color;Angle=d.Angle;Range=d.Range;}
    }
    public sealed class OpticalMaterialState
    {
        public OpticalMaterialKind Kind { get; } public OpticalColor Transmission { get; internal set; } public float Attenuation { get; internal set; } public float Reflectivity { get; internal set; } public bool TwoSided { get; }
        internal OpticalMaterialState(OpticalMaterialDefinition d){Kind=d.Kind;Transmission=d.Transmission;Attenuation=d.Attenuation;Reflectivity=d.Reflectivity;TwoSided=d.TwoSided;}
    }
    public sealed class LightReceiverState
    {
        public OpticalColor Energy { get; internal set; } public double Intensity=>Energy.Intensity;public OpticalColor Color=>Energy.Chromaticity;
        public bool Illuminated { get; internal set; } public bool ColorMatched { get; internal set; } public bool Activated { get; internal set; } public double Duration { get; internal set; }
        internal readonly double[] Contributions;public IReadOnlyList<double> SourceContributions { get; }
        internal LightReceiverState(int sourceCount){Contributions=new double[sourceCount];SourceContributions=Array.AsReadOnly(Contributions);}
    }
    public sealed class ShadowReceiverState
    {
        public double Coverage { get; internal set; } public bool ThresholdReached { get; internal set; } public bool PatternMatched { get; internal set; }
        internal readonly bool[] ShadowedValues;internal readonly double[] SampleIntensities;internal readonly double[,] BySource;
        public IReadOnlyList<bool> Shadowed { get; } public IReadOnlyList<double> Intensities { get; }
        internal ShadowReceiverState(int count,int sourceCount){ShadowedValues=new bool[count];SampleIntensities=new double[count];BySource=new double[count,sourceCount];Shadowed=Array.AsReadOnly(ShadowedValues);Intensities=Array.AsReadOnly(SampleIntensities);}
        public double IntensityFrom(int sample,int source)=>BySource[sample,source];
    }
    public readonly struct OpticalPathSegment
    {
        public string SourceId { get; } public OpticalVector Start { get; } public OpticalVector End { get; } public OpticalColor Energy { get; } public int Reflections { get; }
        public OpticalPathSegment(string source,OpticalVector start,OpticalVector end,OpticalColor energy,int reflections){SourceId=source;Start=start;End=end;Energy=energy;Reflections=reflections;}
    }
    public sealed class OpticalEvent:PuzzleEvent
    {
        public string SourceId { get; } public string ReceiverId { get; }
        public OpticalEvent(PuzzleEventKind kind,string level,string sourceId=null,string receiverId=null):base(kind,level){SourceId=sourceId;ReceiverId=receiverId;}
    }
}
namespace Naghsh.Engine
{
    public readonly struct OpticalBoundary
    {
        public string MaterialId { get; } public OpticalVector Start { get; } public OpticalVector End { get; }
        public OpticalBoundary(string material,OpticalVector start,OpticalVector end){MaterialId=material;Start=start;End=end;}
    }
}
