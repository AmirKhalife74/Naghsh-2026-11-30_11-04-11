using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace Naghsh.Editor
{
    // One-time authoring tool. The installed player only needs the level and UI prefabs.
    public static class NightGarden
    {
        const string Art="Assets/Naghsh/Art/Garden/";
        const string Content="Assets/Naghsh/Content/";
        const string Prefabs=Content+"Prefabs/Garden/";
        const string LevelPath=Content+"Levels/garden-night.asset";
        static readonly Color Gold=new Color(.97f,.74f,.38f);
        static readonly Color Indigo=new Color(.025f,.055f,.1f);
        static readonly Vector3[] Light={new(1,.04f,.05f),new(.04f,1,.05f),new(.04f,.04f,1)};
        static readonly Color[] Glass={new(1,.24f,.21f),new(.16f,1,.44f),new(.22f,.55f,1)};
        static readonly Color[] Petals={new(1,.53f,.93f),new(.31f,1,1),new(1,.91f,.35f),new(1,1,1)};
        static readonly int[] Mixtures={5,6,3,7};

        [Serializable] sealed class Data
        {
            public string levelId="garden-night", displayName="The Garden After Dusk";
            public bool requireAnswerReveal=true,answerOrdered=true;
            public List<AuthoredSymbol> symbols=new();
            public List<string> answerSymbolIds=new(){"eye","flower","moon","seed"};
            public List<AuthoredHint> hints=new();
            public List<AuthoredEntity> entities=new();
            public AuthoredOptics optics=new();
            public List<AuthoredRule> rules=new();

            static void Layer(Transform parent,string name,string sprite,Color color,Vector2 size)
            {
                var child=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                var rect=(RectTransform)child.transform;
                rect.SetParent(parent,false);
                rect.anchoredPosition=new Vector2(0,-6);
                rect.sizeDelta=size;
                var layer=child.GetComponent<Image>();
                layer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
                layer.color=color;
                layer.raycastTarget=false;
            }

            public AuthoredEntity Place(string id,string art,float x,float y,float w,float h,Color tint,bool shown=true)
            {
                var go=new GameObject(id,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                var image=go.GetComponent<Image>();
                image.raycastTarget=false;
                image.color=tint;
                if(art!=null)
                {
                    var path=art.StartsWith("mark-")?"Assets/Naghsh/Art/Press/"+art.Substring(5)+".png":Art+art+".png";
                    image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if(!image.sprite)throw new InvalidOperationException(path);
                }
                if(art=="Lantern")
                {
                    Layer(go.transform,"Coloured glass","Glass",tint,new Vector2(76,68));
                    Layer(go.transform,"Radiance","Halo",new Color(tint.r,tint.g,tint.b,.47f),new Vector2(178,171));
                    image.color=Color.white;
                }
                var entity=new AuthoredEntity{id=id,assetId="garden-"+id,position=new Vector2(x,y),
                    size=new Vector2(w,h),initiallyVisible=shown,
                    prefab=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+id+".prefab")};
                UnityEngine.Object.DestroyImmediate(go);
                entities.Add(entity);
                return entity;
            }
        }

        static void Paint(string id,int w,int h,Func<float,float,Color> pixel)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var buffer=new Color32[w*h];
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)buffer[y*w+x]=pixel((2*x+1f)/w-1,(2*y+1f)/h-1);
            t.SetPixels32(buffer);
            File.WriteAllBytes(Art+id+".png",t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static void Decorate()
        {
            Directory.CreateDirectory(Prefabs);
            Paint("Halo",384,384,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y);
                return new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-r),2.6f));
            });
            Paint("Glass",192,192,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y);
                float edge=Mathf.SmoothStep(0,1,(1-r)*6);
                return new Color(1,1,1,edge*(.47f+.25f*r));
            });
            Paint("Fireflies",1024,1024,(x,y)=>{
                float px=x*10, py=y*12;
                float seed=Mathf.Sin(Mathf.Floor(px)*97+Mathf.Floor(py)*19)*459.1f;
                if(Mathf.Repeat(seed,1)>.25f)return Color.clear;
                float dx=Mathf.Repeat(px,1)-.2f-.6f*Mathf.Repeat(seed*23,1);
                float dy=Mathf.Repeat(py,1)-.2f-.6f*Mathf.Repeat(seed*35,1);
                float dist=Mathf.Sqrt(dx*dx+dy*dy);
                return new Color(1,.85f,.48f,Mathf.Clamp01(1-dist*26)+.45f*Mathf.Exp(-dist*16));
            });
            Paint("Frame",1024,144,(x,y)=>{
                float u=Mathf.Abs(y);
                float a=Mathf.Abs(Mathf.Repeat(x*13,2)-1);
                float b=Mathf.Abs(Mathf.Repeat(x*13+1,2)-1);
                if(u>.90f||Mathf.Abs(u-.82f)<.035f)return Gold*.75f;
                if(Mathf.Abs(u+.8f*a-.72f)<.038f || Mathf.Abs(u+.8f*b-.72f)<.038f)
                    return new Color(.37f,.29f,.19f);
                return Color.Lerp(Indigo,new Color(.05f,.24f,.27f),u*.42f);
            });
            Paint("Chain",48,1200,(x,y)=>{
                float u=Mathf.Abs(x),v=Mathf.Abs(y);
                float oval=Mathf.Sqrt(x*x*22+Mathf.Pow(Mathf.Repeat(y*21,1)*2-1,2));
                if(v>.95f&&u+Mathf.Abs(v-.974f)*28<.68f)return Gold;
                if(oval>.62f&&oval<1.04f)return Color.Lerp(Gold,Indigo,.42f+x);
                return u<.054f ? Gold : Color.clear;
            });
            Paint("Setting",280,280,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(y,x);
                if(r>.86f+.09f*Mathf.Cos(12*a))return Color.clear;
                if(r>.83f || Mathf.Abs(r-.76f)<.024f)return Color.Lerp(Gold,Indigo,.24f+.21f*Mathf.Sin(12*a));
                return Color.Lerp(Indigo,new Color(.05f,.37f,.39f),r*r);
            });
            Paint("Diamond",64,64,(x,y)=>{
                float m=Mathf.Abs(x)+Mathf.Abs(y);
                return m>1?Color.clear:m>.71f?Gold:Color.Lerp(Color.white,Color.gray,.36f+x*.6f);
            });
            AssetDatabase.Refresh();
            foreach(var file in Directory.GetFiles(Art,"*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.maxTextureSize=file.EndsWith("Garden.png")||file.EndsWith("Chain.png")?2048:512;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=false;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        static AuthoredAction Show(string id)=>new(){kind=ActionKind.RevealEntity,entityId=id};

        static Data Compose()
        {
            var p=new Data();
            foreach(string id in new[]{"sun","seed","rain","flower","moon","eye"})
                p.symbols.Add(new AuthoredSymbol{id=id,displayText=id});
            p.hints.Add(new AuthoredHint{id="chain",text="The chains run past the flowers. Can the lights follow them?"});
            p.hints.Add(new AuthoredHint{id="colour",text="A flower remembers the light that matches its petals."});
            p.hints.Add(new AuthoredHint{id="gems",text="Gold inlays show which chains to use, in order from the left."});
            p.Place("night",null,0,0,720,1300,Indigo);
            p.Place("upper-border","Frame",0,434,700,96,Color.white);
            p.Place("lower-border","Frame",0,-434,700,96,Color.white);
            p.Place("court","Garden",0,0,700,780,Color.white);
            for(int i=0;i<3;i++)
            {
                int x=-216+i*132;
                int y=new[]{-109,120,0}[i];
                p.Place("chain"+i,"Chain",x,0,26,526,Color.white);
                var lamp=p.Place("lamp"+i,"Lantern",x,y,124,148,Glass[i]);
                lamp.interactions.drag=new AuthoredDrag{enabled=true,bounded=true,axis=MovementAxis.Vertical,
                    minimum=new Vector2(x,-188),maximum=new Vector2(x,188),startThreshold=5};
                p.optics.sources.Add(new AuthoredOpticalSource{id="ray"+i,ownerId=lamp.id,kind=OpticalSourceKind.Beam,
                    position=new Vector2(0,-6),rgb=Light[i],range=210-x});
            }

            var finish=new AuthoredRule{id="reflection",trigger=new AuthoredTrigger{kind=PuzzleEventKind.EntityVisibilityChanged}};
            finish.conditions.Add(new AuthoredConditionNode{kind=ConditionKind.All,children=new(){1,2,3,4}});
            for(int i=0;i<4;i++)
            {
                int y=165-110*i, x=210;
                string bloom="bloom"+i, bud="bud"+i,receiver="cup"+i;
                var tint=Petals[i];
                p.Place("halo"+i,"Halo",x,y,218,218,tint,false);
                p.Place("rim"+i,"Setting",x,y,102,102,Color.white);
                p.Place(bud,"Flower",x,y,72,72,tint);
                p.Place(bloom,"Flower",x,y,108,108,tint,false);
                Vector3 mix=Vector3.zero;
                for(int j=0;j<3;j++)
                {
                    bool required=(Mixtures[i]&(1<<j))!=0;
                    if(required)mix+=Light[j];
                    p.Place("jewel"+i+j,"Diamond",x-103+j*18,y+21,13,19,
                        required?Gold:new Color(.24f,.31f,.36f));
                }
                p.optics.receivers.Add(new AuthoredLightReceiver{id=receiver,position=new Vector2(x,y),
                    radius=33,minimumIntensity=.5f,expectColor=true,expectedColor=mix/Mathf.Max(mix.x,mix.y,mix.z),
                    colorTolerance=.055f,duration=.55});
                int slot=-171+114*i;
                p.Place("reflection"+i,"Halo",slot,-295,148,148,tint,false);
                p.Place("pool"+i,"Setting",slot,-295,92,92,Color.white);
                p.Place("spark"+i,"Diamond",slot,-295,20,26,tint,false);
                p.Place("seal"+i,"mark-"+p.answerSymbolIds[i],slot,-295,58,58,new Color(1,.88f,.54f),false);
                var light=new AuthoredRule{id="open"+i,trigger=new AuthoredTrigger{kind=PuzzleEventKind.LightReceiverActivated,receiverId=receiver}};
                light.actions.Add(new AuthoredAction{kind=ActionKind.HideEntity,entityId=bud});
                light.actions.Add(Show("halo"+i));
                light.actions.Add(Show("reflection"+i));
                light.actions.Add(Show("spark"+i));
                light.actions.Add(Show(bloom));
                light.actions.Add(new AuthoredAction{kind=ActionKind.RequestSound,text="glass"+i});
                p.rules.Add(light);
                finish.conditions.Add(new AuthoredConditionNode{kind=ConditionKind.Visible,entityId=bloom});
                finish.actions.Add(new AuthoredAction{kind=ActionKind.HideEntity,entityId="spark"+i});
                finish.actions.Add(Show("seal"+i));
                finish.actions.Add(new AuthoredAction{kind=ActionKind.RevealSymbol,referenceId=p.answerSymbolIds[i]});
            }
            p.Place("motes","Fireflies",0,4,595,575,Color.white,false);
            finish.actions.Add(Show("motes"));
            p.rules.Add(finish);
            return p;
        }

        public static void Bake()
        {
            Decorate();
            var asset=AssetDatabase.LoadAssetAtPath<LevelAsset>(LevelPath);
            bool create=!asset;
            if(create)asset=ScriptableObject.CreateInstance<LevelAsset>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(Compose()),asset);
            asset.CreateDefinition();
            if(create)AssetDatabase.CreateAsset(asset,LevelPath);
            EditorUtility.SetDirty(asset);
            var catalog=AssetDatabase.LoadAssetAtPath<ProductionCatalogAsset>(Content+"ProductionCatalog.asset");
            if(!catalog.Contains(asset))
            {
                if(catalog.Count!=1 || catalog.LevelAt(0).CreateDefinition().Id!="press-cloth")
                    throw new InvalidOperationException("Unexpected production catalog");
                catalog.SetLevels(new[]{catalog.LevelAt(0),asset});
                EditorUtility.SetDirty(catalog);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Night garden validated and saved");
        }
    }
}
