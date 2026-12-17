using System.Collections;
using System.Collections.Generic;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Naghsh.Tests
{
    public sealed class RuleFixtureTests
    {
        private GameplayController controller;
        private Mouse mouse;
        private InputSettings.UpdateMode updateMode;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        [UnitySetUp] public IEnumerator Setup()
        {
            updateMode = InputSystem.settings.updateMode; background = InputSystem.settings.backgroundBehavior; editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single); yield return null;
            controller = Object.FindAnyObjectByType<GameplayController>(); controller.SendMessage("OnApplicationFocus",true); controller.SendMessage("OnApplicationPause",false);
            mouse = InputSystem.AddDevice<Mouse>();
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.updateMode = updateMode; InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            yield return null;
        }
        private Vector2 Point(string id)
        { controller.RefreshEntities(); Canvas.ForceUpdateCanvases(); return RectTransformUtility.WorldToScreenPoint(null,controller.GetEntityView(id).transform.position); }
        private Vector2 Position(float x,float y)
        {
            var root = controller.GetEntityView(controller.Session.Definition.Entities[0].Id).transform.parent;
            return RectTransformUtility.WorldToScreenPoint(null,root.TransformPoint(new Vector2(x,y)));
        }
        private IEnumerator MouseAt(Vector2 point,bool down)
        {
            var state = new MouseState { position = point }; if (down) state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,state); InputSystem.Update(); yield return null; yield return null;
        }
        private IEnumerator Tap(string id) { var point = Point(id); yield return MouseAt(point,true); yield return MouseAt(point,false); }
        [UnityTest] public IEnumerator AssembleThroughRenderedPointerInputRevealsSymbolOnceAndLocksPieces()
        {
            controller.LoadLevel(5); yield return null;
            var snapshots = new Dictionary<LevelAsset,string>(); foreach (var asset in Resources.FindObjectsOfTypeAll<LevelAsset>()) snapshots.Add(asset,JsonUtility.ToJson(asset));
            var reveals = 0; var executed = 0; var feedback = 0;
            controller.Session.EventRaised += e => { if (e is SymbolRevealedEvent) reveals++; if (e is RuleExecutedEvent r && r.RuleId == "assemble-and-reveal") executed++; };
            controller.FeedbackRequested += _ => feedback++;
            for (var i = 0; i < 3; i++)
            {
                var id = "piece-"+i; var x = (i-1)*210;
                controller.Session.Interactions.MoveEntity(id,x,0); yield return null;
                if (i == 1) { yield return Tap(id); yield return Tap(id); } else if (i == 2) yield return Tap(id);
                var point = Point(id); yield return MouseAt(point,true); yield return MouseAt(Position(x,120),true); yield return MouseAt(Position(x,120),false);
                Assert.AreEqual("socket-"+i,controller.Session.State.Entities[id].SnapTargetId);
            }
            Assert.AreEqual(1,reveals); Assert.AreEqual(1,executed); Assert.AreEqual(2,feedback);
            Assert.IsTrue(controller.Session.State.Entities["clue-A"].Visible); Assert.IsTrue(controller.GetEntityView("clue-A").gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { "A" },controller.Session.State.RevealedSymbols); Assert.AreEqual(LevelStatus.Started,controller.Session.State.Status);
            for (var i = 0; i < 3; i++) { Assert.IsTrue(controller.Session.State.Entities["piece-"+i].Locked); Assert.IsFalse(controller.GetEntityView("piece-"+i).GetComponent<Graphic>().raycastTarget); }
            StringAssert.Contains("Revealed: A",GameObject.Find("Symbol Bank").GetComponent<Text>().text);
            foreach (var pair in snapshots) Assert.AreEqual(pair.Value,JsonUtility.ToJson(pair.Key));
        }
        [UnityTest] public IEnumerator IncorrectSequenceResetsAndCorrectSequenceOpensLock()
        {
            controller.LoadLevel(6); yield return null;
            yield return Tap("button-0"); Assert.AreEqual(1,controller.Session.State.Sequences["lock-sequence"].Progress);
            yield return Tap("button-1"); Assert.AreEqual(0,controller.Session.State.Sequences["lock-sequence"].Progress);
            foreach (var i in new[] { 0,2,1,3 }) yield return Tap("button-"+i);
            Assert.AreEqual("open",controller.Session.State.Entities["lock"].LogicalState); Assert.IsTrue(controller.GetEntityView("clue-B").gameObject.activeSelf);
            Assert.AreEqual(1,controller.Session.State.Rules["open-sequence-lock"].ExecutionCount); Assert.Contains("B",controller.Session.State.RevealedSymbols);
            controller.ResetLevel(); yield return null; Assert.AreEqual("closed",controller.Session.State.Entities["lock"].LogicalState);
            Assert.AreEqual(0,controller.Session.State.Sequences["lock-sequence"].Progress); Assert.IsFalse(controller.GetEntityView("clue-B").gameObject.activeSelf);
        }
        [UnityTest] public IEnumerator DelayedChainProcessesSecondaryEventsInOrderAndUpdatesPresentation()
        {
            controller.LoadLevel(7); yield return null; var ids = new List<string>(); controller.Session.EventRaised += e => { if (e is RuleExecutedEvent r) ids.Add(r.RuleId); };
            yield return Tap("switch"); Assert.AreEqual("active",controller.Session.State.Entities["relay"].LogicalState);
            Assert.AreEqual(1,controller.Session.Rules.Scheduler.Count); Assert.IsTrue(controller.Session.State.Entities["relay"].InteractionEnabled);
            Assert.AreEqual("waiting",controller.Session.State.Entities["receiver"].LogicalState); Assert.IsFalse(controller.GetEntityView("clue-C").gameObject.activeSelf);
            ((ManualGameplayClock)controller.Session.Clock).Advance(1.1); controller.Session.ProcessRules(); yield return null;
            CollectionAssert.AreEqual(new[] { "switch-activates-relay","relay-starts-delay","timer-changes-receiver","receiver-reveals-symbol" },ids);
            Assert.AreEqual("done",controller.Session.State.Entities["receiver"].LogicalState); Assert.IsTrue(controller.GetEntityView("clue-C").gameObject.activeSelf);
            Assert.Contains("C",controller.Session.State.RevealedSymbols); Assert.AreEqual(1,controller.Session.State.Variables["activations"].Integer);
        }
        [UnityTest] public IEnumerator ResetDuringTimerCancelsOldWorkAndRestoresVariablesCountersAndSymbols()
        {
            controller.LoadLevel(7); yield return null; yield return Tap("switch");
            var old = controller.Session.Rules; var generation = controller.Session.Generation; Assert.AreEqual(1,old.Scheduler.Count);
            controller.ResetLevel(); ((ManualGameplayClock)controller.Session.Clock).Advance(10); controller.Session.ProcessRules(); yield return null;
            Assert.AreEqual(0,old.Scheduler.Count); Assert.AreEqual(0,controller.Session.Rules.Scheduler.Count);
            Assert.IsFalse(controller.Session.Publish(new TimerElapsedEvent("dev-rules-chain","reaction-delay"),generation));
            Assert.AreEqual("off",controller.Session.State.Entities["switch"].LogicalState); Assert.AreEqual(0,controller.Session.State.Variables["activations"].Integer);
            Assert.AreEqual(0,controller.Session.State.Rules["switch-activates-relay"].ExecutionCount); Assert.IsEmpty(controller.Session.State.RevealedSymbols);
            Assert.IsFalse(controller.GetEntityView("clue-C").gameObject.activeSelf);
        }
        [UnityTest] public IEnumerator TransitionDuringRuleActionCancelsRemainingOldActionsAndRejectsOldSessionEvents()
        {
            controller.LoadLevel(7); yield return null; var session = controller.Session; var old = session.Rules; var generation = session.Generation;
            System.Action<PuzzleEvent> transition = null;
            transition = e => { if (e is EntityStateChangedEvent state && state.EntityId == "relay") { session.EventRaised -= transition; controller.LoadLevel(6); } };
            session.EventRaised += transition; yield return Tap("switch");
            Assert.AreEqual("dev-rules-sequence",session.State.LevelId); Assert.AreEqual(0,old.Scheduler.Count); Assert.AreEqual(0,old.QueuedEventCount);
            controller.LoadLevel(7); yield return null;
            Assert.IsFalse(session.Publish(new TimerElapsedEvent("dev-rules-chain","reaction-delay"),generation));
            ((ManualGameplayClock)session.Clock).Advance(10); session.ProcessRules(); yield return null; Assert.IsEmpty(session.State.RevealedSymbols);
        }
        [UnityTest] public IEnumerator SuspendedGameplayTimeDoesNotAdvanceTimers()
        {
            controller.LoadLevel(7); yield return null; yield return Tap("switch"); controller.SendMessage("OnApplicationPause",true);
            ((ManualGameplayClock)controller.Session.Clock).Advance(100); controller.Session.ProcessRules(); yield return null;
            Assert.AreEqual("waiting",controller.Session.State.Entities["receiver"].LogicalState);
            controller.SendMessage("OnApplicationPause",false); controller.Session.ProcessRules(); yield return null;
            Assert.IsEmpty(controller.Session.State.RevealedSymbols);
            ((ManualGameplayClock)controller.Session.Clock).Advance(1.1); controller.Session.ProcessRules(); yield return null; Assert.Contains("C",controller.Session.State.RevealedSymbols);
        }
        [UnityTest] public IEnumerator AllEightFixturesRemainAvailableInOneScene()
        {
            Assert.AreEqual(8,controller.DevelopmentLevelCount);
            for (var i = 0; i < controller.DevelopmentLevelCount; i++) { controller.LoadLevel(i); yield return null; Assert.Greater(controller.EntityViewCount,0); Assert.IsFalse(controller.Session.Rules.Faulted); }
        }
    }
}
