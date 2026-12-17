using System.Collections;
using Naghsh.Engine;
using Naghsh.Content;
using System.Collections.Generic;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
namespace Naghsh.Tests
{
    public sealed class PhysicsFixtureTests
    {
        private GameplayController controller;
        [UnitySetUp]public IEnumerator Setup()
        {yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single);yield return null;controller=Object.FindAnyObjectByType<GameplayController>();controller.SendMessage("OnApplicationFocus",true);controller.SendMessage("OnApplicationPause",false);}
        private void Steps(int count)
        {for(var i=0;i<count;i++){var s=controller.Session;controller.PhysicsAdapter.Step(s.Definition.PhysicsWorld.TimeStep);((ManualGameplayClock)s.Clock).Advance(s.Definition.PhysicsWorld.TimeStep);s.Interactions.EvaluateOverlaps();s.ProcessRules();}}
        [UnityTest]public IEnumerator GravityFixtureRevealsThroughNativeTriggerAndSynchronizesUi()
        {
            controller.LoadLevel(8);yield return null;var s=controller.Session;
            s.Interactions.MoveEntity("ball",280,180);s.Interactions.MoveEntity("ball",280,-190);s.Interactions.MoveEntity("ball",230,-190);Steps(5);yield return null;
            Assert.Contains("D",s.State.RevealedSymbols);Assert.IsTrue(s.State.Entities["ball"].Locked);Assert.IsTrue(controller.GetEntityView("clue-D").gameObject.activeSelf);
            Assert.That(((RectTransform)controller.GetEntityView("ball").transform).anchoredPosition.y,Is.EqualTo(s.State.Entities["ball"].Y).Within(.01));
        }
        [UnityTest]public IEnumerator PressurePlateRejectsLightAndAcceptsHeavyMass()
        {
            controller.LoadLevel(9);yield return null;Steps(120);var s=controller.Session;Assert.IsEmpty(s.State.RevealedSymbols);
            s.Interactions.MoveEntity("light",-200,0);s.Interactions.MoveEntity("light",110,0);s.Interactions.MoveEntity("light",110,-190);Steps(20);
            Assert.IsTrue(s.Physics.Contacts.Inside("light","plate"));Assert.IsEmpty(s.State.RevealedSymbols);
            s.Interactions.MoveEntity("heavy",-80,0);s.Interactions.MoveEntity("heavy",200,0);s.Interactions.MoveEntity("heavy",200,-190);Steps(20);yield return null;
            Assert.Contains("E",s.State.RevealedSymbols);Assert.AreEqual("active",s.State.Entities["plate"].LogicalState);Assert.IsTrue(controller.GetEntityView("clue-E").gameObject.activeSelf);
            controller.ResetLevel();Assert.AreEqual(3,controller.Session.State.PhysicsBodies["heavy"].Mass);Assert.IsEmpty(controller.Session.State.RevealedSymbols);
        }
        [UnityTest]public IEnumerator DominoImpulseProducesPhysicalChainAndAuthoredReveal()
        {
            controller.LoadLevel(10);yield return null;Steps(60);var s=controller.Session;
            s.Publish(new EntityTappedEvent(s.State.LevelId,"domino-0"),s.Generation);s.ProcessRules();
            for(var i=0;i<600&&s.State.RevealedSymbols.Count==0;i++)Steps(1);
            yield return null;Assert.Contains("F",s.State.RevealedSymbols);Assert.AreEqual(1,s.State.Rules["tip-first-domino"].ExecutionCount);Assert.IsTrue(controller.GetEntityView("clue-F").gameObject.activeSelf);
        }
        [UnityTest]public IEnumerator ResetDuringHeldSimulationAndTransitionsClearAllOwnedWork()
        {
            controller.LoadLevel(8);yield return null;var s=controller.Session;var old=controller.PhysicsAdapter;var generation=s.Generation;
            var e=s.State.Entities["ball"];s.Interactions.PointerDown("ball",new PointerSample(1,e.X,e.Y,0));s.Interactions.PointerMove(new PointerSample(1,e.X+50,e.Y,.1));
            controller.ResetLevel();Assert.AreEqual(0,old.BodyCount);Assert.AreEqual(ActiveGesture.None,s.Interactions.Gesture);Assert.That(s.State.Entities["ball"].Y,Is.EqualTo(180).Within(.01));
            Steps(5);controller.LoadLevel(0);yield return null;Assert.IsNull(controller.PhysicsAdapter);Assert.IsFalse(s.Publish(new PhysicsBodyModeChangedEvent("dev-physics-gravity","ball",PhysicsBodyMode.Dynamic,PhysicsBodyMode.Static),generation));
            Assert.AreEqual(2,controller.EntityViewCount);Assert.AreEqual("dev-shapes-01",s.State.LevelId);
        }
        [UnityTest]public IEnumerator PauseResumeAndPhaseThreeTimerRemainIndependentOfPhysicsScenes()
        {
            controller.LoadLevel(8);yield return null;controller.SendMessage("OnApplicationPause",true);var y=controller.Session.State.Entities["ball"].Y;
            controller.PhysicsAdapter.Advance(50,null);Assert.AreEqual(y,controller.Session.State.Entities["ball"].Y);
            controller.SendMessage("OnApplicationPause",false);controller.PhysicsAdapter.Advance(0,null);Assert.AreEqual(y,controller.Session.State.Entities["ball"].Y);
            controller.LoadLevel(7);yield return null;var s=controller.Session;s.Interactions.ToggleEntity("switch");s.ProcessRules();Assert.AreEqual(1,s.Rules.Scheduler.Count);
            controller.ResetLevel();((ManualGameplayClock)s.Clock).Advance(20);s.ProcessRules();Assert.IsEmpty(s.State.RevealedSymbols);Assert.AreEqual(0,s.Rules.Scheduler.Count);
        }
        [UnityTest]public IEnumerator RenderedPhysicalPointerInputKeepsNativeStateAndUiSynchronized()
        {
            var previous=InputSystem.settings.updateMode;var background=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;Mouse mouse=null;
            try
            {
                InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse=InputSystem.AddDevice<Mouse>();controller.LoadLevel(8);yield return null;
                // Start clear of the inclined collider so contact resolution cannot shift
                // the drag origin between the screen sample and pointer capture.
                controller.Session.Interactions.MoveEntity("ball",-210,70);controller.RefreshEntities();Canvas.ForceUpdateCanvases();
                var point=RectTransformUtility.WorldToScreenPoint(null,controller.GetEntityView("ball").transform.position);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;yield return null;
                Assert.IsTrue(controller.Session.State.PhysicsBodies["ball"].Held);Assert.AreEqual(RigidbodyType2D.Kinematic,controller.PhysicsAdapter.GetBody("ball").bodyType);
                var parent=controller.GetEntityView("ball").transform.parent;point=RectTransformUtility.WorldToScreenPoint(null,parent.TransformPoint(new Vector2(-250,100)));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;yield return null;
                Assert.That(controller.Session.State.Entities["ball"].X,Is.EqualTo(-250).Within(.1));
                Assert.That(controller.PhysicsAdapter.GetBody("ball").position.x*100,Is.EqualTo(-250).Within(.1));
                Assert.That(((RectTransform)controller.GetEntityView("ball").transform).anchoredPosition.x,Is.EqualTo(-250).Within(.1));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;yield return null;
                Assert.IsFalse(controller.Session.State.PhysicsBodies["ball"].Held);Assert.AreEqual(RigidbodyType2D.Dynamic,controller.PhysicsAdapter.GetBody("ball").bodyType);
                Assert.That(controller.PhysicsAdapter.GetBody("ball").linearVelocity.x,Is.EqualTo(0).Within(.01));
            }
            finally
            {if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);InputSystem.settings.updateMode=previous;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editor;}
        }
        [UnityTest]public IEnumerator SimulationCommandsAndResetNeverMutateAuthoredAssets()
        {
            controller.LoadLevel(9);yield return null;var before=new Dictionary<Object,string>();
            foreach(var asset in Resources.FindObjectsOfTypeAll<LevelAsset>())before.Add(asset,JsonUtility.ToJson(asset));
            foreach(var asset in Resources.FindObjectsOfTypeAll<PhysicalMaterialAsset>())before.Add(asset,JsonUtility.ToJson(asset));
            Steps(60);controller.Session.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.SetGravityScale,"heavy",value:.5f));
            controller.Session.Physics.Execute(new PhysicsCommand(PhysicsCommandKind.DisableCollider,"light",colliderId:"shape"));controller.ResetLevel();Steps(10);
            foreach(var pair in before)Assert.AreEqual(pair.Value,JsonUtility.ToJson(pair.Key));
        }
        [UnityTest]public IEnumerator AllElevenFixturesShareSceneAndKeepOriginalCatalogContract()
        {Assert.AreEqual(8,controller.DevelopmentLevelCount);Assert.AreEqual(3,controller.PhysicsLevelCount);Assert.AreEqual(11,controller.TotalDevelopmentLevelCount);for(var i=0;i<11;i++){controller.LoadLevel(i);yield return null;Assert.Greater(controller.EntityViewCount,0);Assert.IsFalse(controller.Session.Rules.Faulted);}}
    }
}
