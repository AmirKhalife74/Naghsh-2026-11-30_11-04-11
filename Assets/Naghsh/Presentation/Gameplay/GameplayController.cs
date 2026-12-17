using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Presentation
{
    public sealed class GameplayController : MonoBehaviour
    {
        [SerializeField] private LevelAsset[] developmentLevels;
        [SerializeField] private LevelAsset[] physicsLevels;
        [SerializeField] private LevelAsset[] environmentalLevels;
        private ForceFieldVisuals fieldVisuals;
        [SerializeField]private LevelAsset[] opticalLevels;private OpticalPresentationAdapter opticalVisuals;
        [SerializeField]private LevelAsset[] liquidLevels;private LiquidPresentationAdapter liquidVisuals;
        [SerializeField] private ProductionCatalogAsset productionCatalog;
        [SerializeField] private LevelAsset[] productionLevels; // legacy direct list; the catalog wins when set
        [SerializeField] private SymbolLibraryAsset symbolLibrary;
        [SerializeField] private SocketLibraryAsset socketLibrary;
        [SerializeField] private AudioClip turnClip, snapClip;
        private AudioSource effects;
        private ProductionOpticalGraphic opticalScene;
        private readonly List<GameObject> developmentChrome = new List<GameObject>();
        private Vector2 developmentAnchorMin, developmentAnchorMax, developmentOffsetMin, developmentOffsetMax;
        private static readonly Vector2 ProductionAnchorMin = new Vector2(0.02f, 0.315f);
        private static readonly Vector2 ProductionAnchorMax = new Vector2(0.98f, 0.905f);
        public ProductionHud Hud { get; private set; }
        public ProductionCatalogAsset Catalog => productionCatalog;
        public int ProductionLevelCount => productionCatalog != null ? productionCatalog.Count : (productionLevels?.Length ?? 0);
        private LevelAsset ProductionAssetAt(int index) => productionCatalog != null ? productionCatalog.LevelAt(index) : (productionLevels != null && index >= 0 && index < productionLevels.Length ? productionLevels[index] : null);
        public SymbolLibraryAsset Symbols => symbolLibrary;
        public SocketLibraryAsset Sockets => socketLibrary;
        public bool IsProductionLevel { get; private set; }
        public int ProductionIndex { get; private set; }
        public RectTransform Viewport => entityContainer != null ? (RectTransform)entityContainer.parent : null;
        [SerializeField] private RectTransform entityContainer;
        [SerializeField] private Text header;
        [SerializeField] private Text answerSlots;
        [SerializeField] private Text symbolBank;
        [SerializeField] private Text status;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button nextButton;
        public GameSession Session { get; private set; }
        public int EntityViewCount => views.Count;
        public int DevelopmentLevelCount => developmentLevels?.Length ?? 0;
        public int PhysicsLevelCount => physicsLevels?.Length ?? 0;
        public int TotalDevelopmentLevelCount => DevelopmentLevelCount + PhysicsLevelCount;
        public int EnvironmentalLevelCount=>environmentalLevels?.Length??0;
        public int AllDevelopmentLevelCount=>TotalDevelopmentLevelCount+EnvironmentalLevelCount;
        public int OpticalLevelCount=>opticalLevels?.Length??0;
        public int CompleteDevelopmentLevelCount=>AllDevelopmentLevelCount+OpticalLevelCount;
        public int LiquidLevelCount=>liquidLevels?.Length??0;
        public int FullDevelopmentLevelCount=>CompleteDevelopmentLevelCount+LiquidLevelCount;
        public PuzzlePhysicsAdapter PhysicsAdapter { get; private set; }
        private Action<float> physicsCommitted,liquidCommitted;
        public PuzzlePointerInput PointerInput { get; private set; }
        private readonly Dictionary<string, EntityView> entityViews = new Dictionary<string, EntityView>();
        private readonly Dictionary<string, Image> targetViews = new Dictionary<string, Image>();
        private readonly Dictionary<string, Color> targetBaseColors = new Dictionary<string, Color>();
        private GameObject targetRoot;
        private readonly List<GameObject> views = new List<GameObject>();
        private IReadOnlyDictionary<string, GameObject> bindings;
        private int levelIndex;
        private ManualGameplayClock gameplayClock;
        private bool applicationPaused, focusLost, skipNextClockDelta;
        public event Action<PresentationRequestEvent> FeedbackRequested;
        private void Awake()
        {
            Application.targetFrameRate = 60; physicsCommitted=OnPhysicsCommitted;liquidCommitted=OnLiquidCommitted;
            gameplayClock = new ManualGameplayClock();
            Session = new GameSession(gameplayClock); Session.Initialize();
            Session.EventRaised += OnPuzzleEvent;
            if (new AppSettings().SoundEnabled)
            {
                effects = gameObject.AddComponent<AudioSource>();
                effects.playOnAwake = false;
                if (!FindAnyObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
            }
            resetButton.onClick.AddListener(ResetLevel);
            nextButton.onClick.AddListener(NextLevel);
            var viewport = entityContainer.parent.gameObject;
            var surface = viewport.GetComponent<Image>() ?? viewport.AddComponent<Image>();
            surface.color = Color.clear; surface.raycastTarget = true;
            PointerInput = viewport.GetComponent<PuzzlePointerInput>() ?? viewport.AddComponent<PuzzlePointerInput>();
            PointerInput.Initialize(this, entityContainer);
            BuildProductionHud();
            CaptureDevelopmentChrome();
        }
        private void BuildProductionHud()
        {
            var viewport = (RectTransform)entityContainer.parent;
            var safe = viewport.parent;
            var go = new GameObject("Production HUD", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(safe, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            Hud = go.AddComponent<ProductionHud>();
            Hud.Initialize(this);
        }
        // The shared scene keeps its technical chrome; production mode hides it instead of deleting it.
        private void CaptureDevelopmentChrome()
        {
            var viewport = (RectTransform)entityContainer.parent;
            developmentAnchorMin = viewport.anchorMin; developmentAnchorMax = viewport.anchorMax;
            developmentOffsetMin = viewport.offsetMin; developmentOffsetMax = viewport.offsetMax;
            foreach (RectTransform child in viewport.parent)
            {
                if (child == viewport) continue;
                if (Hud != null && child == (RectTransform)Hud.transform) continue;
                developmentChrome.Add(child.gameObject);
            }
        }
        // Gameplay is only ever entered from the menu, which states what to open. Without a request
        // nothing is loaded, so the app can never fall into a fixture or a stale level on its own.
        private void Start()
        {
            if (ProductionLaunch.ConsumeDevelopment(out var development))
            { if (IsDevelopmentBuild()) LoadLevel(development); else ReturnToMenu(); return; }
            if (ProductionLaunch.ConsumeLevel(out var level)) { LoadProductionLevel(level); return; }
            // Direct editor scene loads support fixture tests and author previews.
#if UNITY_EDITOR
            EnterProductionChapter();
#else
            ReturnToMenu();
#endif
        }

        public static bool IsDevelopmentBuild()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return false;
#endif
        }

        public void ReturnToMenu()
        {
            ProductionLaunch.Clear();
            UnityEngine.SceneManagement.SceneManager.LoadScene(MenuController.MenuSceneName);
        }
        public void LoadLevel(int index)
        {
            if (index < 0 || index >= FullDevelopmentLevelCount)
            { ReportLoadError("Development level is missing or index is invalid."); return; }
            var asset = index < DevelopmentLevelCount ? developmentLevels[index] : index<TotalDevelopmentLevelCount?physicsLevels[index-DevelopmentLevelCount]:index<AllDevelopmentLevelCount?environmentalLevels[index-TotalDevelopmentLevelCount]:index<CompleteDevelopmentLevelCount?opticalLevels[index-AllDevelopmentLevelCount]:liquidLevels[index-CompleteDevelopmentLevelCount];
            if (asset == null) { ReportLoadError("Development level is missing."); return; }
            LoadAsset(asset, index, false);
        }
        public void LoadProductionLevel(int index)
        {
            if (ProductionLevelCount == 0) { ReportLoadError("No production levels are available yet."); ReturnToMenu(); return; }
            var clamped = Math.Max(0, Math.Min(ProductionLevelCount - 1, index));
            if (Hud != null && !Hud.Progress.IsUnlocked(clamped))
                clamped = Hud.Progress.FirstUnfinished(ProductionLevelCount);
            var asset = ProductionAssetAt(clamped);
            if (asset == null) { ReportLoadError("Production level is missing."); ReturnToMenu(); return; }
            LoadAsset(asset, clamped, true);
        }
        // Continues from the first unfinished production level through the local chapter save.
        public void EnterProductionChapter()
        {
            if (ProductionLevelCount == 0) { ReturnToMenu(); return; }
            LoadProductionLevel(Hud != null ? Hud.Progress.FirstUnfinished(ProductionLevelCount) : 0);
        }
        // Answer submission is the only path to completion; a second call returns false.
        public bool CompleteSession()
        {
            if (Session?.State == null || Session.State.Status != LevelStatus.Started) return false;
            return Session.Complete();
        }
        public void AdvanceAfterCompletion()
        {
            if (!IsProductionLevel) return;
            var next = ProductionIndex + 1;
            if (next < ProductionLevelCount) LoadProductionLevel(next); else ReturnToMenu();
        }
        private void LoadAsset(LevelAsset asset, int index, bool production)
        {
            try
            {
                var definition = asset.CreateDefinition();
                var nextBindings = asset.CreateBindings();
                ApplyMode(production);
                Session.Load(definition); // Unload event clears the previous presentation.
                bindings = nextBindings;
                if (production) ProductionIndex = index; else levelIndex = index;
                if(Session.Physics.HasBodies)PhysicsAdapter=new PuzzlePhysicsAdapter(Session.Physics);
                Session.Start(); Session.SetPaused(applicationPaused || focusLost); BuildViews(); Render();
                if (production && Hud != null) { Hud.LoadLevel(Session.Definition, asset.RequireAnswerReveal); Hud.Attach(); }
            }
            catch (ArgumentException exception)
            { ReportLoadError(exception.Message); }
        }
        private void ReportLoadError(string message)
        {
            if (status != null) status.text = message;
            Debug.LogError(message, this);
        }
        // Development fixtures stay reachable, isolated from production progression and chrome.
        private void ApplyMode(bool production)
        {
            IsProductionLevel = production;
            for (var i = 0; i < developmentChrome.Count; i++) if (developmentChrome[i] != null) developmentChrome[i].SetActive(!production);
            Hud?.SetVisible(production);
            var viewport = Viewport;
            if (viewport == null) return;
            if (production)
            {
                viewport.anchorMin = ProductionAnchorMin; viewport.anchorMax = ProductionAnchorMax;
                viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            }
            else
            {
                viewport.anchorMin = developmentAnchorMin; viewport.anchorMax = developmentAnchorMax;
                viewport.offsetMin = developmentOffsetMin; viewport.offsetMax = developmentOffsetMax;
            }
        }
        public void ResetLevel()
        {
            Session.Reset();PhysicsAdapter=Session.Physics.HasBodies?new PuzzlePhysicsAdapter(Session.Physics):null;
            Session.SetPaused(applicationPaused || focusLost);Render();
        }
        public void NextLevel() => LoadLevel((levelIndex + 1) % FullDevelopmentLevelCount);
        public void RefreshEntities() { Session.Interactions.EvaluateOverlaps(); SyncViews(); }
        public EntityView GetEntityView(string id) => entityViews.TryGetValue(id, out var view) ? view : null;
        private void LateUpdate()
        {
            if (Session?.State == null) return;
            var delta=!Session.IsPaused&&!skipNextClockDelta&&Session.State.Status==LevelStatus.Started?Time.deltaTime:0;
            skipNextClockDelta=false;
            if(PhysicsAdapter==null){if(Session.Liquids.HasContent){if(Session.IsPaused||Session.State.Status!=LevelStatus.Started)Session.Liquids.ClearBacklog();else{Session.ProcessRules();Session.Liquids.Advance(delta,liquidCommitted);}}else{gameplayClock.Advance(delta);Session.ProcessRules();}}
            else if(Session.IsPaused||Session.State.Status!=LevelStatus.Started)PhysicsAdapter.ClearBacklog();
            else{Session.ProcessRules();var adapter=PhysicsAdapter;adapter.Advance(delta,physicsCommitted);}
            SyncViews();
        }
        private void OnLiquidCommitted(float seconds){gameplayClock.Advance(seconds);Session.ProcessRules();}
        private void OnPhysicsCommitted(float seconds)
        {gameplayClock.Advance(seconds);Session.Interactions.EvaluateOverlaps();Session.ProcessRules();}
        private void OnApplicationPause(bool paused) { applicationPaused = paused; UpdatePause(); }
        private void OnApplicationFocus(bool focused) { focusLost = !focused; UpdatePause(); }
        private void UpdatePause()
        {
            skipNextClockDelta = true; PhysicsAdapter?.ClearBacklog(); Session?.SetPaused(applicationPaused || focusLost);
#if DEVELOPMENT_BUILD
            if (Session?.State != null) Debug.Log($"NAGHSH pause={Session.IsPaused} level={Session.State.LevelId}",this);
#endif
        }
        private void Render()
        {
            header.text = Session.Definition.DisplayName;
            answerSlots.text = "Answer: " + string.Join(" ", Enumerable.Repeat("_", Session.Definition.Answer.SymbolIds.Count));
            RenderSymbolBank();
            status.text = "DEV: drag / tap / rotate — Reset restores all state";
            SyncViews();
        }
        private void RenderSymbolBank()
        {
            symbolBank.text = "Symbols: " + string.Join("   ",Session.Definition.Symbols.Select(s => s.DisplayText));
            if (Session.State.RevealedSymbols.Count > 0) symbolBank.text += " | Revealed: " + string.Join(" ",Session.State.RevealedSymbols);
        }
        private void BuildViews()
        {
            ClearViews();
            foreach (var entity in Session.Definition.Entities)
            {
                var view = Instantiate(bindings[entity.AssetId], entityContainer);
                view.name = entity.Id;
                var entityView = view.GetComponent<EntityView>() ?? view.AddComponent<EntityView>();
                entityView.ProductionStyle = IsProductionLevel;
                entityView.Bind(entity); if(entity.Physics!=null)view.AddComponent<PhysicsColliderGizmo>().Bind(entity); entityViews.Add(entity.Id, entityView); views.Add(view);
            }
            BuildTargets();
            fieldVisuals=targetRoot.AddComponent<ForceFieldVisuals>();fieldVisuals.ProductionStyle=IsProductionLevel;fieldVisuals.Bind(Session,entityContainer);
            BuildOpticalVisuals();BuildLiquidVisuals();
        }
        private void BuildLiquidVisuals(){if(!Session.Liquids.HasContent)return;var go=new GameObject("Liquid state",typeof(RectTransform),typeof(CanvasRenderer));go.transform.SetParent(entityContainer,false);go.transform.SetAsFirstSibling();liquidVisuals=go.AddComponent<LiquidPresentationAdapter>();liquidVisuals.ProductionStyle=IsProductionLevel;liquidVisuals.Bind(Session);}
        private void BuildOpticalVisuals()
        {if(Session.Definition.Optics.Sources.Count==0)return;var go=new GameObject("Optical solution",typeof(RectTransform),typeof(CanvasRenderer));go.transform.SetParent(entityContainer,false);
         if(IsProductionLevel){opticalScene=go.AddComponent<ProductionOpticalGraphic>();opticalScene.Bind(Session);}
         else{opticalVisuals=go.AddComponent<OpticalPresentationAdapter>();opticalVisuals.Bind(Session);}}
        private void BuildTargets()
        {
            targetRoot = new GameObject("Snap Targets", typeof(RectTransform));
            var root = (RectTransform)targetRoot.transform; root.SetParent(entityContainer.parent, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsFirstSibling();
            foreach (var target in Session.Definition.SnapTargets)
            {
                var go = new GameObject(target.Id, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                var rect = (RectTransform)go.transform; rect.SetParent(root, false); rect.sizeDelta = new Vector2(125, 95);
                rect.anchoredPosition = new Vector2(target.X, target.Y); rect.localRotation = Quaternion.Euler(0, 0, target.Rotation ?? 0);
                var image = go.GetComponent<Image>(); image.raycastTarget = false; image.color = new Color(.4f,.5f,.5f,.15f);
                go.GetComponent<Outline>().effectColor = Color.gray;
                if (socketLibrary != null && socketLibrary.TryFind(target.Id, out var sprite, out var size))
                {
                    image.sprite = sprite; image.preserveAspect = true; rect.sizeDelta = size;
                    image.color = new Color(1,1,1,.55f); go.GetComponent<Outline>().enabled = false;
                }
                targetViews.Add(target.Id, image); targetBaseColors.Add(target.Id, image.color);
            }
        }
        private void SyncViews()
        {
            if (Session?.State == null) return;
            fieldVisuals?.Refresh();
            if(liquidVisuals==null&&Session.State.Status==LevelStatus.Started)BuildLiquidVisuals();
            liquidVisuals?.Refresh();
            if(opticalVisuals==null&&opticalScene==null&&Session.State.Status==LevelStatus.Started)BuildOpticalVisuals();
            opticalVisuals?.Refresh();
            opticalScene?.Refresh();
            var interactions = Session.Interactions;
            foreach (var pair in entityViews)
            {
                var selected = interactions.ActiveEntityId == pair.Key;
                pair.Value.Apply(Session.State.Entities[pair.Key], selected,
                    selected && interactions.Gesture == ActiveGesture.Dragging && pair.Value.DragFeedback, (Session.Optics.UsesEntity(pair.Key)||Session.Liquids.UsesEntity(pair.Key))?null:PhysicsAdapter?.RenderPose(pair.Key));
            }
            var candidate = interactions.ActiveEntityId == null ? null : interactions.FindSnapTarget(interactions.ActiveEntityId);
            foreach (var pair in targetViews)
                pair.Value.color = interactions.IsTargetOccupied(pair.Key) ? new Color(.45f,.62f,.45f,.55f) :
                    candidate?.Id == pair.Key ? new Color(1,.82f,.35f,.7f) :
                    targetBaseColors.TryGetValue(pair.Key, out var baseColor) ? baseColor : new Color(.4f,.5f,.5f,.15f);
        }
        private void OnPuzzleEvent(PuzzleEvent puzzleEvent)
        {
#if DEVELOPMENT_BUILD
            if (puzzleEvent is RuleExecutedEvent execution) Debug.Log($"NAGHSH rule={execution.RuleId} success={execution.Succeeded} count={execution.ExecutionCount} level={execution.LevelId} generation={Session.Generation}",this);
            if (puzzleEvent is SymbolRevealedEvent symbol) Debug.Log($"NAGHSH revealed={symbol.SymbolId} level={symbol.LevelId} generation={Session.Generation}",this);
            if (puzzleEvent is TimerElapsedEvent timer) Debug.Log($"NAGHSH timer={timer.TimerId} level={timer.LevelId} generation={Session.Generation}",this);
#endif
            if (puzzleEvent.Kind == PuzzleEventKind.InteractionCancelled || puzzleEvent.Kind == PuzzleEventKind.Reset || puzzleEvent.Kind == PuzzleEventKind.Unloaded)
                PointerInput?.ForgetDeviceCapture();
            if (IsProductionLevel && effects)
            {
                if (puzzleEvent is EntitySnappedEvent && snapClip) effects.PlayOneShot(snapClip);
                if (puzzleEvent is EntityRotatedEvent && turnClip && Session.Interactions.Gesture != ActiveGesture.Rotating)
                    effects.PlayOneShot(turnClip);
            }
            if (IsProductionLevel && Debug.isDebugBuild && puzzleEvent.Kind == PuzzleEventKind.Started)
                Debug.Log($"NAGHSH started level={puzzleEvent.LevelId}");
            if (puzzleEvent is SymbolRevealedEvent) RenderSymbolBank();
            if(puzzleEvent.Kind==PuzzleEventKind.Completed&&liquidVisuals!=null){liquidVisuals.gameObject.SetActive(false);Destroy(liquidVisuals.gameObject);liquidVisuals=null;}
            if(puzzleEvent.Kind==PuzzleEventKind.Completed&&opticalVisuals!=null){opticalVisuals.gameObject.SetActive(false);Destroy(opticalVisuals.gameObject);opticalVisuals=null;}
            if(puzzleEvent.Kind==PuzzleEventKind.Completed&&opticalScene!=null){opticalScene.gameObject.SetActive(false);Destroy(opticalScene.gameObject);opticalScene=null;}
            if(puzzleEvent.Kind==PuzzleEventKind.OpticalDiagnostic){status.text=Session.Optics.Diagnostic;Debug.LogWarning(status.text,this);}
            if(puzzleEvent is PhysicsDiagnosticEvent physicsDiagnostic){status.text=physicsDiagnostic.Message;Debug.LogWarning(physicsDiagnostic.Message,this);}
            if (puzzleEvent is RuleDiagnosticEvent diagnostic)
            { status.text = diagnostic.Message; Debug.LogWarning($"Rule '{diagnostic.RuleId}': {diagnostic.Message}",this); }
            if (puzzleEvent is PresentationRequestEvent request)
            {
                status.text = "Feedback: " + request.RequestId;
                if (request.RequestKind == PresentationRequestKind.Visual && request.EntityId != null) GetEntityView(request.EntityId)?.RequestFeedback();
                if (IsProductionLevel && effects && request.RequestKind == PresentationRequestKind.Sound)
                {
                    var clip = Resources.Load<AudioClip>("NaghshSounds/" + request.RequestId);
                    if (clip) effects.PlayOneShot(clip);
                }
                FeedbackRequested?.Invoke(request);
            }
            if (puzzleEvent.Kind == PuzzleEventKind.Unloaded) { PhysicsAdapter=null; ClearViews(); bindings = null; }
        }
        private void ClearViews()
        {
            foreach (var view in views)
            {
                if (view == null) continue;
                view.SetActive(false); view.transform.SetParent(null); Destroy(view);
            }
            if(liquidVisuals!=null){liquidVisuals.gameObject.SetActive(false);Destroy(liquidVisuals.gameObject);liquidVisuals=null;}
            if(opticalVisuals!=null){opticalVisuals.gameObject.SetActive(false);Destroy(opticalVisuals.gameObject);opticalVisuals=null;}
            if(opticalScene!=null){opticalScene.gameObject.SetActive(false);Destroy(opticalScene.gameObject);opticalScene=null;}
            views.Clear(); entityViews.Clear(); targetViews.Clear(); targetBaseColors.Clear();
            if (targetRoot != null) { targetRoot.SetActive(false); targetRoot.transform.SetParent(null); Destroy(targetRoot); targetRoot = null; }
        }
        private void OnDestroy()
        {
            if (Session == null) return;
            PointerInput.Cancel("Scene destroyed");
            resetButton.onClick.RemoveListener(ResetLevel); nextButton.onClick.RemoveListener(NextLevel);
            Session.EventRaised -= OnPuzzleEvent; Session.Dispose(); ClearViews();
        }
    }
}
