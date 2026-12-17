using System.Collections;
using System.IO;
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
    public sealed class GardenPlayTests
    {
        private GameplayController game;
        private int old;
        private bool saved;
        const string Key=ProductionProgress.DefaultKey;
        static void Click(string name)=>GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        [SetUp] public void Save()
        {
            saved=PlayerPrefs.HasKey(Key);
            old=PlayerPrefs.GetInt(Key);
        }

        [TearDown] public void Restore()
        {
            if(saved)PlayerPrefs.SetInt(Key,old);
            else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            ProductionLaunch.Clear();
        }

        private IEnumerator StartGame(int mask=1)
        {
            PlayerPrefs.SetInt(Key,mask);
            PlayerPrefs.Save();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<MenuController>();
            Assert.AreEqual(2,menu.Catalog.Count);
            menu.OpenLevels();
            Assert.AreEqual(mask!=0,GameObject.Find("Level 2").GetComponent<Button>().interactable);
            if(mask==0)
            {
                menu.LaunchLevel(1);
                Assert.IsFalse(ProductionLaunch.HasRequest);
            }
            menu.CloseToMain();
            Click("Play");
            yield return null;
            yield return null;
            game=Object.FindAnyObjectByType<GameplayController>();
            Assert.AreEqual(mask==0?"press-cloth":"garden-night",game.Session.Definition.Id);
            Assert.AreEqual(3,game.Hud.Hints.Count);
        }

        [UnityTest] public IEnumerator LocksAndReplay()
        {
            yield return StartGame(0);
            game.Hud.OpenChapter();
            Assert.IsFalse(GameObject.Find("Chapter Level 2").GetComponent<Button>().interactable);
            game.Hud.CloseChapter();
            game.LoadProductionLevel(1);
            Assert.AreEqual(0,game.ProductionIndex);
            yield return StartGame(3);
            game.Hud.OpenChapter();
            Click("Chapter Level 1");
            yield return null;
            Assert.AreEqual("press-cloth",game.Session.Definition.Id);
            Assert.AreEqual(3,new ProductionProgress().Mask);
        }

        void Drag(int index,float y)
        {
            var id="lamp"+index;
            var s=game.Session.State.Entities[id];
            float x=s.X;
            var input=game.Session.Interactions;
            Assert.IsTrue(input.PointerDown(id,new PointerSample(1,x,s.Y,0)));
            Assert.IsTrue(input.PointerMove(new PointerSample(1,x+32,y,.3)));
            Assert.IsTrue(input.PointerUp(new PointerSample(1,x+32,y,.4)));
            Assert.AreEqual(x,s.X);
            game.Session.ProcessRules();
        }

        void WaitForLight(double time=.65)
        {
            ((ManualGameplayClock)game.Session.Clock).Advance(time);
            game.Session.ProcessRules();
            game.Session.ProcessRules();
            Assert.IsFalse(game.Session.Optics.Faulted);
        }

        [UnityTest] public IEnumerator WrongMixInterruptionAndReset()
        {
            yield return StartGame();
            Assert.IsEmpty(game.Session.State.RevealedSymbols);
            Drag(0,171); Drag(1,171); WaitForLight();
            Assert.IsFalse(game.Session.State.Entities["bloom0"].Visible);
            Drag(1,0); Drag(2,171); WaitForLight(.22);
            Drag(2,0); WaitForLight();
            Assert.IsFalse(game.Session.State.Entities["bloom0"].Visible);
            Drag(2,171); WaitForLight();
            Assert.IsTrue(game.Session.State.Entities["bloom0"].Visible);
            Click("Production Reset");
            Assert.IsFalse(game.Session.State.Entities["bloom0"].Visible);
            Assert.AreEqual(-109,game.Session.State.Entities["lamp0"].Y);
            Assert.IsTrue(game.Hud.Answer.IsEmpty);
            Assert.AreEqual(1,new ProductionProgress().Mask);
        }

        [UnityTest] public IEnumerator ViewportDrag()
        {
            yield return StartGame();
            Canvas.ForceUpdateCanvases();
            var view=game.GetEntityView("lamp2");
            var point=RectTransformUtility.WorldToScreenPoint(null,view.transform.position);
            var data=new PointerEventData(EventSystem.current){position=point,pointerId=12};
            Assert.AreSame(view,game.PointerInput.ResolveTopEntity(data));
            game.PointerInput.OnPointerDown(data);
            data.position+=Vector2.up*40*game.Hud.GetComponentInParent<Canvas>().scaleFactor;
            game.PointerInput.OnDrag(data);
            game.PointerInput.OnPointerUp(data);
            Assert.That(game.Session.State.Entities["lamp2"].Y,Is.EqualTo(40).Within(.1));
        }

        [UnityTest] public IEnumerator TouchMovesLampAlongChain()
        {
            var update = InputSystem.settings.updateMode;
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            Touchscreen touch = null;
            try
            {
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                touch = InputSystem.AddDevice<Touchscreen>();
                yield return StartGame();
                InputSystem.Update();
                yield return null;
                Canvas.ForceUpdateCanvases();
                var point=RectTransformUtility.WorldToScreenPoint(null,game.GetEntityView("lamp2").transform.position);
                var scale=game.Hud.GetComponentInParent<Canvas>().scaleFactor;
                void Finger(UnityEngine.InputSystem.TouchPhase phase, Vector2 position)
                {
                    InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,position=position,phase=phase});
                    InputSystem.Update();
                }
                Finger(UnityEngine.InputSystem.TouchPhase.Began,point);
                yield return null; yield return null;
                Assert.AreEqual("lamp2",game.Session.Interactions.ActiveEntityId);
                point+=new Vector2(30,60)*scale;
                Finger(UnityEngine.InputSystem.TouchPhase.Moved,point);
                yield return null; yield return null;
                Finger(UnityEngine.InputSystem.TouchPhase.Ended,point);
                yield return null; yield return null;
                var lamp=game.Session.State.Entities["lamp2"];
                Assert.AreEqual(48,lamp.X);
                Assert.That(lamp.Y,Is.EqualTo(60).Within(.1));
                Assert.IsNull(game.Session.Interactions.ActiveEntityId);
            }
            finally
            {
                if (touch != null && touch.added) InputSystem.RemoveDevice(touch);
                InputSystem.settings.updateMode=update;
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
            }
        }

        void Submit(params string[] ids)
        {
            foreach(var id in ids) Click("Bank "+id);
            Click("Production Submit");
        }

        [UnityTest] public IEnumerator GardenJourney()
        {
            yield return StartGame();
            Capture("01-arrival");
            Capture("01-tall",1560);
            Submit("eye","flower","moon","seed");
            Assert.IsFalse(game.Hud.IsCompleting);
            Click("Production Clear");
            int sounds=0;
            game.FeedbackRequested+=request=>{
                if(request.RequestKind!=PresentationRequestKind.Sound)return;
                Assert.IsNotNull(Resources.Load<AudioClip>("NaghshSounds/"+request.RequestId));
                sounds++;
            };
            Drag(2,166);
            yield return null;
            Capture("02-light");
            Drag(0,178); WaitForLight();
            yield return null;
            Capture("03-opening");
            Drag(2,64); Drag(1,56); WaitForLight();
            Drag(1,-50); Drag(0,-42); WaitForLight();
            Assert.IsEmpty(game.Session.State.RevealedSymbols);
            Drag(0,-150); Drag(1,-167); Drag(2,-154); WaitForLight();
            yield return null;
            Assert.AreEqual(4,sounds);
            Assert.AreEqual(4,game.Session.State.RevealedSymbols.Count);
            Assert.AreEqual(LevelStatus.Started,game.Session.State.Status);
            Capture("04-revelation");
            Submit("seed","moon","flower","eye");
            Assert.AreEqual(1,game.Hud.Answer.IncorrectSubmissions);
            Assert.AreEqual(1,new ProductionProgress().Mask);
            Click("Production Clear");
            Submit("eye","flower","moon","seed");
            Assert.AreEqual(LevelStatus.Completed,game.Session.State.Status);
            Assert.AreEqual(3,new ProductionProgress().Mask);
            yield return null;
            Capture("05-complete");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<MenuController>());
            Assert.AreEqual(3,new ProductionProgress().Mask);
        }
        private void Capture(string name,int height=1280)
        {
            if(System.Environment.GetEnvironmentVariable("NAGHSH_GARDEN_CAPTURE")!="1")return;
            game.RefreshEntities();
            var canvas=game.Hud.GetComponentInParent<Canvas>().rootCanvas;
            var scaler=canvas.GetComponent<CanvasScaler>();
            var camera=new GameObject("Capture Camera").AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            var rt=RenderTexture.GetTemporary(720,height,24);
            var active=RenderTexture.active;
            var tex=new Texture2D(720,height,TextureFormat.RGB24,false);
            var scale=canvas.scaleFactor;
            try
            {
                scaler.enabled=false;
                camera.targetTexture=rt;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                canvas.scaleFactor=1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,720,height),0,0);
                tex.Apply();
                Directory.CreateDirectory("Docs/Garden");
                File.WriteAllBytes("Docs/Garden/"+name+".png",tex.EncodeToPNG());
            }
            finally
            {
                canvas.worldCamera=null;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.scaleFactor=scale;
                scaler.enabled=true;
                RenderTexture.active=active;
                camera.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(camera.gameObject);
                Object.Destroy(tex);
            }
        }
    }
}
