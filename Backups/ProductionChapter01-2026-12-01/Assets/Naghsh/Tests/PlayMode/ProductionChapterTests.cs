using System.Collections;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Naghsh.Tests
{
    // Production chapter coverage: shared HUD, answer submission, clue revelation through the real
    // simulation, reset, progression and separation from the development fixtures.
    public sealed class ProductionChapterTests
    {
        private GameplayController controller;
        private ProductionHud hud;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ProductionChapterTestAccess.Reset();
            yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity", LoadSceneMode.Single);
            yield return null;
            controller = Object.FindAnyObjectByType<GameplayController>();
            Assert.IsNotNull(controller);
            hud = controller.Hud;
            Assert.IsNotNull(hud, "The production HUD is built with the shared scene.");
        }

        private void StepLiquids(int steps)
        {
            var definition = controller.Session.Definition.PhysicsWorld;
            for (var i = 0; i < steps; i++)
            {
                if (controller.PhysicsAdapter != null) controller.PhysicsAdapter.Step(definition.TimeStep);
                else controller.Session.Liquids.Step(definition.TimeStep);
                ((ManualGameplayClock)controller.Session.Clock).Advance(definition.TimeStep);
                Tick();
            }
            Assert.IsFalse(controller.Session.Liquids.Faulted, controller.Session.Liquids.Diagnostic);
        }

        private void Tick()
        {
            controller.Session.ProcessRules();
            controller.RefreshEntities();
        }

        [UnityTest]
        public IEnumerator ChapterStartsOnTheFirstProductionLevelWithTheSharedInterface()
        {
            Assert.AreEqual(5, controller.ProductionLevelCount);
            Assert.IsTrue(controller.IsProductionLevel);
            Assert.AreEqual("chapter-01-shadow", controller.Session.State.LevelId);
            Assert.AreEqual(0, controller.ProductionIndex);
            Assert.IsTrue(hud.gameObject.activeSelf);
            Assert.AreEqual(1, hud.SlotViewCount, "One answer slot is authored for the shadow level.");
            Assert.AreEqual(6, hud.BankViewCount, "The chapter bank offers six authored glyphs.");
            Assert.IsNotNull(hud.Answer);
            Assert.IsFalse(controller.Session.State.Status == LevelStatus.Completed);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AllFiveProductionLevelsLoadWithoutRuleOrSystemFaults()
        {
            for (var i = 0; i < controller.ProductionLevelCount; i++)
            {
                controller.LoadProductionLevel(i);
                yield return null;
                Tick();
                Assert.IsTrue(controller.IsProductionLevel);
                Assert.AreEqual(i, controller.ProductionIndex);
                Assert.Greater(controller.EntityViewCount, 0);
                Assert.IsFalse(controller.Session.Rules.Faulted, "Rules faulted on " + controller.Session.State.LevelId);
                Assert.IsFalse(controller.Session.Optics.Faulted, "Optics faulted on " + controller.Session.State.LevelId);
                Assert.IsFalse(controller.Session.Liquids.Faulted, "Liquids faulted on " + controller.Session.State.LevelId);
                Assert.IsFalse(controller.Session.Liquids.HasContent && controller.Session.Liquids.ConservationError > 1e-6);
            }
        }

        [UnityTest]
        public IEnumerator NudgingTheLampRevealsTheShadowGlyphWithoutCompletingTheLevel()
        {
            Assert.IsTrue(controller.Session.Interactions.MoveEntity("lamp", -260f, 250f));
            Tick();
            Assert.IsFalse(controller.Session.State.Entities["clue"].Visible, "An arbitrary lamp height leaves the pattern unread.");
            Assert.IsTrue(controller.Session.Interactions.MoveEntity("lamp", -260f, 60f));
            Tick();
            Assert.Contains("glyph-wave", controller.Session.State.RevealedSymbols.ToList());
            Assert.IsTrue(controller.Session.State.Entities["clue"].Visible);
            Assert.AreNotEqual(LevelStatus.Completed, controller.Session.State.Status, "A revealed clue never completes the level.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CompleteTileAssemblyRevealsTheStarAndAnswerSubmissionCompletes()
        {
            controller.LoadProductionLevel(1);
            yield return null;
            Tick();
            var targets = new[] { new Vector2(-75, 135), new Vector2(75, 135), new Vector2(-75, -15), new Vector2(75, -15) };
            for (var i = 0; i < 4; i++)
            {
                var id = "shard-" + i;
                Assert.IsTrue(controller.Session.Interactions.RotateEntity(id, 0f), "Rotation must reach the authored angle.");
                Assert.IsTrue(controller.Session.Interactions.MoveEntity(id, targets[i].x, targets[i].y), "Drag must reach the socket.");
                Assert.IsTrue(controller.Session.Interactions.SnapEntity(id, "tile-" + i), "Shard " + i + " must snap.");
                Tick();
            }
            Assert.Contains("glyph-star", controller.Session.State.RevealedSymbols.ToList());
            Assert.AreNotEqual(LevelStatus.Completed, controller.Session.State.Status);
            hud.Answer.Place("glyph-wave");
            hud.Submit();
            yield return null;
            Assert.AreNotEqual(LevelStatus.Completed, controller.Session.State.Status, "An incorrect answer must not complete the level.");
            hud.Answer.Clear();
            hud.Answer.Place("glyph-star");
            hud.Submit();
            yield return null;
            Assert.AreEqual(LevelStatus.Completed, controller.Session.State.Status);
            Assert.IsTrue(hud.Progress.IsCompleted(1), "Answer submission records local progression.");
            Assert.IsTrue(hud.IsCompleting);
        }

        [UnityTest]
        public IEnumerator WrongAnswerKeepsCluesAndResetRestoresPuzzleAndAnswerState()
        {
            controller.LoadProductionLevel(1);
            yield return null;
            Tick();
            controller.Session.Interactions.RotateEntity("shard-0", 0f);
            controller.Session.Interactions.MoveEntity("shard-0", -75, 135);
            controller.Session.Interactions.SnapEntity("shard-0", "tile-0");
            Tick();
            hud.Answer.Place("glyph-knot");
            hud.Submit();
            yield return null;
            Assert.AreNotEqual(LevelStatus.Completed, controller.Session.State.Status);
            Assert.AreEqual(1, hud.Answer.IncorrectSubmissions);
            Assert.AreEqual("tile-0", controller.Session.State.Entities["shard-0"].SnapTargetId, "A wrong answer does not undo the puzzle.");
            controller.ResetLevel();
            Tick();
            Assert.That(string.IsNullOrEmpty(controller.Session.State.Entities["shard-0"].SnapTargetId), Is.True);
            Assert.IsTrue(hud.Answer.IsEmpty, "Reset restores the authored answer state.");
            Assert.That(controller.Session.State.Entities["shard-0"].Rotation, Is.EqualTo(180f).Within(.01f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator WindClearsTheLeavesThroughThePhysicsFieldAndRevealsTheInscription()
        {
            controller.LoadProductionLevel(2);
            yield return null;
            Tick();
            Assert.IsEmpty(controller.Session.State.RevealedSymbols);
            controller.Session.Interactions.ToggleEntity("fan");
            Tick();
            Assert.IsTrue(controller.Session.Environment.Fields["wind"].Enabled);
            for (var step = 0; step < 600 && !controller.Session.State.Entities["clue"].Visible; step++)
            {
                controller.PhysicsAdapter.Step(controller.Session.Definition.PhysicsWorld.TimeStep);
                ((ManualGameplayClock)controller.Session.Clock).Advance(controller.Session.Definition.PhysicsWorld.TimeStep);
                Tick();
            }
            Assert.IsTrue(controller.Session.State.Entities["clue"].Visible, "The wind must physically sweep every leaf off the stone.");
            CollectionAssert.Contains(controller.Session.State.RevealedSymbols.ToList(), "glyph-seed");
            CollectionAssert.Contains(controller.Session.State.RevealedSymbols.ToList(), "glyph-gate");
            yield return null;
        }

        [UnityTest]
        public IEnumerator OrosiFiltersAndMirrorLightTheRosetteThroughTheOpticalSolver()
        {
            controller.LoadProductionLevel(3);
            yield return null;
            Tick();
            Assert.IsFalse(controller.Session.Optics.Receivers["rosette-receiver"].Activated);
            controller.Session.Interactions.MoveEntity("amber-pane", -100, 120);
            Assert.IsTrue(controller.Session.Interactions.SnapEntity("amber-pane", "glass-sun"));
            controller.Session.Interactions.MoveEntity("leaf-pane", 60, 120);
            Assert.IsTrue(controller.Session.Interactions.SnapEntity("leaf-pane", "glass-leaf"));
            Tick();
            Assert.IsTrue(controller.Session.State.Entities["clue"].Visible, "Two stacked filters and the mirror must light the rosette.");
            Assert.Contains("glyph-eye", controller.Session.State.RevealedSymbols.ToList());
            Assert.That(controller.Session.Optics.Receivers["rosette-receiver"].Color.G, Is.GreaterThan(.9));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CisternRequiresBothValveAndSpringToFloatTheBoat()
        {
            controller.LoadProductionLevel(4);
            yield return null;
            Tick();
            controller.Session.Interactions.ToggleEntity("valve-handle");
            StepLiquids(400);
            Assert.IsFalse(controller.Session.State.Entities["clue"].Visible, "The basin alone cannot lift the boat.");
            controller.Session.Interactions.ToggleEntity("spring-tap");
            for (var i = 0; i < 12 && !controller.Session.State.Entities["clue"].Visible; i++) StepLiquids(100);
            Assert.IsTrue(controller.Session.State.Entities["clue"].Visible, "Rising water must lift the buoyant boat.");
            Assert.That(controller.Session.Liquids.ConservationError, Is.EqualTo(0).Within(1e-6));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DevelopmentFixturesStayReachableAndSeparateFromProductionProgression()
        {
            Assert.IsTrue(controller.IsProductionLevel);
            controller.LoadLevel(0); // The development entry point stays explicitly reachable.
            yield return null;
            Assert.IsFalse(controller.IsProductionLevel);
            Assert.AreEqual("dev-shapes-01", controller.Session.State.LevelId);
            Assert.AreEqual(2, controller.EntityViewCount);
            Assert.IsFalse(hud.gameObject.activeSelf, "Development levels hide the production interface.");
            Assert.AreEqual(5, controller.ProductionLevelCount, "Production levels never enter the development catalog.");
            Assert.AreEqual(25, controller.FullDevelopmentLevelCount);
            controller.EnterProductionChapter();
            yield return null;
            Assert.IsTrue(controller.IsProductionLevel);
            Assert.IsTrue(hud.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ChapterOverlayListsEveryLevelAndResumesThePuzzle()
        {
            hud.OpenChapter();
            yield return null;
            Assert.IsTrue(hud.ChapterOpen);
            Assert.IsTrue(controller.Session.IsPaused, "The chapter screen pauses simulation behind it.");
            hud.CloseChapter();
            yield return null;
            Assert.IsFalse(hud.ChapterOpen);
            Assert.IsFalse(controller.Session.IsPaused);
        }
    }

    internal static class ProductionChapterTestAccess
    {
        public static void Reset()
        {
            PlayerPrefs.DeleteKey(ProductionProgress.DefaultKey);
            PlayerPrefs.Save();
        }
    }
}
