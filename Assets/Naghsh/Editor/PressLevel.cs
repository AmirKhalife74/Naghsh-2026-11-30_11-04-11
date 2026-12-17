using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Naghsh.Editor
{
    // One-time content bake. All gameplay runs from the serialized LevelAsset.
    public static class PressLevel
    {
        const string Menu="Assets/Naghsh/Scenes/MainMenu.unity";
        const string Content="Assets/Naghsh/Content/";
        static readonly string[] Marks={"sun","seed","rain","flower","moon","eye"};

        [Serializable] sealed class Plate
        {
            public bool requireAnswerReveal=true;
            public string levelId="press-cloth",displayName="The Cloth Remembers";
            public List<AuthoredEntity> entities=new();
            public List<AuthoredRule> rules=new();
            public List<AuthoredSymbol> symbols=new();
            public List<string> answerSymbolIds=new(){"moon","rain","sun"};
            public List<AuthoredHint> hints=new();
            public List<AuthoredSnapTarget> snapTargets=new();
            public AuthoredEntity Place(string id,int x,int y,int w,int h,bool visible=true,bool print=false)
            {
                var e=new AuthoredEntity{id=id,assetId=id,prefab=PressArt.Prefab(id,print),
                    position=new Vector2(x,y),size=new Vector2(w,h),initiallyVisible=visible};
                entities.Add(e);
                return e;
            }
        }

        static Plate Design()
        {
            var p=new Plate();
            foreach(var mark in Marks) p.symbols.Add(new AuthoredSymbol{id=mark,displayText=mark});
            void Hint(string id,string text)=>p.hints.Add(new AuthoredHint{id=id,text=text});
            Hint("feather","One bird lies across nine blocks. Follow the turquoise.");
            Hint("crown","Tap to turn. Crown above the feet, tail down to the right.");
            Hint("press","Drag the brass seal into the ring. Read the cloth from the left.");
            p.Place("Walnut",0,0,700,980);
            p.Place("mount",0,66,550,550);
            p.Place("linen",75,-274,396,109);
            var align=new AuthoredRule{id="restore",trigger=new AuthoredTrigger{kind=PuzzleEventKind.EntityRotated}};
            var all=new AuthoredConditionNode{kind=ConditionKind.All};
            align.conditions.Add(all);
            int[] angles={90,270,180,180,90,270,270,180,90};
            for(int i=0;i<9;i++)
            {
                var block=p.Place("block"+i,(i%3-1)*176,66+(1-i/3)*176,174,174);
                block.rotation=angles[i];
                block.interactions.tappable=true;
                block.interactions.rotation=new AuthoredRotation{enabled=true,onTap=true,continuous=false,increment=-90,snapIncrement=90};
                all.children.Add(align.conditions.Count);
                align.conditions.Add(new AuthoredConditionNode{kind=ConditionKind.Rotation,entityId=block.id,tolerance=.1});
                align.actions.Add(new AuthoredAction{kind=ActionKind.DisableInteraction,entityId=block.id});
            }
            p.Place("register",0,66,190,190,false);
            var seal=p.Place("Burnisher",-206,-274,124,124);
            seal.initiallyInteractionEnabled=false;
            seal.interactions.drag=new AuthoredDrag{enabled=true,returnOnInvalidDrop=true,bounded=true,
                minimum=new Vector2(-270,-286),maximum=new Vector2(270,286)};
            seal.interactions.snappable=true;
            seal.interactions.snapTargetIds.Add("centre");
            p.snapTargets.Add(new AuthoredSnapTarget{id="centre",position=new Vector2(0,66),
                positionTolerance=74,lockOnSnap=true,entityIds=new List<string>{"Burnisher"}});
            align.actions.Add(new AuthoredAction{kind=ActionKind.RevealEntity,entityId="register"});
            align.actions.Add(new AuthoredAction{kind=ActionKind.EnableInteraction,entityId=seal.id});
            p.rules.Add(align);
            var stamp=new AuthoredRule{id="impression",trigger=new AuthoredTrigger{kind=PuzzleEventKind.EntitySnapped,
                entityId=seal.id,targetId="centre"}};
            for(int i=0;i<3;i++)
            {
                string id=p.answerSymbolIds[i];
                p.Place(id,75+(i-1)*110,-274,72,72,false,true);
                stamp.actions.Add(new AuthoredAction{kind=ActionKind.RevealEntity,entityId=id});
                stamp.actions.Add(new AuthoredAction{kind=ActionKind.RevealSymbol,referenceId=id});
            }
            p.rules.Add(stamp);
            return p;
        }

        static T Asset<T>(string file) where T:ScriptableObject
        {
            string path=Content+file+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(asset!=null)return asset;
            asset=ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }

        public static void Bake()
        {
            PressArt.Bake(Marks);
            var level=Asset<LevelAsset>("Levels/press-cloth");
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(Design()),level);
            level.CreateDefinition();
            EditorUtility.SetDirty(level);
            var symbols=Asset<SymbolLibraryAsset>("PressSymbols");
            var so=new SerializedObject(symbols);
            var entries=so.FindProperty("entries");
            entries.arraySize=Marks.Length;
            for(int i=0;i<Marks.Length;i++)
            {
                var entry=entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("symbolId").stringValue=Marks[i];
                entry.FindPropertyRelative("sprite").objectReferenceValue=PressArt.SpriteFor(Marks[i]);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var catalog=Asset<ProductionCatalogAsset>("ProductionCatalog");
            if(!catalog.Contains(level)) catalog.SetLevels(catalog.Levels.Concat(new[]{level}));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            var game=EditorSceneManager.OpenScene(FoundationTools.ScenePath);
            var controller=new SerializedObject(UnityEngine.Object.FindAnyObjectByType<GameplayController>());
            controller.FindProperty("productionCatalog").objectReferenceValue=catalog;
            controller.FindProperty("productionLevels").arraySize=0;
            controller.FindProperty("symbolLibrary").objectReferenceValue=symbols;
            controller.FindProperty("socketLibrary").objectReferenceValue=null;
            controller.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(game);
            if(!System.IO.File.Exists(Menu))
            {
                var menu=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
                var root=new GameObject("Menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(MenuController));
                var menuData=new SerializedObject(root.GetComponent<MenuController>());
                menuData.FindProperty("catalog").objectReferenceValue=catalog;
                menuData.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(menu,Menu);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Menu,true)}
                .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=Menu)).ToArray();
            Debug.Log("Press baked and validated");
        }
    }
}
