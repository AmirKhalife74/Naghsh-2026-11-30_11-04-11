using Naghsh.Content;
using Naghsh.Engine;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Naghsh.Tests
{
    public sealed class RuleSerializationTests
    {
        [Test] public void RulesVariablesSequencesAndNestedGroupsSurviveAssetSaveAndReimport()
        {
            const string path = "Assets/__NaghshRuleSerialization.asset";
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            try
            {
                JsonUtility.FromJsonOverwrite(@"{
                    ""levelId"":""serialized"",""displayName"":""Serialized"",
                    ""symbols"":[{""id"":""S"",""displayText"":""S""}],""answerSymbolIds"":[""S""],
                    ""variables"":[{""id"":""count"",""initialValue"":{""type"":1,""integer"":0}}],""timerIds"":[""timer""],
                    ""sequences"":[{""id"":""seq"",""steps"":[{""kind"":1}]}],
                    ""rules"":[{""id"":""persisted"",""trigger"":{""kind"":1},
                        ""conditions"":[{""kind"":0,""children"":[1]},{""kind"":13,""referenceId"":""count"",""number"":0}],
                        ""actions"":[{""kind"":11,""referenceId"":""count"",""value"":{""type"":1,""integer"":3}},
                            {""kind"":17,""referenceId"":""timer"",""duration"":0.5},{""kind"":14,""referenceId"":""S""}]}]
                }",asset);
                // Numeric enum values are asserted below so schema changes cannot silently corrupt this fixture.
                AssetDatabase.CreateAsset(asset,path); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var loaded = AssetDatabase.LoadAssetAtPath<LevelAsset>(path).CreateDefinition();
                Assert.AreEqual("persisted",loaded.Rules[0].Id); Assert.AreEqual(ConditionKind.Integer,loaded.Rules[0].Condition.Children[0].Kind);
                Assert.AreEqual(ActionKind.StartTimer,loaded.Rules[0].Actions[1].Kind); Assert.AreEqual(.5,loaded.Rules[0].Actions[1].Duration);
                using (var s = new GameSession()) { s.Initialize(); s.Load(loaded); s.Start(); s.ProcessRules(); Assert.AreEqual(3,s.State.Variables["count"].Integer); Assert.Contains("S",s.State.RevealedSymbols); }
            }
            finally { AssetDatabase.DeleteAsset(path); if (asset != null && !EditorUtility.IsPersistent(asset)) Object.DestroyImmediate(asset); }
        }
    }
}
