using System;
namespace Naghsh.Engine
{
    public enum PuzzleEventKind { Loaded, Started, Reset, Completed, Unloaded,
        EntityTapped, DragStarted, EntityMoved, DragEnded, EntityRotated, EntitySnapped,
        EntityUnsnapped, EntityStateChanged, OverlapStarted, OverlapEnded, InteractionCancelled,
        VariableChanged, TimerElapsed, EntityVisibilityChanged, EntityLockChanged, EntityInteractionEnabledChanged,
        SymbolRevealed, RuleExecuted, RuleDiagnostic, PresentationRequested,
        CollisionStarted, CollisionEnded, TriggerEntered, TriggerExited, PhysicsBodyModeChanged, PhysicsDiagnostic,
        ForceFieldEnabled, ForceFieldDisabled, ForceFieldChanged, EntityEnteredForceField, EntityExitedForceField, MagneticRangeEntered, MagneticRangeExited, MagneticPolarityChanged, LightSourceEnabled, LightSourceDisabled, LightSourceChanged, LightReceiverActivated, LightReceiverDeactivated, LightColorMatched, LightColorUnmatched, ShadowThresholdEntered, ShadowThresholdExited, OpticalDiagnostic, LiquidSourceEnabled, LiquidSourceDisabled, LiquidControlChanged, LiquidVolumeChanged, LiquidThresholdEntered, LiquidThresholdExited, LiquidContainerFilled, LiquidContainerEmptied, LiquidFlowStarted, LiquidFlowStopped, ValveStateChanged, BodyEnteredLiquid, BodyExitedLiquid }
    [Serializable]
    public class PuzzleEvent
    {
        public PuzzleEventKind Kind { get; }
        public string LevelId { get; }
        public PuzzleEvent(PuzzleEventKind kind, string levelId) { Kind = kind; LevelId = levelId; }
    }
}
