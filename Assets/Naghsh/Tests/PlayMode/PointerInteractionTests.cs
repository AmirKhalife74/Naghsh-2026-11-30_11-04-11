using System.Collections;
using System.Collections.Generic;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Naghsh.Tests
{
    public sealed class PointerInteractionTests
    {
        private Mouse mouse;
        private Touchscreen touch;
        private GameplayController controller;
        private InputSettings.UpdateMode previousUpdateMode;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private void ProcessInput() => InputSystem.Update();
        [UnitySetUp] public IEnumerator SetUp()
        {
            previousUpdateMode = InputSystem.settings.updateMode;
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single);
            yield return null; mouse = InputSystem.AddDevice<Mouse>();
            controller = Object.FindAnyObjectByType<GameplayController>(); Assert.IsNotNull(controller);
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (touch != null && touch.added) InputSystem.RemoveDevice(touch);
            InputSystem.settings.updateMode = previousUpdateMode;
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            yield return null;
        }
        private Vector2 ScreenPoint(string id)
        { controller.RefreshEntities(); Canvas.ForceUpdateCanvases(); return RectTransformUtility.WorldToScreenPoint(null,controller.GetEntityView(id).transform.position); }
        private IEnumerator MouseAt(Vector2 position,bool pressed)
        {
            var state = new MouseState { position = position }; if (pressed) state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,state); ProcessInput(); yield return null; yield return null;
        }
        private Vector2 Offset(Vector2 screen,float x,float y)
        {
            var rect = (RectTransform)controller.GetEntityView(controller.Session.Definition.Entities[0].Id).transform.parent;
            controller.PointerInput.ScreenToPuzzle(screen,null,out var local);
            return RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(local + new Vector2(x,y)));
        }
        [UnityTest] public IEnumerator MouseTapRotatesRenderedEntityAndPreservesAuthoredAssets()
        {
            controller.LoadLevel(3); yield return null;
            var assets = Resources.FindObjectsOfTypeAll<LevelAsset>(); var before = new Dictionary<LevelAsset,string>();
            foreach (var asset in assets) before.Add(asset,JsonUtility.ToJson(asset));
            var point = ScreenPoint("tap-45"); yield return MouseAt(point,true); Assert.AreEqual("tap-45",controller.Session.Interactions.ActiveEntityId);
            yield return MouseAt(point,false); Assert.AreEqual(45,controller.Session.State.Entities["tap-45"].Rotation);
            Assert.That(controller.GetEntityView("tap-45").transform.localEulerAngles.z,Is.EqualTo(45).Within(.01));
            foreach (var pair in before) Assert.AreEqual(pair.Value,JsonUtility.ToJson(pair.Key));
        }
        [UnityTest] public IEnumerator TopmostEntityDragsWithCaptureOutsideItsBounds()
        {
            controller.LoadLevel(4); yield return null;
            var initial = controller.Session.State.Entities["overlap-1"].X;
            var point = ScreenPoint("overlap-1");
            var overlapPoint = Offset(point,-30,0);
            var overlapData = new PointerEventData(EventSystem.current) { position = overlapPoint };
            Assert.AreEqual("overlap-1",controller.PointerInput.ResolveTopEntity(overlapData).EntityId);
            controller.Session.State.Entities["overlap-1"].Visible = false;
            Assert.AreEqual("overlap-0",controller.PointerInput.ResolveTopEntity(overlapData).EntityId);
            controller.Session.State.Entities["overlap-1"].Visible = true;
            var data = new PointerEventData(EventSystem.current) { position = point };
            Assert.AreEqual("overlap-1",controller.PointerInput.ResolveTopEntity(data).EntityId);
            yield return MouseAt(point,true); yield return MouseAt(Offset(point,130,30),true);
            Assert.AreEqual(ActiveGesture.Dragging,controller.Session.Interactions.Gesture);
            Assert.That(controller.Session.State.Entities["overlap-1"].X,Is.EqualTo(initial+130).Within(.1));
            Assert.That(((RectTransform)controller.GetEntityView("overlap-1").transform).anchoredPosition.x,Is.EqualTo(initial+130).Within(.1));
            yield return MouseAt(Offset(point,130,30),false); Assert.AreEqual(ActiveGesture.None,controller.Session.Interactions.Gesture);
        }
        [UnityTest] public IEnumerator ResetDuringMouseGestureDiscardsCaptureAndRestoresViews()
        {
            controller.LoadLevel(4); yield return null; var events = new List<PuzzleEvent>(); controller.Session.EventRaised += events.Add;
            var point = ScreenPoint("overlap-1"); var old = controller.Session.Interactions;
            yield return MouseAt(point,true); yield return MouseAt(Offset(point,70,0),true); Assert.AreEqual(ActiveGesture.Dragging,old.Gesture);
            controller.ResetLevel(); yield return null;
            Assert.AreEqual(ActiveGesture.None,old.Gesture); Assert.AreEqual(ActiveGesture.None,controller.Session.Interactions.Gesture);
            Assert.AreEqual(-20,controller.Session.State.Entities["overlap-1"].X);
            Assert.AreEqual(-20,((RectTransform)controller.GetEntityView("overlap-1").transform).anchoredPosition.x);
            Assert.That(events,Has.Some.TypeOf<InteractionCancelledEvent>()); yield return MouseAt(point,false);
            Assert.AreEqual(-20,controller.Session.State.Entities["overlap-1"].X); controller.Session.EventRaised -= events.Add;
        }
        [UnityTest] public IEnumerator LevelTransitionCancelsActiveGestureWithoutStaleViews()
        {
            controller.LoadLevel(4); yield return null; var point = ScreenPoint("overlap-1"); var old = controller.Session.Interactions;
            yield return MouseAt(point,true); yield return MouseAt(Offset(point,70,0),true);
            Assert.AreEqual(ActiveGesture.Dragging,old.Gesture);
            controller.LoadLevel(3); yield return null;
            Assert.AreEqual(ActiveGesture.None,old.Gesture); Assert.IsFalse(old.MoveEntity("overlap-1",999,0));
            Assert.AreEqual(3,controller.EntityViewCount); Assert.IsNull(controller.GetEntityView("overlap-1"));
            yield return MouseAt(point,false); Assert.AreEqual(0,controller.Session.State.Entities["tap-45"].Rotation);
        }
        [UnityTest] public IEnumerator ForegroundUiBlocksGameplayEvenWhenOverlappingEntity()
        {
            controller.LoadLevel(3); yield return null; var point = ScreenPoint("tap-45");
            var canvas = controller.GetEntityView("tap-45").GetComponentInParent<Canvas>();
            var blocker = new GameObject("Blocking HUD",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));
            var rect = (RectTransform)blocker.transform; rect.SetParent(canvas.transform,false);
            rect.sizeDelta = new Vector2(140,100); rect.position = controller.GetEntityView("tap-45").transform.position;
            var clicks = 0; blocker.GetComponent<Button>().onClick.AddListener(() => clicks++); Canvas.ForceUpdateCanvases();
            yield return null; Canvas.ForceUpdateCanvases();
            Assert.IsNull(controller.PointerInput.ResolveTopEntity(new PointerEventData(EventSystem.current) { position = point }));
            yield return MouseAt(point,true); Assert.IsNull(controller.Session.Interactions.ActiveEntityId);
            yield return MouseAt(point,false); Assert.AreEqual(1,clicks); Assert.AreEqual(0,controller.Session.State.Entities["tap-45"].Rotation);
            Object.Destroy(blocker);
        }
        [UnityTest] public IEnumerator PauseAndFocusLossCancelAndRestoreGesture()
        {
            controller.LoadLevel(4); yield return null; var point = ScreenPoint("overlap-1");
            yield return MouseAt(point,true); yield return MouseAt(Offset(point,70,0),true);
            Assert.AreEqual(ActiveGesture.Dragging,controller.Session.Interactions.Gesture);
            controller.PointerInput.SendMessage("OnApplicationPause",true); yield return null;
            Assert.AreEqual(ActiveGesture.None,controller.Session.Interactions.Gesture); Assert.AreEqual(-20,controller.Session.State.Entities["overlap-1"].X);
            yield return MouseAt(point,false); yield return MouseAt(point,true); yield return MouseAt(Offset(point,70,0),true);
            Assert.AreEqual(ActiveGesture.Dragging,controller.Session.Interactions.Gesture);
            controller.PointerInput.SendMessage("OnApplicationFocus",false); yield return null;
            Assert.AreEqual(ActiveGesture.None,controller.Session.Interactions.Gesture); Assert.AreEqual(-20,controller.Session.State.Entities["overlap-1"].X);
        }
        [UnityTest] public IEnumerator TouchCancellationDoesNotCommitTapOrDrag()
        {
            controller.LoadLevel(4); yield return null; var point = ScreenPoint("overlap-1");
            touch = InputSystem.AddDevice<Touchscreen>();
            InputSystem.QueueStateEvent(touch,new TouchState { touchId = 1,position = point,phase = UnityEngine.InputSystem.TouchPhase.Began });
            ProcessInput(); yield return null; yield return null; Assert.AreEqual("overlap-1",controller.Session.Interactions.ActiveEntityId);
            InputSystem.QueueStateEvent(touch,new TouchState { touchId = 1,position = Offset(point,70,0),phase = UnityEngine.InputSystem.TouchPhase.Moved });
            ProcessInput(); yield return null; yield return null; Assert.AreEqual(ActiveGesture.Dragging,controller.Session.Interactions.Gesture);
            InputSystem.QueueStateEvent(touch,new TouchState { touchId = 1,position = Offset(point,70,0),phase = UnityEngine.InputSystem.TouchPhase.Canceled });
            ProcessInput(); yield return null; yield return null;
            Assert.AreEqual(ActiveGesture.None,controller.Session.Interactions.Gesture); Assert.AreEqual(-20,controller.Session.State.Entities["overlap-1"].X);
        }
        [UnityTest] public IEnumerator AllInteractionFixturesLoadAndConvertCoordinatesWithoutFixedResolution()
        {
            for (var i = 2; i < 5; i++)
            {
                controller.LoadLevel(i); yield return null; Canvas.ForceUpdateCanvases();
                Assert.Greater(controller.EntityViewCount,0);
                var entity = controller.Session.Definition.Entities[0]; var view = controller.GetEntityView(entity.Id);
                var point = RectTransformUtility.WorldToScreenPoint(null,view.transform.position);
                Assert.IsTrue(controller.PointerInput.ScreenToPuzzle(point,null,out var local));
                Assert.That(local.x,Is.EqualTo(controller.Session.State.Entities[entity.Id].X).Within(.01));
                Assert.That(local.y,Is.EqualTo(controller.Session.State.Entities[entity.Id].Y).Within(.01));
            }
        }
    }
}
