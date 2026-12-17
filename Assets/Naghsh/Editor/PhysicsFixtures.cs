using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace Naghsh.Editor
{
    public static class PhysicsFixtures
    {
        [Serializable]private sealed class Fixture
        {
            public string levelId,displayName;public int schemaVersion=1,contentRevision=1;
            public List<AuthoredEntity> entities=new List<AuthoredEntity>();public List<AuthoredSnapTarget> snapTargets=new List<AuthoredSnapTarget>();
            public List<AuthoredSymbol> symbols=new List<AuthoredSymbol>();public List<string> answerSymbolIds=new List<string>();
            public List<AuthoredRule> rules=new List<AuthoredRule>();public List<PhysicalMaterialAsset> physicalMaterials;
            public AuthoredPhysicsWorld physicsWorld=new AuthoredPhysicsWorld();
        }
        private static Fixture Level(string id,string name,string symbol,List<PhysicalMaterialAsset> materials)=>new Fixture{levelId=id,displayName=name,physicalMaterials=materials,
            symbols=new List<AuthoredSymbol>{new AuthoredSymbol{id=symbol,displayText=symbol}},answerSymbolIds=new List<string>{symbol}};
        private static AuthoredEntity Body(string id,GameObject prefab,float x,float y,float width,float height,PhysicsBodyMode mode,string material,bool circle=false,bool trigger=false,float mass=1,bool drag=false)
        {
            var e=new AuthoredEntity{id=id,assetId=prefab.name,prefab=prefab,position=new Vector2(x,y),size=new Vector2(width,height)};
            e.physics=new AuthoredPhysicsBody{enabled=true,mode=mode,materialId=material,mass=mass,gravityEnabled=mode==PhysicsBodyMode.Dynamic,gravityScale=mode==PhysicsBodyMode.Dynamic?1:0,
                colliders=new List<AuthoredPhysicsCollider>{new AuthoredPhysicsCollider{id="shape",kind=circle?PhysicsColliderKind.Circle:PhysicsColliderKind.Box,size=new Vector2(width,height),radius=width/2,isTrigger=trigger}}};
            e.interactions.drag.enabled=drag;e.interactions.drag.bounded=drag;e.interactions.drag.minimum=new Vector2(-280,-240);e.interactions.drag.maximum=new Vector2(280,240);return e;
        }
        private static AuthoredEntity Clue(string id,GameObject prefab,float x,float y)=>new AuthoredEntity{id=id,assetId=prefab.name,prefab=prefab,position=new Vector2(x,y),size=new Vector2(90,50),initiallyVisible=false};
        private static AuthoredAction Action(ActionKind kind,string entity=null,string reference=null,string text=null)=>new AuthoredAction{kind=kind,entityId=entity,referenceId=reference,text=text};
        [MenuItem("Naghsh/Create Missing Physics Fixtures")]
        public static void Create()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!AssetDatabase.IsValidFolder("Assets/Naghsh/Content/Materials"))AssetDatabase.CreateFolder("Assets/Naghsh/Content","Materials");
            var materials=new List<PhysicalMaterialAsset>{Material("wood",.5f,.05f,1),Material("stone",.6f,.1f,3),Material("iron",.4f,.05f,5),Material("glass",.2f,.15f,1),Material("rubber",.8f,.8f,.5f),Material("ice",.02f,.02f,1)};
            var circle=Prefab("PhysicsCircle",new Color(.4f,.47f,.52f),true,true);var box=Prefab("PhysicsBox",new Color(.45f,.52f,.55f),false,true);
            var domino=Prefab("PhysicsDomino",new Color(.7f,.47f,.22f),false,false);var trigger=Prefab("PhysicsTrigger",new Color(.2f,.75f,.4f,.3f),false,true);
            var clue=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Naghsh/Content/Prefabs/InteractionPiece.prefab");
            var gravity=Level("dev-physics-gravity","DEV 4A — Pick up / release into goal","D",materials);
            gravity.entities.Add(Body("ball",circle,-210,180,64,64,PhysicsBodyMode.Dynamic,"stone",true,mass:3,drag:true));
            gravity.entities.Add(Body("floor",box,0,-250,620,30,PhysicsBodyMode.Static,"stone"));
            var slope=Body("slope",box,-140,-30,210,20,PhysicsBodyMode.Static,"wood");slope.rotation=-18;gravity.entities.Add(slope);
            gravity.entities.Add(Body("platform",box,150,65,190,20,PhysicsBodyMode.Static,"wood"));
            gravity.entities.Add(Body("goal",trigger,210,-190,100,65,PhysicsBodyMode.Static,"glass",trigger:true));
            gravity.entities.Add(Clue("clue-D",clue,0,230));
            gravity.rules.Add(new AuthoredRule{id="ball-in-goal",trigger=new AuthoredTrigger{kind=PuzzleEventKind.TriggerEntered,entityId="ball",otherEntityId="goal"},
                conditions=new List<AuthoredConditionNode>{new AuthoredConditionNode{kind=ConditionKind.PhysicsInsideTrigger,entityId="ball",otherEntityId="goal"}},
                actions=new List<AuthoredAction>{Action(ActionKind.LockEntity,"ball"),Action(ActionKind.RevealEntity,"clue-D"),Action(ActionKind.RevealSymbol,reference:"D"),Action(ActionKind.RequestFeedback,"clue-D",text:"goal")}});
            var pressure=Level("dev-physics-pressure","DEV 4A — Plate: light < 2 kg / heavy >= 2 kg","E",materials);
            pressure.entities.Add(Body("light",circle,-200,0,60,60,PhysicsBodyMode.Dynamic,"wood",true,mass:.5f,drag:true));
            pressure.entities.Add(Body("heavy",circle,-80,0,60,60,PhysicsBodyMode.Dynamic,"stone",true,mass:3,drag:true));
            pressure.entities.Add(Body("floor",box,0,-235,620,20,PhysicsBodyMode.Static,"stone"));
            var plate=Body("plate",trigger,150,-195,160,40,PhysicsBodyMode.Static,"iron",trigger:true);
            plate.initialLogicalState="idle";plate.initiallyInteractionEnabled=false;plate.interactions.toggleable=true;plate.interactions.toggleOnTap=false;plate.interactions.states.AddRange(new[]{"idle","active"});pressure.entities.Add(plate);
            pressure.entities.Add(Clue("clue-E",clue,0,200));
            var conditions=new List<AuthoredConditionNode>{new AuthoredConditionNode{kind=ConditionKind.Any,children=new List<int>{1,4}}};
            foreach(var id in new[]{"light","heavy"})
            {var index=conditions.Count;conditions.Add(new AuthoredConditionNode{kind=ConditionKind.All,children=new List<int>{index+1,index+2}});conditions.Add(new AuthoredConditionNode{kind=ConditionKind.PhysicsInsideTrigger,entityId=id,otherEntityId="plate"});conditions.Add(new AuthoredConditionNode{kind=ConditionKind.PhysicsMass,entityId=id,number=2,comparison=ComparisonOperator.GreaterOrEqual});}
            pressure.rules.Add(new AuthoredRule{id="weighted-plate",trigger=new AuthoredTrigger{kind=PuzzleEventKind.TriggerEntered,otherEntityId="plate"},conditions=conditions,
                actions=new List<AuthoredAction>{Action(ActionKind.SetState,"plate",text:"active"),Action(ActionKind.RevealEntity,"clue-E"),Action(ActionKind.RevealSymbol,reference:"E"),Action(ActionKind.RequestFeedback,"plate",text:"weight-qualified")}});
            var chain=Level("dev-physics-domino","DEV 4A — Tap first domino","F",materials);
            chain.entities.Add(Body("floor",box,0,-245,620,30,PhysicsBodyMode.Static,"stone"));
            for(var i=0;i<5;i++){var e=Body("domino-"+i,domino,-160+i*58,-170,18,120,PhysicsBodyMode.Dynamic,"wood",mass:.25f);e.interactions.tappable=i==0;chain.entities.Add(e);}
            chain.entities.Add(Body("goal",trigger,180,-165,70,110,PhysicsBodyMode.Static,"glass",trigger:true));chain.entities.Add(Clue("clue-F",clue,0,200));
            chain.rules.Add(new AuthoredRule{id="tip-first-domino",trigger=new AuthoredTrigger{kind=PuzzleEventKind.EntityTapped,entityId="domino-0"},actions=new List<AuthoredAction>{
                new AuthoredAction{kind=ActionKind.ApplyImpulse,entityId="domino-0",position=new Vector2(.22f,0)},new AuthoredAction{kind=ActionKind.ApplyTorque,entityId="domino-0",physicsValue=-.07f}}});
            chain.rules.Add(new AuthoredRule{id="domino-chain-reveal",trigger=new AuthoredTrigger{kind=PuzzleEventKind.TriggerEntered,entityId="domino-4",otherEntityId="goal"},actions=new List<AuthoredAction>{Action(ActionKind.RevealEntity,"clue-F"),Action(ActionKind.RevealSymbol,reference:"F"),Action(ActionKind.RequestFeedback,"clue-F",text:"domino-chain")}});
            var paths=new[]{Save(gravity),Save(pressure),Save(chain)};AssetDatabase.SaveAssets();var scene=EditorSceneManager.OpenScene(FoundationTools.ScenePath);
            var controller=UnityEngine.Object.FindAnyObjectByType<GameplayController>();var so=new SerializedObject(controller);var list=so.FindProperty("physicsLevels");
            foreach(var path in paths){var asset=AssetDatabase.LoadAssetAtPath<LevelAsset>(path);var found=false;for(var i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue==asset)found=true;if(!found){var i=list.arraySize++;list.GetArrayElementAtIndex(i).objectReferenceValue=asset;}}
            so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(scene);
        }
        private static string Save(Fixture data)
        {var path="Assets/Naghsh/Content/Levels/"+data.levelId+".asset";if(File.Exists(path))return path;var asset=ScriptableObject.CreateInstance<LevelAsset>();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data),asset);asset.CreateDefinition();AssetDatabase.CreateAsset(asset,path);return path;}
        private static PhysicalMaterialAsset Material(string id,float friction,float bounce,float mass)
        {
            var path="Assets/Naghsh/Content/Materials/"+id+".asset";var asset=AssetDatabase.LoadAssetAtPath<PhysicalMaterialAsset>(path);if(asset!=null)return asset;
            asset=ScriptableObject.CreateInstance<PhysicalMaterialAsset>();var so=new SerializedObject(asset);if(id=="iron")so.FindProperty("magnetism.polarity").enumValueIndex=(int)MagneticPolarity.Attractable;so.FindProperty("materialId").stringValue=id;so.FindProperty("friction").floatValue=friction;so.FindProperty("restitution").floatValue=bounce;so.FindProperty("hasDefaultMass").boolValue=true;so.FindProperty("defaultMass").floatValue=mass;so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(asset,path);return asset;
        }
        private static GameObject Prefab(string name,Color color,bool circle,bool label)
        {
            var path="Assets/Naghsh/Content/Prefabs/"+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.GetComponent<Image>().color=color;
            if(circle)
            {
                const string texturePath="Assets/Naghsh/Art/PhysicsCircle.png";
                if(!File.Exists(texturePath)){var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color32[128*128];for(var y=0;y<128;y++)for(var x=0;x<128;x++){var dx=x-63.5f;var dy=y-63.5f;pixels[y*128+x]=dx*dx+dy*dy<=63.5f*63.5f?new Color32(255,255,255,255):new Color32(0,0,0,0);}texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Sprite;importer.SaveAndReimport();}
                go.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            }
            if(label)
            {var child=new GameObject("Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));child.transform.SetParent(go.transform,false);var rect=(RectTransform)child.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;var text=child.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.alignment=TextAnchor.MiddleCenter;text.resizeTextForBestFit=true;text.resizeTextMinSize=9;text.resizeTextMaxSize=20;text.fontSize=20;text.color=Color.white;text.raycastTarget=false;}
            var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);return prefab;
        }
    }
}
