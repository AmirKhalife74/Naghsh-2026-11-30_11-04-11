using System.Collections.Generic;
using Naghsh.Content;
using Naghsh.Engine;
using NUnit.Framework;

namespace Naghsh.Tests
{
    // Domain coverage for the shared answer/hint/progression layer added for the production chapter.
    public sealed class AnswerSystemTests
    {
        private static LevelDefinition Level(bool ordered = true, params string[] answer)
            => new LevelDefinition("answer-test", 1, 1, "Answer Test",
                new[] { new EntityDefinition("a", "a") },
                new[] { new SymbolDefinition("one", "1"), new SymbolDefinition("two", "2"), new SymbolDefinition("three", "3") },
                new AnswerDefinition(answer, ordered));

        [Test]
        public void PlaceRemoveAndClearKeepSlotsWithinTheAuthoredAnswer()
        {
            var session = new AnswerSession(Level(true, "one", "two"));
            Assert.AreEqual(2, session.SlotCount);
            Assert.IsTrue(session.Place("one"));
            Assert.IsTrue(session.Place("two"));
            Assert.IsFalse(session.Place("three"), "A full answer rejects further symbols.");
            Assert.IsFalse(session.Place("unknown"), "Symbols outside the level are rejected.");
            Assert.IsTrue(session.RemoveAt(0));
            Assert.AreEqual("two", session.Selected[0]);
            Assert.IsTrue(session.Clear());
            Assert.IsTrue(session.IsEmpty);
            Assert.IsFalse(session.RemoveLast());
        }

        [Test]
        public void OrderedAnswersCompareSlotBySlotAndUnorderedAnswersCompareAsMultiset()
        {
            var ordered = new AnswerSession(Level(true, "one", "two"));
            ordered.Place("two"); ordered.Place("one");
            Assert.AreEqual(AnswerVerdict.Incorrect, ordered.Evaluate());
            var unordered = new AnswerSession(Level(false, "one", "two"));
            unordered.Place("two"); unordered.Place("one");
            Assert.AreEqual(AnswerVerdict.Correct, unordered.Evaluate());
        }

        [Test]
        public void IncompleteAndWrongSubmissionsDoNotCompleteAndKeepTheSelection()
        {
            var session = new AnswerSession(Level(true, "one"));
            Assert.AreEqual(AnswerVerdict.Incomplete, session.Submit());
            Assert.AreEqual(0, session.Submissions);
            session.Place("three");
            Assert.AreEqual(AnswerVerdict.Incorrect, session.Submit());
            Assert.AreEqual(1, session.IncorrectSubmissions);
            Assert.AreEqual("three", session.Selected[0], "An incorrect answer keeps what the player entered.");
            Assert.IsFalse(session.Solved);
        }

        [Test]
        public void SolvedAnswerIsIdempotentSoCompletionCannotFireTwice()
        {
            var session = new AnswerSession(Level(true, "one"));
            session.Place("one");
            Assert.AreEqual(AnswerVerdict.Correct, session.Submit());
            Assert.IsTrue(session.Solved);
            Assert.AreEqual(AnswerVerdict.Correct, session.Submit());
            Assert.AreEqual(1, session.Submissions);
            Assert.IsFalse(session.Place("two"), "A solved answer is frozen until reset.");
            session.Reset();
            Assert.IsFalse(session.Solved);
            Assert.IsTrue(session.IsEmpty);
        }

        [Test]
        public void HintsAreRevealedOneStepAtATimeAndNeverRepeat()
        {
            var level = new LevelDefinition("hint-test", 1, 1, "Hints",
                new[] { new EntityDefinition("a", "a") }, new[] { new SymbolDefinition("one", "1") },
                new AnswerDefinition(new[] { "one" }), hints: new[]
                {
                    new HintDefinition("h1", "First"), new HintDefinition("h2", "Second"), new HintDefinition("h3", "Third")
                });
            var hints = new HintSequence(level);
            Assert.AreEqual(3, hints.Count);
            Assert.IsNull(hints.Current);
            Assert.AreEqual("First", hints.Next().Text);
            Assert.AreEqual("Second", hints.Next().Text);
            Assert.AreEqual("Third", hints.Next().Text);
            Assert.IsNull(hints.Next());
            Assert.IsFalse(hints.HasMore);
            hints.Reset();
            Assert.AreEqual("First", hints.Next().Text);
        }

        [Test]
        public void ProgressContinuesFromTheFirstUnfinishedLevelAndPersists()
        {
            var store = new MemoryStore();
            var progress = new ProductionProgress(store, "chapter-test");
            Assert.AreEqual(0, progress.FirstUnfinished(5));
            Assert.IsTrue(progress.MarkCompleted(0));
            Assert.IsFalse(progress.MarkCompleted(0), "Repeating a completion does not rewrite the save.");
            Assert.AreEqual(1, progress.FirstUnfinished(5));
            Assert.AreEqual(1, progress.CompletedCount(5));
            var reloaded = new ProductionProgress(store, "chapter-test");
            Assert.IsTrue(reloaded.IsCompleted(0));
            Assert.AreEqual(1, reloaded.FirstUnfinished(5));
            reloaded.MarkCompleted(1); reloaded.MarkCompleted(2); reloaded.MarkCompleted(3); reloaded.MarkCompleted(4);
            Assert.AreEqual(4, reloaded.FirstUnfinished(5), "A finished chapter returns the last level for replay.");
            reloaded.Clear();
            Assert.AreEqual(0, reloaded.FirstUnfinished(5));
        }

        [Test]
        public void LevelsWithoutHintsReportNoHintSteps()
        {
            var hints = new HintSequence(Level(true, "one"));
            Assert.AreEqual(0, hints.Count);
            Assert.IsFalse(hints.HasMore);
            Assert.IsNull(hints.Next());
        }

        [TestCase(0,0)]
        [TestCase(1,1)]
        [TestCase(31,1)]
        [TestCase(2,0)]
        public void LegacySlotsDoNotCompleteNewPuzzles(int legacy, int carried)
        {
            var store = new MemoryStore();
            store.Write(ProductionProgress.LegacyKey, legacy);
            var save = new ProductionProgress(store);
            Assert.AreEqual(carried, save.Mask);
            Assert.AreEqual(carried, save.FirstUnfinished(2));
            Assert.AreEqual(carried == 1, save.IsUnlocked(1));
            Assert.IsFalse(save.IsCompleted(1));
            save.MarkCompleted(0);
            Assert.IsTrue(new ProductionProgress(store).IsUnlocked(1));
            save.MarkCompleted(1);
            Assert.AreEqual(3, new ProductionProgress(store).Mask);
            Assert.AreEqual(legacy, store.Read(ProductionProgress.LegacyKey, -1));
            save.Clear();
            Assert.AreEqual(0, new ProductionProgress(store).Mask);
            Assert.AreEqual(legacy, store.Read(ProductionProgress.LegacyKey, -1));
        }

        private sealed class MemoryStore : IProgressStore
        {
            private readonly Dictionary<string, int> values = new Dictionary<string, int>();
            public int Read(string key, int fallback) => values.TryGetValue(key, out var value) ? value : fallback;
            public void Write(string key, int value) => values[key] = value;
            public void Delete(string key) => values.Remove(key);
        }
    }
}
