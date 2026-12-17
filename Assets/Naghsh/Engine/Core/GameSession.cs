using System;
namespace Naghsh.Engine
{
    // Explicit owner of one generation of level-scoped state, interactions, and queued rules.
    public sealed class GameSession : IDisposable
    {
        public bool IsInitialized { get; private set; }
        public LevelDefinition Definition { get; private set; }
        public LevelState State { get; private set; }
        public event Action<PuzzleEvent> EventRaised;
        public InteractionSystem Interactions { get; private set; }
        public RuleEngine Rules { get; private set; }
        public PhysicsSystem Physics { get; private set; }
        public ForceFieldSystem Environment { get; private set; }
        public OpticalSolver Optics { get; private set; } public LiquidSimulation Liquids { get; private set; }
        public IGameplayClock Clock { get; }
        public long Generation { get; private set; }
        public bool IsPaused { get; private set; }
        private bool suppressRules;
        private int eventDispatchDepth;
        public GameSession(IGameplayClock clock = null) { Clock = clock ?? new ManualGameplayClock(); }
        public void Initialize() { IsInitialized = true; }
        public void Load(LevelDefinition definition)
        {
            RequireInitialized(); LevelValidator.ThrowIfInvalid(definition);
            Unload(); Generation++; Definition = definition; CreateState(); Raise(PuzzleEventKind.Loaded);
        }
        private void CreateState()
        {
            State = new LevelState(Definition); IsPaused = false;
            var generation = Generation;
            Physics = new PhysicsSystem(Definition,State,generation,e => Publish(e,generation));
            Environment = new ForceFieldSystem(Definition,State,Physics,e=>Publish(e,generation));
            Physics.Environment=Environment;
            Liquids=new LiquidSimulation(Definition,State,Physics,e=>Publish(e,generation),()=>eventDispatchDepth==0);Physics.Liquids=Liquids;
            Optics=new OpticalSolver(Definition,State,Clock,e=>Publish(e,generation),()=>eventDispatchDepth==0);
            Interactions = new InteractionSystem(Definition,State,e => Publish(e,generation),Physics);
            Physics.CancelInteraction=id=>{if(Interactions.ActiveEntityId==id)Interactions.Cancel("Physics control changed");};
            Rules = new RuleEngine(new RuleExecutionContext(Definition,State,Interactions,generation,Physics,Environment,Optics,Liquids),Clock,e => Publish(e,generation),() => eventDispatchDepth == 0);
        }
        public void Start()
        {
            RequireLevel();
            if (State.Status != LevelStatus.Loaded) throw new InvalidOperationException("Only a loaded level can start.");
            State.Status = LevelStatus.Started; Publish(new LevelStartedEvent(State.LevelId),Generation); Interactions.EvaluateOverlaps();
        }
        public void Reset()
        {
            RequireLevel(); Rules.Dispose(); suppressRules = true;
            try { Interactions.Dispose("Reset"); Liquids.Dispose(); Optics.Dispose(); Environment.Dispose(); Physics.Dispose(); } finally { suppressRules = false; }
            Generation++; CreateState(); State.Status = LevelStatus.Started;
            Raise(PuzzleEventKind.Reset); Publish(new LevelStartedEvent(State.LevelId,true),Generation); Interactions.EvaluateOverlaps();
        }
        public bool Complete()
        {
            RequireLevel(); if (State.Status == LevelStatus.Completed) return false;
            if (State.Status != LevelStatus.Started) throw new InvalidOperationException("Start the level before completing it.");
            State.Status = LevelStatus.Completed; Rules.Dispose(); Liquids.Dispose(); Optics.Dispose();
            Interactions.Cancel("Completed"); Raise(PuzzleEventKind.Completed); return true;
        }
        // Future domain systems retain the generation they were attached to, never a global event bus.
        public bool Publish(PuzzleEvent e, long generation)
        {
            if (State == null || generation != Generation || e == null || e.LevelId != State.LevelId) return false;
            if (State.Status == LevelStatus.Completed && e.Kind != PuzzleEventKind.Completed && e.Kind != PuzzleEventKind.InteractionCancelled) return false;
            if (!suppressRules && State.Status == LevelStatus.Started) Rules?.Enqueue(e,generation);
            eventDispatchDepth++;
            try { EventRaised?.Invoke(e); } finally { eventDispatchDepth--; }
            return true;
        }
        public void ProcessRules() { if (eventDispatchDepth == 0) { Liquids?.PublishBoundary(); Optics?.Evaluate(); Rules?.Process(); } }
        public void SetPaused(bool paused)
        {
            if (State == null || IsPaused == paused) return;
            IsPaused = paused; Rules.SetPaused(paused); if (paused) Interactions.Cancel("Gameplay paused"); Physics.SetPaused(paused); Optics.SetPaused(paused);Liquids.ClearBacklog();
        }
        public void Unload()
        {
            if (State == null) return;
            Rules.Dispose(); suppressRules = true;
            try { Interactions.Dispose("Unload"); Liquids.Dispose(); Optics.Dispose(); Environment.Dispose(); Physics.Dispose(); } finally { suppressRules = false; }
            Rules = null; Interactions = null; Physics = null; Environment = null; Optics = null; Liquids = null; var id = State.LevelId;
            State = null; Definition = null; IsPaused = false; Generation++;
            EventRaised?.Invoke(new PuzzleEvent(PuzzleEventKind.Unloaded,id));
        }
        public void Dispose() { Unload(); EventRaised = null; IsInitialized = false; }
        private void Raise(PuzzleEventKind kind) => Publish(new PuzzleEvent(kind,State.LevelId),Generation);
        private void RequireInitialized() { if (!IsInitialized) throw new InvalidOperationException("Initialize the session first."); }
        private void RequireLevel() { RequireInitialized(); if (State == null) throw new InvalidOperationException("Load a level first."); }
    }
}
