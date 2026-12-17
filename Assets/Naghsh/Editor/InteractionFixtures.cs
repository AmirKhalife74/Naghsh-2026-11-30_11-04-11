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
    public static class InteractionFixtures
    {
        [Serializable] private sealed class FixtureData
        {
            public string levelId;
            public int schemaVersion = 1;
            public int contentRevision = 1;
            public string displayName;
            public List<AuthoredEntity> entities = new List<AuthoredEntity>();
            public List<AuthoredSnapTarget> snapTargets = new List<AuthoredSnapTarget>();
            public List<AuthoredSymbol> symbols = new List<AuthoredSymbol> { new AuthoredSymbol { id = "a", displayText = "A" } };
            public List<string> answerSymbolIds = new List<string> { "a" };
        }
        [MenuItem("Naghsh/Create Missing Interaction Fixtures")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = CreatePrefab();
            var assembly = new FixtureData { levelId = "dev-assembly", displayName = "DEV A — Assembly (tap to turn, drag to fit)" };
            for (var i = 0; i < 3; i++)
            {
                var id = "piece-" + i; var targetId = "socket-" + i;
                var e = Entity(id, prefab, (i - 1) * 210, -150);
                e.category = "piece";
                e.interactions.tappable = true;
                e.interactions.drag.enabled = true; e.interactions.drag.bounded = true;
                e.interactions.drag.returnOnInvalidDrop = true;
                e.interactions.rotation.enabled = true; e.interactions.rotation.continuous = false;
                e.interactions.rotation.onTap = true; e.interactions.rotation.increment = 45;
                e.interactions.snappable = true; e.interactions.snapTargetIds.Add(targetId);
                assembly.entities.Add(e);
                assembly.snapTargets.Add(new AuthoredSnapTarget { id = targetId, position = new Vector2((i - 1) * 210, 120),
                    requireRotation = true, rotation = i == 0 ? 0 : i == 1 ? 90 : 45,
                    entityIds = new List<string> { id }, lockOnSnap = i != 1 });
            }
            var rotation = new FixtureData { levelId = "dev-rotation", displayName = "DEV B — Rotation (tap / spin / constrained)" };
            var tap = Entity("tap-45", prefab, -210, 0); tap.interactions.tappable = true;
            tap.interactions.rotation.enabled = true; tap.interactions.rotation.onTap = true; tap.interactions.rotation.continuous = false;
            rotation.entities.Add(tap);
            var spin = Entity("spin-30", prefab, 0, 0); spin.interactions.rotation.enabled = true;
            spin.interactions.rotation.snapIncrement = 30; rotation.entities.Add(spin);
            var arc = Entity("arc-0-180", prefab, 210, 0); arc.rotation = 90; arc.interactions.rotation.enabled = true;
            arc.interactions.rotation.constrained = true; arc.interactions.rotation.maximum = 180; arc.interactions.rotation.snapIncrement = 15;
            arc.interactions.detectOverlap = true; rotation.entities.Add(arc);
            var playground = new FixtureData { levelId = "dev-playground", displayName = "DEV C — Interaction Playground" };
            var toggle = Entity("toggle", prefab, -200, 170); toggle.initialLogicalState = "off";
            toggle.interactions.tappable = true; toggle.interactions.toggleable = true;
            toggle.interactions.states.AddRange(new[] { "off", "on", "dim" }); playground.entities.Add(toggle);
            for (var i = 0; i < 2; i++)
            {
                var e = Entity("overlap-" + i, prefab, -80 + i * 60, -20);
                e.interactions.drag.enabled = true; e.interactions.drag.bounded = true; e.interactions.detectOverlap = true;
                playground.entities.Add(e);
            }
            var horizontal = Entity("horizontal", prefab, -150, -170); horizontal.interactions.drag.enabled = true;
            horizontal.interactions.drag.axis = MovementAxis.Horizontal; horizontal.interactions.drag.bounded = true;
            horizontal.interactions.drag.minimum = new Vector2(-240, -170); horizontal.interactions.drag.maximum = new Vector2(240, -170);
            playground.entities.Add(horizontal);
            var vertical = Entity("vertical", prefab, 220, 0); vertical.interactions.drag.enabled = true;
            vertical.interactions.drag.axis = MovementAxis.Vertical; vertical.interactions.drag.bounded = true;
            vertical.interactions.drag.minimum = new Vector2(220, -190); vertical.interactions.drag.maximum = new Vector2(220, 190);
            playground.entities.Add(vertical);
            var combined = Entity("drag-tap-turn", prefab, 10, 170); combined.interactions.tappable = true;
            combined.interactions.drag.enabled = true; combined.interactions.rotation.enabled = true;
            combined.interactions.rotation.continuous = false; combined.interactions.rotation.onTap = true;
            combined.interactions.rotation.increment = 90; playground.entities.Add(combined);
            var paths = new[] { Save(assembly), Save(rotation), Save(playground) };
            AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(FoundationTools.ScenePath);
            var controller = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
            if (controller == null) throw new InvalidOperationException("Gameplay controller was not found.");
            var so = new SerializedObject(controller); var levels = so.FindProperty("developmentLevels");
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                var found = false;
                for (var i = 0; i < levels.arraySize; i++) if (levels.GetArrayElementAtIndex(i).objectReferenceValue == asset) found = true;
                if (!found) { var index = levels.arraySize++; levels.GetArrayElementAtIndex(index).objectReferenceValue = asset; }
            }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.SaveScene(scene);
        }
        private static AuthoredEntity Entity(string id, GameObject prefab, float x, float y) => new AuthoredEntity {
            id = id, assetId = "interaction-piece", prefab = prefab, position = new Vector2(x,y), size = new Vector2(110,70) };
        private static string Save(FixtureData data)
        {
            var path = $"Assets/Naghsh/Content/Levels/{data.levelId}.asset";
            if (File.Exists(path)) return path;
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data), asset);
            asset.CreateDefinition(); AssetDatabase.CreateAsset(asset, path); return path;
        }
        private static GameObject CreatePrefab()
        {
            const string path = "Assets/Naghsh/Content/Prefabs/InteractionPiece.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing != null) return existing;
            var go = new GameObject("InteractionPiece", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            ((RectTransform)go.transform).sizeDelta = new Vector2(110,70); go.GetComponent<Image>().color = new Color(.15f,.55f,.65f);
            var child = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)); child.transform.SetParent(go.transform, false);
            var rect = (RectTransform)child.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = child.GetComponent<Text>(); label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20; label.resizeTextForBestFit = true; label.resizeTextMinSize = 10; label.resizeTextMaxSize = 20;
            label.alignment = TextAnchor.MiddleCenter; label.text = "piece >"; label.raycastTarget = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go); return prefab;
        }
    }
}
