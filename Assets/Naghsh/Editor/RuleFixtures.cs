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
namespace Naghsh.Editor
{
    public static class RuleFixtures
    {
        [Serializable] private sealed class Fixture
        {
            public string levelId, displayName;
            public int schemaVersion = 1, contentRevision = 1;
            public List<AuthoredEntity> entities = new List<AuthoredEntity>();
            public List<AuthoredSnapTarget> snapTargets = new List<AuthoredSnapTarget>();
            public List<AuthoredSymbol> symbols = new List<AuthoredSymbol>();
            public List<string> answerSymbolIds = new List<string>();
            public List<AuthoredVariable> variables = new List<AuthoredVariable>();
            public List<AuthoredRule> rules = new List<AuthoredRule>();
            public List<AuthoredSequence> sequences = new List<AuthoredSequence>();
            public List<string> timerIds = new List<string>();
        }
        private static AuthoredEntity Entity(string id,GameObject prefab,float x,float y,bool visible = true) => new AuthoredEntity {
            id = id, assetId = "interaction-piece", prefab = prefab, position = new Vector2(x,y), size = new Vector2(110,70), initiallyVisible = visible };
        private static AuthoredAction Action(ActionKind kind,string entity = null,string reference = null,string text = null) => new AuthoredAction { kind = kind,entityId = entity,referenceId = reference,text = text };
        private static Fixture New(string id,string name,string symbol) => new Fixture { levelId = id,displayName = name,
            symbols = new List<AuthoredSymbol> { new AuthoredSymbol { id = symbol,displayText = symbol } },answerSymbolIds = new List<string> { symbol } };
        [MenuItem("Naghsh/Create Missing Rule Fixtures")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Naghsh/Content/Prefabs/InteractionPiece.prefab");
            if (prefab == null) throw new InvalidOperationException("Create the Phase 2 interaction fixtures first.");
            var assembly = New("dev-rules-assembly","DEV 3A — Assemble → Reveal","A");
            var conditions = new List<AuthoredConditionNode> { new AuthoredConditionNode { kind = ConditionKind.All } };
            for (var i = 0; i < 3; i++)
            {
                var id = "piece-" + i; var target = "socket-" + i;
                var entity = Entity(id,prefab,(i-1)*210,-150);
                entity.interactions.tappable = true; entity.interactions.drag.enabled = true; entity.interactions.drag.bounded = true;
                entity.interactions.drag.returnOnInvalidDrop = true;
                entity.interactions.rotation.enabled = true; entity.interactions.rotation.continuous = false; entity.interactions.rotation.onTap = true;
                entity.interactions.rotation.increment = 45; entity.interactions.snappable = true; entity.interactions.snapTargetIds.Add(target);
                assembly.entities.Add(entity);
                assembly.snapTargets.Add(new AuthoredSnapTarget { id = target,position = new Vector2((i-1)*210,120),requireRotation = true,
                    rotation = i == 0 ? 0 : i == 1 ? 90 : 45,entityIds = new List<string> { id } });
                foreach (var kind in new[] { ConditionKind.SnappedTo,ConditionKind.Position,ConditionKind.Rotation })
                {
                    conditions[0].children.Add(conditions.Count);
                    conditions.Add(new AuthoredConditionNode { kind = kind,entityId = id,referenceId = target,tolerance = kind == ConditionKind.Rotation ? 1 : .1 });
                }
            }
            assembly.entities.Add(Entity("clue-A",prefab,0,-255,false));
            assembly.rules.Add(new AuthoredRule { id = "assemble-and-reveal",trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntitySnapped },conditions = conditions,
                actions = new List<AuthoredAction> { Action(ActionKind.LockEntity,"piece-0"),Action(ActionKind.LockEntity,"piece-1"),Action(ActionKind.LockEntity,"piece-2"),
                    Action(ActionKind.RevealEntity,"clue-A"),Action(ActionKind.RevealSymbol,reference:"A"),Action(ActionKind.RequestSound,text:"assembled"),Action(ActionKind.RequestFeedback,"clue-A",text:"reveal") } });
            var sequence = New("dev-rules-sequence","DEV 3B — Sequence 0 → 2 → 1 → 3","B");
            for (var i = 0; i < 4; i++) { var entity = Entity("button-" + i,prefab,-225+i*150,70); entity.interactions.tappable = true; sequence.entities.Add(entity); }
            var lockEntity = Entity("lock",prefab,0,-80); lockEntity.initialLogicalState = "closed"; lockEntity.initiallyInteractionEnabled = false;
            lockEntity.interactions.toggleable = true; lockEntity.interactions.toggleOnTap = false; lockEntity.interactions.states.AddRange(new[] { "closed","open" });
            sequence.entities.Add(lockEntity); sequence.entities.Add(Entity("clue-B",prefab,0,-220,false));
            sequence.sequences.Add(new AuthoredSequence { id = "lock-sequence",steps = new[] { 0,2,1,3 }.Select(i => new AuthoredTrigger { kind = PuzzleEventKind.EntityTapped,entityId = "button-" + i }).ToList() });
            sequence.rules.Add(new AuthoredRule { id = "open-sequence-lock",trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityTapped },
                conditions = new List<AuthoredConditionNode> { new AuthoredConditionNode { kind = ConditionKind.SequenceComplete,referenceId = "lock-sequence" } },
                actions = new List<AuthoredAction> { Action(ActionKind.SetState,"lock",text:"open"),Action(ActionKind.RevealEntity,"clue-B"),Action(ActionKind.RevealSymbol,reference:"B"),
                    Action(ActionKind.RequestFeedback,"lock",text:"lock-open"),Action(ActionKind.LockEntity,"button-0"),Action(ActionKind.LockEntity,"button-1"),Action(ActionKind.LockEntity,"button-2"),Action(ActionKind.LockEntity,"button-3") } });
            var chain = New("dev-rules-chain","DEV 3C — Switch → Relay → Timer → Reveal","C");
            foreach (var entry in new[] { ("switch","off","on",-210f),("relay","idle","active",0f),("receiver","waiting","done",210f) })
            {
                var e = Entity(entry.Item1,prefab,entry.Item4,70); e.initialLogicalState = entry.Item2;
                e.interactions.toggleable = true; e.interactions.states.AddRange(new[] { entry.Item2,entry.Item3 });
                e.interactions.tappable = entry.Item1 == "switch"; e.interactions.toggleOnTap = entry.Item1 == "switch";
                e.initiallyInteractionEnabled = entry.Item1 == "switch"; chain.entities.Add(e);
            }
            chain.entities.Add(Entity("clue-C",prefab,0,-120,false)); chain.timerIds.Add("reaction-delay");
            chain.variables.Add(new AuthoredVariable { id = "activations",initialValue = new AuthoredValue { type = VariableType.Integer } });
            chain.rules.Add(new AuthoredRule { id = "switch-activates-relay",trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged,entityId = "switch",stateName = "on" },
                actions = new List<AuthoredAction> { Action(ActionKind.EnableInteraction,"relay"),Action(ActionKind.SetState,"relay",text:"active"),
                    new AuthoredAction { kind = ActionKind.AddVariable,referenceId = "activations",value = new AuthoredValue { type = VariableType.Integer,integer = 1 } } } });
            chain.rules.Add(new AuthoredRule { id = "relay-starts-delay",trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged,entityId = "relay",stateName = "active" },
                actions = new List<AuthoredAction> { new AuthoredAction { kind = ActionKind.StartTimer,referenceId = "reaction-delay",duration = 1 } } });
            chain.rules.Add(new AuthoredRule { id = "timer-changes-receiver",trigger = new AuthoredTrigger { kind = PuzzleEventKind.TimerElapsed,timerId = "reaction-delay" },
                actions = new List<AuthoredAction> { Action(ActionKind.SetState,"receiver",text:"done") } });
            chain.rules.Add(new AuthoredRule { id = "receiver-reveals-symbol",trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged,entityId = "receiver",stateName = "done" },
                actions = new List<AuthoredAction> { Action(ActionKind.RevealEntity,"clue-C"),Action(ActionKind.RevealSymbol,reference:"C"),Action(ActionKind.RequestFeedback,"clue-C",text:"chain-reveal") } });
            var paths = new[] { Save(assembly),Save(sequence),Save(chain) }; AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.OpenScene(FoundationTools.ScenePath);
            var controller = UnityEngine.Object.FindAnyObjectByType<GameplayController>(); var so = new SerializedObject(controller); var levels = so.FindProperty("developmentLevels");
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path); var found = false;
                for (var i = 0; i < levels.arraySize; i++) if (levels.GetArrayElementAtIndex(i).objectReferenceValue == asset) found = true;
                if (!found) { var index = levels.arraySize++; levels.GetArrayElementAtIndex(index).objectReferenceValue = asset; }
            }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorSceneManager.SaveScene(scene);
        }
        private static string Save(Fixture data)
        {
            var path = "Assets/Naghsh/Content/Levels/" + data.levelId + ".asset"; if (File.Exists(path)) return path;
            var asset = ScriptableObject.CreateInstance<LevelAsset>(); JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data),asset);
            asset.CreateDefinition(); AssetDatabase.CreateAsset(asset,path); return path;
        }
    }
}
