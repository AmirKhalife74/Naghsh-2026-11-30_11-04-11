using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Naghsh.Engine;
using Naghsh.Content;
using Naghsh.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Naghsh.Tests
{
    public sealed class OpticalFixtureTests
    {
        private GameplayController c;
        [UnitySetUp]public IEnumerator Setup(){yield return SceneManager.LoadSceneAsync("Assets/Naghsh/Scenes/Gameplay.unity",LoadSceneMode.Single);yield return null;c=UnityEngine.Object.FindAnyObjectByType<GameplayController>();c.SendMessage("OnApplicationFocus",true);c.SendMessage("OnApplicationPause",false);c.enabled=false;}
        private void Tick(double seconds=0){var s=c.Session;((ManualGameplayClock)s.Clock).Advance(seconds);s.ProcessRules();c.RefreshEntities();}
        private void Tap(string id){var s=c.Session;var e=s.State.Entities[id];s.Interactions.PointerDown(id,new PointerSample(1,e.X,e.Y,0));s.Interactions.PointerUp(new PointerSample(1,e.X,e.Y,.1));Tick();}
        [UnityTest]public IEnumerator MovableLampAlignsMixedShadowPatternAndResetClearsIt()
        {c.LoadLevel(15);Tick();Assert.IsEmpty(c.Session.State.RevealedSymbols);Assert.IsTrue(c.Session.Interactions.MoveEntity("lamp",-240,0));Tick();Assert.Contains("K",c.Session.State.RevealedSymbols);var shadow=c.Session.Optics.Shadows["pattern"];Assert.IsTrue(shadow.Shadowed[0]);Assert.IsFalse(shadow.Shadowed[2]);c.ResetLevel();Tick();Assert.IsEmpty(c.Session.State.RevealedSymbols);Assert.IsFalse(c.Session.Optics.Shadows["pattern"].PatternMatched);yield return null;}
        [UnityTest]public IEnumerator TwoIndependentMirrorGesturesProduceCalculatedReflections()
        {c.LoadLevel(16);Tick();Assert.IsEmpty(c.Session.State.RevealedSymbols);Tap("mirror-a");Assert.IsEmpty(c.Session.State.RevealedSymbols);Tap("mirror-b");Assert.Contains("L",c.Session.State.RevealedSymbols);Assert.GreaterOrEqual(c.Session.Optics.Paths.Count(p=>p.Reflections>0),2);
         var path=c.Session.Optics.Paths.Last();Assert.That(path.Start.X,Is.EqualTo(-80).Within(.01));Assert.That(path.Start.Y,Is.EqualTo(120).Within(.01));yield return null;}
        [UnityTest]public IEnumerator MovableColorFiltersMixAdditivelyAtReceiver()
        {c.LoadLevel(17);Tick();Assert.IsEmpty(c.Session.State.RevealedSymbols);c.Session.Interactions.MoveEntity("red-window",-80,50);Tick();Assert.IsEmpty(c.Session.State.RevealedSymbols);c.Session.Interactions.MoveEntity("green-window",-80,-50);Tick();Assert.Contains("M",c.Session.State.RevealedSymbols);Assert.That(c.Session.Optics.Receivers["receiver"].Color.B,Is.LessThan(.01));Assert.IsTrue(c.Session.Optics.IlluminatedBy("receiver","warm"));Assert.IsTrue(c.Session.Optics.IlluminatedBy("receiver","cool"));yield return null;}
        [UnityTest]public IEnumerator LightDarknessRequiresConfigurationAndGameplayDuration()
        {c.LoadLevel(18);Tick(1);Assert.IsEmpty(c.Session.State.RevealedSymbols);Tap("switch");Tick();Tick(.1);Assert.IsEmpty(c.Session.State.RevealedSymbols);c.Session.SetPaused(true);Tick(10);c.Session.SetPaused(false);Tick(.15);Assert.Contains("N",c.Session.State.RevealedSymbols);Assert.IsTrue(c.Session.State.Entities["clue"].Visible);c.ResetLevel();Tick();Assert.IsFalse(c.Session.State.Entities["clue"].Visible);yield return null;}
        [UnityTest]public IEnumerator ActualWindPhysicsMovesReusedColliderAndUnblocksBeam()
        {c.LoadLevel(19);Tick();Assert.IsFalse(c.Session.Optics.Receivers["receiver"].Illuminated);Tap("switch");for(var i=0;i<120;i++){c.PhysicsAdapter.Step(c.Session.Definition.PhysicsWorld.TimeStep);Tick(c.Session.Definition.PhysicsWorld.TimeStep);}Assert.Greater(c.Session.State.Entities["occluder"].Y,40);Assert.Contains("O",c.Session.State.RevealedSymbols);c.ResetLevel();Tick();Assert.IsFalse(c.Session.Environment.Fields["wind"].Enabled);Assert.IsFalse(c.Session.Optics.Receivers["receiver"].Illuminated);yield return null;}
        [UnityTest]public IEnumerator TransitionsAndCompletionRemoveOldOpticalWorkAndPresentation()
        {c.LoadLevel(16);Tick();var s=c.Session;var old=s.Optics;var generation=s.Generation;s.Complete();c.RefreshEntities();yield return null;Assert.IsEmpty(old.Paths);Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<OpticalPresentationAdapter>());c.ResetLevel();Tick();yield return null;Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<OpticalPresentationAdapter>().Length);c.LoadLevel(0);Tick();yield return null;Assert.IsFalse(s.Publish(new OpticalEvent(PuzzleEventKind.LightReceiverActivated,"dev-optics-mirrors",receiverId:"receiver"),generation));Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<OpticalPresentationAdapter>());Assert.IsFalse(old.Active);}
        [UnityTest]public IEnumerator QualitySettingsAndRuntimeCommandsNeverMutateAuthoredAssets()
        {c.LoadLevel(17);var before=new Dictionary<UnityEngine.Object,string>();foreach(var a in Resources.FindObjectsOfTypeAll<LevelAsset>())before[a]=JsonUtility.ToJson(a);foreach(var a in Resources.FindObjectsOfTypeAll<OpticalMaterialAsset>())before[a]=JsonUtility.ToJson(a);Tick();var value=c.Session.Optics.Receivers["receiver"].Intensity;
         var quality=QualitySettings.GetQualityLevel();try{QualitySettings.SetQualityLevel((quality+1)%QualitySettings.names.Length);Tick();Assert.AreEqual(value,c.Session.Optics.Receivers["receiver"].Intensity);}finally{QualitySettings.SetQualityLevel(quality);}
         c.Session.Optics.Execute(new ActionDefinition(ActionKind.SetOpticalTransmission,referenceId:"red-glass",x:.5f));c.ResetLevel();Tick();foreach(var pair in before)Assert.AreEqual(pair.Value,JsonUtility.ToJson(pair.Key));yield return null;}
        [UnityTest]public IEnumerator RenderedTouchTapsRotateMirrorsAndReachReceiver()
        {
            var update=InputSystem.settings.updateMode;var background=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;Touchscreen touch=null;
            try
            {
                InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                touch=InputSystem.AddDevice<Touchscreen>();c.LoadLevel(16);Tick();yield return null;
                foreach(var id in new[]{"mirror-a","mirror-b"})
                {
                    Canvas.ForceUpdateCanvases();var point=RectTransformUtility.WorldToScreenPoint(null,c.GetEntityView(id).transform.position);
                    InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,position=point,phase=UnityEngine.InputSystem.TouchPhase.Began});InputSystem.Update();yield return null;yield return null;
                    InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,position=point,phase=UnityEngine.InputSystem.TouchPhase.Ended});InputSystem.Update();yield return null;yield return null;Tick();
                }
                Assert.Contains("L",c.Session.State.RevealedSymbols);Assert.AreEqual(45,c.Session.State.Entities["mirror-a"].Rotation);Assert.AreEqual(45,c.Session.State.Entities["mirror-b"].Rotation);
            }
            finally{if(touch!=null&&touch.added)InputSystem.RemoveDevice(touch);InputSystem.settings.updateMode=update;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editor;}
        }
        [UnityTest]public IEnumerator TwentyFixturesShareSceneAndHistoricalCatalogCountsRemain()
        {Assert.AreEqual(8,c.DevelopmentLevelCount);Assert.AreEqual(3,c.PhysicsLevelCount);Assert.AreEqual(4,c.EnvironmentalLevelCount);Assert.AreEqual(15,c.AllDevelopmentLevelCount);Assert.AreEqual(5,c.OpticalLevelCount);Assert.AreEqual(20,c.CompleteDevelopmentLevelCount);for(var i=0;i<20;i++){c.LoadLevel(i);Tick();Assert.IsFalse(c.Session.Rules.Faulted);Assert.IsFalse(c.Session.Optics.Faulted);}yield return null;}
    }
    public sealed class OpticalWorkloadTests
    {
        [TestCase(2,5,2)] [TestCase(5,15,5)] [TestCase(10,30,10)]
        public void MeasureCachedMovingReflectionAndShadowWork(int sourceCount,int surfaceCount,int receiverCount)
        {
            var sources=new List<OpticalSourceDefinition>();for(var i=0;i<sourceCount;i++)sources.Add(new OpticalSourceDefinition("source"+i,i%2==0?OpticalSourceKind.Beam:OpticalSourceKind.Point,x:i%2==0?0:-300,y:-100+i*15,angle:i%2==0?10:0,range:1000));
            var surfaces=new List<OpticalSurfaceDefinition>();for(var i=0;i<surfaceCount;i++)surfaces.Add(new OpticalSurfaceDefinition("surface"+i,i<2||i%3==0?"mirror":"glass",x:i<2?(i==0?-50:50):-150+(i%5)*60,y:i<2?0:-150+(i/5)*60,angle:i<2?90:i%2==0?45:90,width:i<2?800:35));
            var receivers=new List<LightReceiverDefinition>();for(var i=0;i<receiverCount;i++)receivers.Add(new LightReceiverDefinition("receiver"+i,200,-150+i*30));
            var samples=new List<ShadowSample>();for(var i=0;i<16;i++)samples.Add(new ShadowSample(150,-160+i*20,i%2==0));
            var optics=new OpticalDefinition(sources,surfaces,new[]{new OpticalMaterialDefinition("mirror",OpticalMaterialKind.Mirror,reflectivity:.8f),new OpticalMaterialDefinition("glass",OpticalMaterialKind.Transmissive,attenuation:.8f)},receivers,new[]{new ShadowReceiverDefinition("shadow",samples)},maximumSegments:32768);
            var level=new LevelDefinition("optical-workload",1,1,"Optical workload",Array.Empty<EntityDefinition>(),new[]{new SymbolDefinition("S","S")},new AnswerDefinition(new[]{"S"}),optics:optics);
            using(var s=new GameSession()){s.Initialize();s.Load(level);s.Start();s.ProcessRules();for(var i=0;i<30;i++){s.Optics.MarkDirty();s.Optics.Evaluate();}var probeBefore=GC.GetAllocatedBytesForCurrentThread();GC.KeepAlive(new byte[100000]);var allocationProbe=GC.GetAllocatedBytesForCurrentThread()-probeBefore;double total=0,worst=0;long allocation=0;
             for(var i=0;i<200;i++){s.Optics.Execute(new ActionDefinition(ActionKind.SetLightDirection,referenceId:"source0",angle:10+(i%2)*.1f));var before=GC.GetAllocatedBytesForCurrentThread();var start=Stopwatch.GetTimestamp();s.Optics.Evaluate();var elapsed=1000.0*(Stopwatch.GetTimestamp()-start)/Stopwatch.Frequency;allocation+=Math.Max(0,GC.GetAllocatedBytesForCurrentThread()-before);total+=elapsed;worst=Math.Max(worst,elapsed);}
             Assert.IsFalse(s.Optics.Faulted,s.Optics.Diagnostic);var reflected=s.Optics.Paths.Count(p=>p.Reflections>0);Assert.Greater(reflected,0);var rays=s.Optics.RayCount;var segments=s.Optics.SegmentCount;var sampleCount=s.Optics.SampleCount;var count=s.Optics.EvaluationCount;var watch=Stopwatch.StartNew();for(var i=0;i<1000;i++)s.Optics.Evaluate();watch.Stop();Assert.AreEqual(count,s.Optics.EvaluationCount);
             TestContext.Out.WriteLine($"OPTICAL_WORKLOAD sources={sourceCount} surfaces={surfaceCount} receivers={receiverCount} shadow_samples=16 warmup=30 moving_evaluations=200 mean_ms={total/200:F5} worst_ms={worst:F5} rays={rays} segments={segments} reflected_segments={reflected} samples={sampleCount} cached_evaluations=1000 cached_mean_ms={watch.Elapsed.TotalMilliseconds/1000:F6} allocation_probe_bytes={allocationProbe} measured_allocated_bytes={allocation}");}
        }
    }
}
