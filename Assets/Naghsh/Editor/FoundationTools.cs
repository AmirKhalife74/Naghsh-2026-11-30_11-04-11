using System;
using System.IO;
using System.Linq;
using Naghsh.Content;
using Naghsh.Presentation;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Naghsh.Editor
{
    public static class FoundationTools
    {
        public const string ScenePath = "Assets/Naghsh/Scenes/Gameplay.unity";
        [MenuItem("Naghsh/Configure Project")]
        public static void Configure()
        {
            PlayerSettings.companyName = "Maratus";
            PlayerSettings.productName = "Naghsh";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "nl.maratus.naghsh");
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Unity has no public PlayerSettings API for activeInputHandler. Use the serialized property.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var input = settings.FindProperty("activeInputHandler");
            if (input == null) throw new InvalidOperationException("Unity activeInputHandler setting was not found.");
            input.intValue = 1; settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        // Safe on repeat: creates missing fixtures only and never overwrites authored levels/scenes.
        [MenuItem("Naghsh/Create Missing Development Fixtures")]
        public static void CreateDevelopmentFixtures()
        {
            var square = Prefab("Square", new Color(0.2f, 0.6f, 0.65f), false);
            var diamond = Prefab("Diamond", new Color(0.8f, 0.55f, 0.2f), true);
            var first = Level("dev-shapes-01", "DEV 01 — Two Shapes", square, diamond, false);
            var second = Level("dev-shapes-02", "DEV 02 — Three Shapes", square, diamond, true);
            if (!File.Exists(ScenePath)) CreateScene(new[] { first, second });
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath)) scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
        }
        public static void Setup() { Configure(); CreateDevelopmentFixtures(); InteractionFixtures.Create(); RuleFixtures.Create(); PhysicsFixtures.Create(); ForceFieldFixtures.Create(); OpticalFixtures.Create(); LiquidFixtures.Create(); }
        private static GameObject Prefab(string name, Color color, bool diamond)
        {
            var path = $"Assets/Naghsh/Content/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform; rect.sizeDelta = new Vector2(110, 110);
            if (diamond) rect.localRotation = Quaternion.Euler(0, 0, 45);
            go.GetComponent<Image>().color = color; go.GetComponent<Image>().raycastTarget = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go); return prefab;
        }
        private static LevelAsset Level(string id, string title, GameObject square, GameObject diamond, bool three)
        {
            var path = $"Assets/Naghsh/Content/Levels/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            var so = new SerializedObject(asset);
            so.FindProperty("levelId").stringValue = id; so.FindProperty("displayName").stringValue = title;
            var entities = so.FindProperty("entities"); entities.arraySize = three ? 3 : 2;
            for (var i = 0; i < entities.arraySize; i++)
            {
                var e = entities.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = "shape-" + i;
                e.FindPropertyRelative("assetId").stringValue = i % 2 == 0 ? "square" : "diamond";
                e.FindPropertyRelative("prefab").objectReferenceValue = i % 2 == 0 ? square : diamond;
                e.FindPropertyRelative("position").vector2Value = new Vector2((i - (entities.arraySize - 1) / 2f) * 155, three ? 65 : 0);
                e.FindPropertyRelative("initiallyVisible").boolValue = true;
            }
            var symbols = so.FindProperty("symbols"); symbols.arraySize = 3;
            for (var i = 0; i < 3; i++)
            {
                var s = symbols.GetArrayElementAtIndex(i);
                s.FindPropertyRelative("id").stringValue = "symbol-" + i;
                s.FindPropertyRelative("displayText").stringValue = ((char)('A' + i)).ToString();
            }
            var answer = so.FindProperty("answerSymbolIds"); answer.arraySize = 2;
            answer.GetArrayElementAtIndex(0).stringValue = three ? "symbol-2" : "symbol-0";
            answer.GetArrayElementAtIndex(1).stringValue = "symbol-1";
            so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.CreateAsset(asset, path);
            asset.CreateDefinition(); return asset;
        }
        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        private static Text Label(string name, Transform parent, string value, Vector2 min, Vector2 max, int fontSize = 30)
        {
            var rect = Rect(name, parent, min, max); var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.text = value; text.alignment = TextAnchor.MiddleCenter; text.color = new Color(0.14f, 0.17f, 0.2f);
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = fontSize;
            text.raycastTarget = false; return text;
        }
        private static Button Button(string name, Transform parent, Vector2 min, Vector2 max, bool enabled = true)
        {
            var rect = Rect(name, parent, min, max); var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.8f, 0.85f, 0.86f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.interactable = enabled;
            Label("Label", rect, name, Vector2.zero, Vector2.one, 26); return button;
        }
        private static void CreateScene(LevelAsset[] levels)
        {
            var levelPaths = levels.Select(AssetDatabase.GetAssetPath).ToArray();
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene can unload previously loaded ScriptableObjects; reacquire persistent assets.
            levels = levelPaths.Select(AssetDatabase.LoadAssetAtPath<LevelAsset>).ToArray();
            var canvasGo = new GameObject("Gameplay Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280); scaler.matchWidthOrHeight = 0;
            var background = Rect("Background", canvasGo.transform, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            background.color = new Color(0.95f, 0.95f, 0.92f); background.raycastTarget = false;
            var safe = Rect("Safe Area", canvasGo.transform, Vector2.zero, Vector2.one); safe.gameObject.AddComponent<SafeAreaRoot>();
            var header = Label("Level Name", safe, "Level", new Vector2(.04f,.88f), new Vector2(.96f,.98f), 38);
            var viewport = Rect("Puzzle Viewport", safe, new Vector2(.04f,.35f), new Vector2(.96f,.86f));
            viewport.gameObject.AddComponent<RectMask2D>();
            var container = Rect("Entity Container", viewport, Vector2.zero, Vector2.one);
            var answer = Label("Answer Slots", safe, "Answer", new Vector2(.04f,.27f), new Vector2(.96f,.34f));
            var bank = Label("Symbol Bank", safe, "Symbols", new Vector2(.04f,.19f), new Vector2(.96f,.26f));
            var reset = Button("Reset", safe, new Vector2(.04f,.10f), new Vector2(.32f,.17f));
            Button("Hint", safe, new Vector2(.36f,.10f), new Vector2(.64f,.17f), false);
            Button("Submit", safe, new Vector2(.68f,.10f), new Vector2(.96f,.17f), false);
            var next = Button("Next DEV Level", safe, new Vector2(.25f,.045f), new Vector2(.75f,.09f));
            var status = Label("Status", safe, "", new Vector2(.02f,0), new Vector2(.98f,.04f), 18);
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var controller = new GameObject("Gameplay").AddComponent<GameplayController>();
            var so = new SerializedObject(controller); var list = so.FindProperty("developmentLevels"); list.arraySize = levels.Length;
            for (var i = 0; i < levels.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            Set(so,"entityContainer",container); Set(so,"header",header); Set(so,"answerSlots",answer); Set(so,"symbolBank",bank);
            Set(so,"status",status); Set(so,"resetButton",reset); Set(so,"nextButton",next); so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        private static void Set(SerializedObject so, string field, UnityEngine.Object value) => so.FindProperty(field).objectReferenceValue = value;
        [MenuItem("Naghsh/Build Android Development APK")]
        public static void BuildAndroidWithUnityTools()
        {
            var sdk = AndroidExternalToolsSettings.sdkRootPath;
            var ndk = AndroidExternalToolsSettings.ndkRootPath;
            var jdk = AndroidExternalToolsSettings.jdkRootPath;
            var root = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer");
            if (!Directory.Exists(root))
                root = Path.GetFullPath(Path.Combine(EditorApplication.applicationContentsPath, "../../PlaybackEngines/AndroidPlayer"));
            if (!Directory.Exists(Path.Combine(root, "SDK")))
                throw new InvalidOperationException("Install Android Build Support with Unity Hub for this Editor version.");
            try
            {
                AndroidExternalToolsSettings.sdkRootPath = Path.Combine(root, "SDK");
                AndroidExternalToolsSettings.ndkRootPath = Path.Combine(root, "NDK");
                AndroidExternalToolsSettings.jdkRootPath = Path.Combine(root, "OpenJDK");
                BuildAndroid();
            }
            finally
            {
                AndroidExternalToolsSettings.sdkRootPath = sdk;
                AndroidExternalToolsSettings.ndkRootPath = ndk;
                AndroidExternalToolsSettings.jdkRootPath = jdk;
            }
        }
        // Also callable in batch mode when intentionally using the current External Tools preferences.
        public static void BuildAndroid()
        {
            Configure();
            Directory.CreateDirectory("Builds/Android");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Naghsh/Scenes/MainMenu.unity", ScenePath }, locationPathName = "Builds/Android/Naghsh-garden-development.apk",
                target = BuildTarget.Android, options = BuildOptions.Development
            });
            File.WriteAllText("Builds/Android/build-result.txt", $"{report.summary.result}\nErrors: {report.summary.totalErrors}\n");
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Android build failed; inspect Editor log.");
        }
    }
}
