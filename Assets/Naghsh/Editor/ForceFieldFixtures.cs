using System;
using System.Collections.Generic;
using System.IO;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Naghsh.Editor
{
    public static class ForceFieldFixtures
    {
        [Serializable]private sealed class Fixture
        {
            public string levelId,displayName;public int schemaVersion=1,contentRevision=1;
            public List<AuthoredEntity> entities=new List<AuthoredEntity>();public List<AuthoredRule> rules=new List<AuthoredRule>();
            public List<AuthoredForceField> forceFields=new List<AuthoredForceField>();public List<PhysicalMaterialAsset> physicalMaterials=new List<PhysicalMaterialAsset>();
            public AuthoredPhysicsWorld physicsWorld=new AuthoredPhysicsWorld{gravity=Vector2.zero};
            public List<AuthoredSymbol> symbols=new List<AuthoredSymbol>();public List<string> answerSymbolIds=new List<string>();
        }
        private static Fixture Level(string id,string title,string symbol)
        {var f=new Fixture{levelId=id,displayName=title};f.symbols.Add(new AuthoredSymbol{id=symbol,displayText=symbol});f.answerSymbolIds.Add(symbol);
         foreach(var m in new[]{"wood","stone","iron","glass","rubber","ice"})f.physicalMaterials.Add(AssetDatabase.LoadAssetAtPath<PhysicalMaterialAsset>("Assets/Naghsh/Content/Materials/"+m+".asset"));return f;}
        private static AuthoredEntity Body(string id,float x,float y,string material="wood",float mass=1,PhysicsBodyMode mode=PhysicsBodyMode.Dynamic,bool drag=false,bool trigger=false,float width=32,float height=32,bool box=false)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Naghsh/Content/Prefabs/"+(trigger?"PhysicsTrigger":box?"PhysicsBox":"PhysicsCircle")+".prefab");
            var e=new AuthoredEntity{id=id,assetId=prefab.name,prefab=prefab,position=new Vector2(x,y),size=new Vector2(width,height)};
            e.physics=new AuthoredPhysicsBody{enabled=true,materialId=material,mass=mass,mode=mode,gravityEnabled=false,gravityScale=0,freezeRotation=true,
                colliders=new List<AuthoredPhysicsCollider>{new AuthoredPhysicsCollider{id="shape",kind=box||trigger?PhysicsColliderKind.Box:PhysicsColliderKind.Circle,radius=width/2,size=new Vector2(width,height),isTrigger=trigger}}};
            e.interactions.drag.enabled=drag;e.interactions.drag.bounded=drag;e.interactions.drag.minimum=new Vector2(-280,-230);e.interactions.drag.maximum=new Vector2(280,230);return e;
        }
        private static AuthoredEntity Switch(string id,float y)
        {var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Naghsh/Content/Prefabs/InteractionPiece.prefab");var e=new AuthoredEntity{id=id,assetId=prefab.name,prefab=prefab,position=new Vector2(0,y),size=new Vector2(150,48)};e.interactions.tappable=true;return e;}
        private static AuthoredRule Tap(string id,params AuthoredAction[] actions)=>new AuthoredRule{id=id,trigger=new AuthoredTrigger{kind=PuzzleEventKind.EntityTapped,entityId="switch"},actions=new List<AuthoredAction>(actions)};
        private static AuthoredAction Action(ActionKind k,string field=null,string entity=null,string text=null)=>new AuthoredAction{kind=k,referenceId=field,entityId=entity,text=text};
        private static AuthoredRule Reveal(string body,string goal,string symbol)=>new AuthoredRule{id="reveal-"+symbol,trigger=new AuthoredTrigger{kind=PuzzleEventKind.TriggerEntered,entityId=string.CompareOrdinal(body,goal)<0?body:goal,otherEntityId=string.CompareOrdinal(body,goal)<0?goal:body},conditions=new List<AuthoredConditionNode>{new AuthoredConditionNode{kind=ConditionKind.PhysicsInsideTrigger,entityId=body,otherEntityId=goal}},actions=new List<AuthoredAction>{Action(ActionKind.LockEntity,entity:body),Action(ActionKind.RevealSymbol,symbol)}};
        [MenuItem("Naghsh/Create Missing Force Field Fixtures")]
        public static void Create()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            // Explicitly opt iron into attraction; all other preset magnetic defaults stay None.
            var iron=AssetDatabase.LoadAssetAtPath<PhysicalMaterialAsset>("Assets/Naghsh/Content/Materials/iron.asset");var so=new SerializedObject(iron);
            if(!File.ReadAllText(AssetDatabase.GetAssetPath(iron)).Contains("magnetism:")){so.FindProperty("magnetism.polarity").enumValueIndex=(int)MagneticPolarity.Attractable;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(iron);}
            var wind=Level("dev-fields-wind","DEV 4B — Tap switch: wind and weight","G");
            wind.entities.Add(Body("light",-220,80,mass:.5f));wind.entities.Add(Body("heavy",-220,-80,mass:4));wind.entities.Add(Switch("switch",220));
            wind.entities.Add(Body("goal",180,80,mode:PhysicsBodyMode.Static,trigger:true,width:100,height:100));
            wind.forceFields.Add(new AuthoredForceField{id="wind",enabled=false,kind=ForceFieldKind.Wind,region=ForceRegion.Rectangle,size=new Vector2(700,450),strength=1,entityIds=new List<string>{"light","heavy"}});
            wind.rules.Add(Tap("wind-on",Action(ActionKind.EnableField,"wind")));wind.rules.Add(Reveal("light","goal","G"));
            var key=Level("dev-fields-key","DEV 4B — Drag magnet above enclosed key","H");
            var magnet=Body("magnet",-180,110,"rubber",mode:PhysicsBodyMode.Kinematic,drag:true);magnet.physics.overrideMagnetism=true;magnet.physics.magnetism=new AuthoredMagnetism{polarity=MagneticPolarity.North,strength=10,range=700};key.entities.Add(magnet);
            var k=Body("key",-180,0,"iron");k.physics.freezeY=true;k.physics.overrideMagnetism=true;k.physics.magnetism=new AuthoredMagnetism{polarity=MagneticPolarity.Attractable,strength=1,range=700};key.entities.Add(k);
            key.entities.Add(Body("wall-top",0,45,"ice",mode:PhysicsBodyMode.Static,width:520,height:18,box:true));key.entities.Add(Body("wall-bottom",0,-45,"ice",mode:PhysicsBodyMode.Static,width:520,height:18,box:true));
            key.entities.Add(Body("wall-left",-260,0,"ice",mode:PhysicsBodyMode.Static,width:18,height:90,box:true));key.entities.Add(Body("wall-right",260,0,"ice",mode:PhysicsBodyMode.Static,width:18,height:90,box:true));
            key.entities.Add(Body("nonmagnetic",-100,-150,"wood"));key.entities.Add(Body("goal",180,0,mode:PhysicsBodyMode.Static,trigger:true,width:90,height:55));key.rules.Add(Reveal("key","goal","H"));
            var polarity=Level("dev-fields-polarity","DEV 4B — Opposites attract / tap to repel","I");
            var fixedMagnet=Body("anchor",120,0,"rubber",mode:PhysicsBodyMode.Static);fixedMagnet.physics.overrideMagnetism=true;fixedMagnet.physics.magnetism=new AuthoredMagnetism{polarity=MagneticPolarity.North,strength=4,range=600};polarity.entities.Add(fixedMagnet);
            var pole=Body("pole",-80,0,"rubber");pole.physics.freezeY=true;pole.physics.overrideMagnetism=true;pole.physics.magnetism=new AuthoredMagnetism{polarity=MagneticPolarity.South,strength=4,range=600,allowPolarityChange=true};polarity.entities.Add(pole);
            polarity.entities.Add(Switch("switch",200));polarity.entities.Add(Body("goal",-220,0,mode:PhysicsBodyMode.Static,trigger:true,width:90,height:100));
            polarity.rules.Add(Tap("reverse-pole",Action(ActionKind.SetMagneticPolarity,entity:"pole",text:"North")));polarity.rules.Add(Reveal("pole","goal","I"));
            var chain=Level("dev-fields-chain","DEV 4B — Tap switch: wind to magnetic relay","J");
            chain.entities.Add(Switch("switch",230));chain.entities.Add(Body("light",-220,110,mass:.5f));var chainKey=Body("key",-220,-110,"iron");chainKey.physics.freezeY=true;chain.entities.Add(chainKey);
            chain.entities.Add(Body("relay",-20,110,mode:PhysicsBodyMode.Static,trigger:true,width:120,height:110));chain.entities.Add(Body("goal",190,-110,mode:PhysicsBodyMode.Static,trigger:true,width:110,height:110));
            chain.forceFields.Add(new AuthoredForceField{id="wind",enabled=false,kind=ForceFieldKind.Directional,strength=1,region=ForceRegion.Rectangle,size=new Vector2(700,500),entityIds=new List<string>{"light"}});
            chain.forceFields.Add(new AuthoredForceField{id="magnetic",enabled=false,kind=ForceFieldKind.Magnetic,position=new Vector2(240,-110),range=600,strength=2,entityIds=new List<string>{"key"},falloff=ForceFalloff.Constant});
            chain.rules.Add(Tap("start-chain",Action(ActionKind.EnableField,"wind")));
            chain.rules.Add(new AuthoredRule{id="magnetic-relay",trigger=new AuthoredTrigger{kind=PuzzleEventKind.TriggerEntered,entityId="light",otherEntityId="relay"},actions=new List<AuthoredAction>{Action(ActionKind.EnableField,"magnetic"),Action(ActionKind.DisableField,"wind"),Action(ActionKind.LockEntity,entity:"light")}});chain.rules.Add(Reveal("key","goal","J"));
            var paths=new List<string>();foreach(var f in new[]{wind,key,polarity,chain})
            {var path="Assets/Naghsh/Content/Levels/"+f.levelId+".asset";if(!File.Exists(path)){var asset=ScriptableObject.CreateInstance<LevelAsset>();JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(f),asset);asset.CreateDefinition();AssetDatabase.CreateAsset(asset,path);}paths.Add(path);}
            AssetDatabase.SaveAssets();var scene=EditorSceneManager.OpenScene(FoundationTools.ScenePath);var controller=UnityEngine.Object.FindAnyObjectByType<GameplayController>();so=new SerializedObject(controller);var list=so.FindProperty("environmentalLevels");
            foreach(var path in paths){var asset=AssetDatabase.LoadAssetAtPath<LevelAsset>(path);var found=false;for(var i=0;i<list.arraySize;i++)if(list.GetArrayElementAtIndex(i).objectReferenceValue==asset)found=true;if(!found){var i=list.arraySize++;list.GetArrayElementAtIndex(i).objectReferenceValue=asset;}}
            so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(scene);
        }
    }
}
