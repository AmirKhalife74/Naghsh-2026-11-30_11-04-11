using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Editor
{
    // Bakes the small reliefs and print layers once. No runtime textures or per-frame drawing.
    internal static class PressArt
    {
        const string Root = "Assets/Naghsh/Art/Press/";
        const string Prefabs = "Assets/Naghsh/Content/Prefabs/Press/";
        static readonly Color Ink = new Color(.035f,.15f,.21f);
        static readonly Color Brass = new Color(.92f,.65f,.29f);
        static readonly Color Cyan = new Color(.14f,.86f,.83f);

        static void Paint(string name, int w, int h, Func<int,int,Color> color)
        {
            var t = new Texture2D(w,h,TextureFormat.RGBA32,false);
            var pixels = new Color32[w*h];
            for (int y=0;y<h;y++)
                for (int x=0;x<w;x++) pixels[y*w+x]=color(x,y);
            t.SetPixels32(pixels);
            File.WriteAllBytes(Root+name+".png",t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static bool Mark(string name,float x,float y)
        {
            var r = Mathf.Sqrt(x*x+y*y);
            var a = Mathf.Atan2(y,x);
            switch (name)
            {
                case "moon": return r<.86f && (x-.38f)*(x-.38f)+(y-.21f)*(y-.21f)>.68f*.68f;
                case "rain": return (y<-.24f ? x*x+(y+.24f)*(y+.24f)<.34f : Mathf.Abs(x)<(.94f-y)*.5f)
                        && x*x+(y+.27f)*(y+.27f)>.04f;
                case "sun": return r<.63f+.24f*Mathf.Cos(8*a) && r>.22f;
                case "eye": return (x*x+2.7f*y*y+.6f*Mathf.Abs(y)<.86f && x*x+3*y*y>=.52f) || r<.22f;
                case "seed": return Mathf.Abs(x)+.74f*Mathf.Abs(y)<.69f && Mathf.Abs(x)+.74f*Mathf.Abs(y)>.34f;
                default: return r<.6f+.22f*Mathf.Cos(5*a-Mathf.PI/2) && r>.14f;
            }
        }

        public static void Bake(string[] marks)
        {
            Directory.CreateDirectory(Prefabs);
            var t=new Texture2D(2,2);
            t.LoadImage(File.ReadAllBytes(Root+"Peacock.png"));
            int side=Math.Min(t.width,t.height)/3;
            for(int i=0;i<9;i++)
            {
                var pixels=t.GetPixels(i%3*side,(2-i/3)*side,side,side);
                Paint("block"+i,side,side,(x,y)=>{
                    var c=pixels[y*side+x];
                    if(x<3||y>=side-3) return Color.Lerp(c,Brass,.54f);
                    if(y<5||x>=side-5) return Color.Lerp(c,Color.black,.72f);
                    return c;
                });
            }
            UnityEngine.Object.DestroyImmediate(t);
            var rng=new System.Random(141);
            float Noise() => (float)rng.NextDouble()-.5f;
            Paint("mount",1100,1100,(x,y)=>{
                int d=Math.Min(Math.Min(x,y),1099-Math.Max(x,y));
                var c=d<4||d>19 ? Color.black : d<9||d>15 ? Brass : Ink;
                return Color.Lerp(c,Color.black,.18f+.21f*(x-y)/1100f+.2f*Noise());
            });
            Paint("register",400,400,(x,y)=>{
                float u=(x-200)/200f,v=(y-200)/200f,r=Mathf.Sqrt(u*u+v*v);
                float a=Mathf.Atan2(v,u);
                if (Mathf.Abs(r-.64f)<.018f||Mathf.Abs(r-.71f)<.012f) return Brass;
                if(Mathf.Abs(r-.54f)<.018f||Mathf.Abs(r-.32f-.12f*Mathf.Cos(8*a))<.021f) return Cyan;
                if(r<.62f)return new Color(.01f,.06f,.09f,.89f);
                return new Color(.15f,.9f,.83f,Mathf.Max(0,1-r)*1.5f);
            });
            Paint("linen",800,220,(x,y)=>{
                int d=Math.Min(y,219-y);
                if(d<3+Noise()*5 || Math.Min(x,799-x)<8+Noise()*15)return Color.clear;
                var c=d<10 || d>25&&d<29 ? Ink :
                    d<23&&Math.Abs(x%24-12)+Math.Abs(d-16)<6 ? new Color(.63f,.18f,.08f) :
                    new Color(.97f,.84f,.63f);
                float f=.94f+.09f*Noise()+.034f*Mathf.Sin(x*1.6f)+.04f*Mathf.Cos(y*2f)+.04f*Mathf.Cos(.025f*x);
                return new Color(c.r*f,c.g*f,c.b*f);
            });
            foreach(var id in marks)
                Paint(id,192,192,(x,y)=>Mark(id,(x-96)/96f,(y-96)/96f)?new Color(1,1,1,.95f+.1f*Noise()):Color.clear);
            AssetDatabase.Refresh();
        }

        public static Sprite SpriteFor(string name)
        {
            var path=Root+name+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;
            importer.maxTextureSize=name=="Burnisher"?512:2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static GameObject Prefab(string name,bool print)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            var image=go.GetComponent<Image>();
            image.sprite=SpriteFor(name);
            if(print) image.color=Ink;
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+name+".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
