using System;
using System.Linq;
using Naghsh.Engine;
using Naghsh.Content;
using NUnit.Framework;
using UnityEngine;

namespace Naghsh.Tests
{
    public sealed class SessionTests
    {
        private static LevelDefinition Level(string id = "test", EntityDefinition[] entities = null, AnswerDefinition answer = null) =>
            new LevelDefinition(id, 1, 1, "Test", entities ?? new[] { new EntityDefinition("one", "square", 10, 20) },
                new[] { new SymbolDefinition("a", "A") }, answer ?? new AnswerDefinition(new[] { "a" }));
        private static GameSession Session() { var s = new GameSession(); s.Initialize(); return s; }
        [Test] public void InitializationIsRequiredAndLoadStartsFresh()
        {
            using (var s = new GameSession())
            {
                Assert.Throws<InvalidOperationException>(() => s.Load(Level()));
                s.Initialize(); s.Load(Level()); Assert.AreEqual(LevelStatus.Loaded, s.State.Status);
                s.Start(); Assert.AreEqual(LevelStatus.Started, s.State.Status);
            }
        }
        [Test] public void RuntimeStateIsIsolatedFromDefinitionsAndOtherSessions()
        {
            var definition = Level();
            using (var a = Session()) using (var b = Session())
            {
                a.Load(definition); b.Load(definition); a.State.Entities["one"].X = 99;
                a.State.Entities["one"].Visible = false;
                Assert.AreEqual(10, definition.Entities[0].X); Assert.AreEqual(10, b.State.Entities["one"].X);
                Assert.IsTrue(b.State.Entities["one"].Visible);
            }
        }
        [Test] public void ResetRestoresOriginalStateWithNewInstances()
        {
            using (var s = Session())
            {
                s.Load(Level()); s.Start(); var previous = s.State;
                previous.Entities["one"].X = 99; previous.Entities["one"].Visible = false; s.Complete(); s.Reset();
                Assert.AreNotSame(previous, s.State); Assert.AreEqual(10, s.State.Entities["one"].X);
                Assert.IsTrue(s.State.Entities["one"].Visible); Assert.AreEqual(LevelStatus.Started, s.State.Status);
            }
        }
        [Test] public void DuplicateEntityIdentifiersAreRejected() =>
            Assert.That(LevelValidator.Validate(Level(entities: new[] { new EntityDefinition("x", "a"), new EntityDefinition("x", "b") })),
                Has.Some.Contains("Duplicate entity"));
        [TestCase("")] [TestCase(null)]
        public void MissingLevelIdentifierIsRejected(string id) => Assert.That(LevelValidator.Validate(Level(id)), Has.Some.Contains("Level identifier"));
        [Test] public void EmptyAnswerIsRejected() => Assert.That(LevelValidator.Validate(Level(answer: new AnswerDefinition(Array.Empty<string>()))), Has.Some.Contains("at least one"));
        [Test] public void UnknownAnswerSymbolIsRejected() => Assert.That(LevelValidator.Validate(Level(answer: new AnswerDefinition(new[] { "unknown" }))), Has.Some.Contains("unknown symbol"));
        [Test] public void MissingEntityAssetIdentifierIsRejected() => Assert.That(LevelValidator.Validate(Level(entities: new[] { new EntityDefinition("x", "") })), Has.Some.Contains("asset identifier"));
        [Test] public void MissingAuthoredPrefabIsRejected()
        {
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"levelId\":\"test\",\"displayName\":\"Test\",\"entities\":[{\"id\":\"e\",\"assetId\":\"square\"}],\"symbols\":[{\"id\":\"a\",\"displayText\":\"A\"}],\"answerSymbolIds\":[\"a\"]}", asset);
                Assert.That(Assert.Throws<ArgumentException>(() => asset.CreateDefinition()).Message, Does.Contain("missing its prefab"));
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }
        [Test] public void CompletionIsEmittedOncePerAttempt()
        {
            using (var s = Session())
            {
                var count = 0; s.EventRaised += e => { if (e.Kind == PuzzleEventKind.Completed) { count++; s.Complete(); } };
                s.Load(Level()); s.Start(); Assert.IsTrue(s.Complete()); Assert.IsFalse(s.Complete()); Assert.AreEqual(1, count);
                s.Reset(); s.Complete(); Assert.AreEqual(2, count);
            }
        }
        [Test] public void SwitchingUnloadsAndInvalidReplacementPreservesState()
        {
            using (var s = Session())
            {
                var unloads = 0; s.EventRaised += e => { if (e.Kind == PuzzleEventKind.Unloaded) unloads++; };
                s.Load(Level()); var previous = s.State;
                Assert.Throws<ArgumentException>(() => s.Load(Level(""))); Assert.AreSame(previous, s.State);
                s.Load(Level("second")); Assert.AreNotSame(previous, s.State); Assert.AreEqual(1, unloads);
                s.Unload(); Assert.IsNull(s.State); Assert.IsNull(s.Definition); Assert.AreEqual(2, unloads);
            }
        }
        [Test] public void DefinitionCopiesInputCollections()
        {
            var entities = new[] { new EntityDefinition("one", "square") }; var d = Level(entities: entities);
            entities[0] = new EntityDefinition("changed", "square"); Assert.AreEqual("one", d.Entities[0].Id);
        }
    }
}
