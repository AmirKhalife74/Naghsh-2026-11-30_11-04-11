using System.Collections;
using System.IO;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Naghsh.Tests
{
    public sealed class PressPlayTests
    {
        private GameplayController game;
        private int previous;
        private bool saved;
        private static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        [UnitySetUp] public IEnumerator StartFromMenu()
        {
            saved=PlayerPrefs.HasKey(ProductionProgress.DefaultKey);
            previous=PlayerPrefs.GetInt(ProductionProgress.DefaultKey);
            new ProductionProgress().Clear();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu=Object.FindAnyObjectByType<MenuController>();
            Assert.AreEqual("The Cloth Remembers",menu.Catalog.LevelAt(0).CreateDefinition().DisplayName);
            Click("Play");
            yield return null;
            yield return null;
            game=Object.FindAnyObjectByType<GameplayController>();
            Assert.IsTrue(game.IsProductionLevel);
            Assert.AreEqual("press-cloth",game.Session.Definition.Id);
            Assert.AreEqual(3,game.Hud.Hints.Count);
            Assert.AreEqual(6,game.Hud.BankViewCount);
            foreach(var s in game.Session.Definition.Symbols) Assert.IsNotNull(game.Symbols.Find(s.Id));
        }

        [UnityTearDown] public IEnumerator RestoreProgress()
        {
            if(saved) PlayerPrefs.SetInt(ProductionProgress.DefaultKey,previous);
            else PlayerPrefs.DeleteKey(ProductionProgress.DefaultKey);
            PlayerPrefs.Save();
            yield return null;
        }

        private void Tap(string id)
        {
            var state=game.Session.State.Entities[id];
            var input=game.Session.Interactions;
            Assert.IsTrue(input.PointerDown(id,new PointerSample(1,state.X,state.Y,1)));
            Assert.IsTrue(input.PointerUp(new PointerSample(1,state.X,state.Y,1.1)));
            game.Session.ProcessRules();
        }

        private void TurnBlocks()
        {
            int[] turns={1,3,2,2,1,3,3,2,1};
            for(int i=0;i<9;i++)
                for(int j=0;j<turns[i];j++)
                {
                    Assert.IsFalse(game.Session.State.Entities["register"].Visible);
                    Tap("block"+i);
                }
            Assert.IsTrue(game.Session.State.Entities["register"].Visible);
        }

        private void EnterAnswer()
        {
            Click("Bank moon"); Click("Bank rain"); Click("Bank sun"); Click("Production Submit");
        }

        [UnityTest] public IEnumerator CentreBlockAcceptsViewportPointer()
        {
            Canvas.ForceUpdateCanvases();
            var view=game.GetEntityView("block4");
            var point=RectTransformUtility.WorldToScreenPoint(null,view.transform.position);
            var data=new PointerEventData(EventSystem.current){position=point,pointerId=7};
            Assert.AreSame(view,game.PointerInput.ResolveTopEntity(data));
            game.PointerInput.OnPointerDown(data);
            game.PointerInput.OnPointerUp(data);
            yield return null;
            Assert.AreEqual(0,game.Session.State.Entities["block4"].Rotation);
            Assert.IsFalse(game.Session.State.Entities["register"].Visible);
        }

        [UnityTest] public IEnumerator NoGuessingAndResetRestoresPlate()
        {
            EnterAnswer();
            Assert.IsFalse(game.Hud.IsCompleting);
            Assert.IsFalse(game.Hud.Progress.IsCompleted(0));
            Assert.IsFalse(game.Session.Interactions.PointerDown("Burnisher",new PointerSample(1,-206,-274,1)));
            for(int i=0;i<3;i++) Click("Production Hint");
            TurnBlocks();
            Click("Production Reset");
            Assert.AreEqual(90,game.Session.State.Entities["block0"].Rotation);
            Assert.IsFalse(game.Session.State.Entities["register"].Visible);
            Assert.IsTrue(game.Hud.Answer.IsEmpty);
            yield return null;
        }

        [UnityTest] public IEnumerator RestorePrintRetryAndSubmit()
        {
            Capture("01-initial");
            TurnBlocks();
            yield return null;
            Capture("02-aligned");
            var input=game.Session.Interactions;
            Assert.IsTrue(input.PointerDown("Burnisher",new PointerSample(2,-206,-274,2)));
            input.PointerUp(new PointerSample(2,175,100,2.4));
            Assert.AreEqual(-206,game.Session.State.Entities["Burnisher"].X);
            Assert.IsEmpty(game.Session.State.RevealedSymbols);
            Assert.IsTrue(input.PointerDown("Burnisher",new PointerSample(3,-206,-274,3)));
            input.PointerMove(new PointerSample(3,-97,-114,3.2));
            yield return null;
            Capture("03-drag");
            input.PointerUp(new PointerSample(3,5,62,3.5));
            game.Session.ProcessRules();
            yield return null;
            CollectionAssert.AreEqual(new[]{"moon","rain","sun"},game.Session.State.RevealedSymbols);
            Assert.AreEqual(LevelStatus.Started,game.Session.State.Status);
            Capture("04-impression");
            Click("Production Reset");
            Assert.IsEmpty(game.Session.State.RevealedSymbols);
            Assert.IsFalse(game.Session.State.Entities["moon"].Visible);
            TurnBlocks();
            Assert.IsTrue(game.Session.State.Entities["Burnisher"].InteractionEnabled);
            input=game.Session.Interactions;
            input.PointerDown("Burnisher",new PointerSample(4,-206,-274,4));
            input.PointerUp(new PointerSample(4,0,66,4.4));
            game.Session.ProcessRules();
            Click("Bank sun"); Click("Bank rain"); Click("Bank moon"); Click("Production Submit");
            Assert.AreEqual(1,game.Hud.Answer.IncorrectSubmissions);
            Assert.IsFalse(game.Hud.Progress.IsCompleted(0));
            Click("Production Clear");
            EnterAnswer();
            Assert.IsTrue(game.Hud.Progress.IsCompleted(0));
            Assert.AreEqual(LevelStatus.Completed,game.Session.State.Status);
            yield return null;
            Capture("05-complete");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return null;
            Assert.IsTrue(game.Hud.Progress.IsUnlocked(1));
            Assert.AreEqual(1,game.ProductionIndex);
            Assert.AreEqual("garden-night",game.Session.Definition.Id);
            Assert.IsFalse(game.Hud.Progress.IsCompleted(1));
        }

        // Opt-in portrait capture of the live Canvas, including its masks, UI and entity views.
        private void Capture(string name)
        {
            if(System.Environment.GetEnvironmentVariable("NAGHSH_CAPTURE")!="1")return;
            game.RefreshEntities();
            var canvas=game.Hud.GetComponentInParent<Canvas>().rootCanvas;
            var scaler=canvas.GetComponent<CanvasScaler>();
            var camera=new GameObject("Capture Camera").AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;
            var rt=RenderTexture.GetTemporary(720,1280,24);
            var active=RenderTexture.active;
            var tex=new Texture2D(720,1280,TextureFormat.RGB24,false);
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
                tex.ReadPixels(new Rect(0,0,720,1280),0,0);
                tex.Apply();
                Directory.CreateDirectory("Docs/Press");
                File.WriteAllBytes("Docs/Press/"+name+".png",tex.EncodeToPNG());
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
