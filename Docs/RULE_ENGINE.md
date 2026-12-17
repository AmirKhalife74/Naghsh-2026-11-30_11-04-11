# Declarative rule engine — Phase 3

## Architecture and ownership

The existing six assemblies remain. `Naghsh.Core` contains immutable RuleDefinition, EventTriggerDefinition, ConditionDefinition, ActionDefinition, VariableDefinition, SequenceDefinition, runtime RuleExecutionState/SequenceState, RuleExecutionContext, RuleEngine, and RuleScheduler. It references no Unity rendering, physics, particles, audio, or input APIs. `Naghsh.Content` snapshots Inspector DTOs; Presentation adapts pointer events, advances the injected gameplay clock, pumps queued rules, and renders authoritative state.

Each loaded/reset GameSession generation owns one LevelState, InteractionSystem, RuleEngine, queue, scheduler, variables, sequences, revealed-symbol collection, and rule counters/enabled flags. Authored definitions and ScriptableObjects are never mutated by rules. InteractionEnabled is runtime input eligibility; disabling pointer interaction does not prevent authored rule commands from changing that entity.

## Event processing contract

1. A producer completes its interaction command/gesture operation. Its typed events are enqueued by GameSession.Publish and immediately exposed to observation subscribers through the existing EventRaised event. Publishing never runs rules.
2. Presentation calls Session.ProcessRules in LateUpdate, after input operations. Pure tests and other domain owners call this explicit boundary themselves. Session publication depth and engine processing guards prohibit pumping from a nested event callback.
3. Due timers publish their events at the start of the pump. The FIFO queue is then drained. Only event kinds referenced by a rule or sequence are queued; unrelated rules are not evaluated.
4. Sequence trackers for that kind consume the event first. Matching rules are considered by **descending priority**, then original authored order for ties.
5. Check the current enabled/policy/cooldown state, event filters, and current condition tree immediately before each execution. Earlier rules for the same event may change what later rules see.
6. Reserve the attempt count and cooldown timestamp before effects. Execute immediate actions in authored order. Their secondary events append to the queue; they do not invoke rules recursively.
7. Finish all matching rules for the current event before processing queued secondary events. Conditions read current state at execution time, not a historical state snapshot accompanying the triggering event.

Rules cannot complete a level. Symbol reveal only records discovery and publishes a typed event. Final answer entry/evaluation is a separate feature; GameSession.Complete remains an external lifecycle operation.

## Triggers and filters

`LevelStartedEvent` uses the existing `PuzzleEventKind.Started` value, preserving old enum values. Reset emits Reset followed by LevelStartedEvent(IsReset=true), allowing fresh initialization rules at the next pump. Triggerable kinds are whitelisted:

| Kind | Optional supported filters |
| --- | --- |
| Started | none |
| EntityTapped, DragStarted, EntityMoved | EntityId |
| DragEnded | EntityId, Boolean = DropAccepted |
| EntityRotated | EntityId, numeric Angle comparison |
| EntitySnapped | EntityId, TargetId, Boolean = Locked |
| EntityUnsnapped | EntityId, TargetId |
| EntityStateChanged | EntityId, StateName = new named state |
| OverlapStarted, OverlapEnded | EntityId, OtherEntityId, numeric Ratio comparison |
| VariableChanged | VariableId, exact typed Value, numeric comparison for integer/float values |
| TimerElapsed | TimerId |
| EntityVisibilityChanged | EntityId, Boolean = Visible |
| EntityLockChanged | EntityId, Boolean = Locked |
| EntityInteractionEnabledChanged | EntityId, Boolean = Enabled |
| SymbolRevealed | SymbolId |

Filters combine with AND. Empty optional IDs mean any source; IDs are ordinal and case-sensitive. Overlap entity ordering follows authored pair order. Numeric event filters use linear comparisons on the payload; use a Rotation condition for circular angle matching against current state. Boolean variables use the typed Value filter, not the generic Boolean filter.

Loaded, Reset, Completed, Unloaded, InteractionCancelled, RuleExecuted, RuleDiagnostic, and PresentationRequested cannot trigger rules. Teardown/cancellation pose updates are never carried into a new generation. Diagnostic/presentation events cannot cause recursive rule execution.

## Condition library

No condition mutates state. Empty rule conditions mean unconditional. ALL/ANY require at least one child; NOT exactly one. Leaves cannot have children. Maximum depth 16, at most 256 expanded nodes per rule.

| Condition | Meaning |
| --- | --- |
| Position | Entity center matches explicit X/Y or a referenced snap target, within inclusive Euclidean tolerance |
| Distance | Center distance between two different entities, using numeric comparison/tolerance |
| Rotation | Circular angle distance from Number or a referenced target rotation, within tolerance [0,180] |
| NamedState | Exact logical-state name; validated against Toggleable states |
| Visible / Locked | Current boolean matches the configured Boolean |
| SnappedTo | Current membership equals ReferenceId |
| TargetOccupied | Derived occupancy equals Boolean |
| Overlap | Positive intersection and ratio >= Number in [0,1] |
| Boolean | Declared boolean variable equals Boolean |
| Integer | Declared int32 variable compared to an integer Number; tolerance must be zero |
| Float | Declared finite float variable compared with an explicit nonnegative Tolerance (zero means exact) |
| SequenceComplete / SequenceProgress | Completion boolean or comparison against a nonnegative integer progress count |
| All / Any / Not | Nested AND / OR / NOT |

Numeric equality is abs(actual−expected) <= tolerance; inequality is its complement. Less/Greater require the value beyond the tolerance band; LessOrEqual/GreaterOrEqual include that band. Position/rotation use inclusive tolerance. Phase 2 overlap semantics are preserved: intersection area / smaller **rotated AABB** area; edge contact is not overlap even at threshold zero. These are not pixel/polygon queries.

## Actions and failure behavior

| Actions | Behavior and requirements |
| --- | --- |
| SetPosition / SetRotation | Reuse MoveEntity / RotateEntity; require Draggable / Rotatable; movement bounds/axes are validated |
| SetState | Reuse ChangeEntityState; require a valid Toggleable state |
| RevealEntity / HideEntity | Update visibility, emit changed-only event, reevaluate overlap; hiding cancels capture |
| LockEntity / UnlockEntity | Update lock, emit changed-only event; locking cancels capture |
| EnableInteraction / DisableInteraction | Change pointer eligibility; disabling cancels capture |
| SnapEntity / UnsnapEntity | Reuse validated snap capabilities, filters, tolerances, occupancy, and locks |
| SetVariable / AddVariable | Exact declared type; Add accepts numeric values, including negative decrements |
| ResetSequence | Progress=0, Complete=false |
| RevealSymbol | Add known symbol once and emit changed-only event; no puzzle completion |
| RequestSound / RequestFeedback | Emit a PresentationRequestEvent with a nonempty request key and optional entity ID |
| StartTimer / CancelTimer | Operate on a declared timer ID; starting replaces that ID's previous deadline; cancelling inactive declared ID is harmless |
| EnableRule / DisableRule | Change only runtime enabled flag; current action list still finishes unless an action fails |

Pose/named-state/snap commands respect locks. Visibility/lock/input-control commands can operate on locked entities so UnlockEntity remains possible. SetRotation uses the capability's normalization/constraints. Snap may fail dynamically when its target is occupied or the current pose is outside tolerance.

Static errors reject the entire definition before replacing a loaded level. A runtime command failure stops the remaining actions for that rule, emits RuleDiagnosticEvent with rule ID/action index/kind, and emits RuleExecutedEvent(Succeeded=false). **Earlier effects remain applied; no transactional rollback is implemented.** Secondary events from earlier successful actions still process normally. Failed attempts consume the execution-policy budget and cooldown. Integer overflow or nonfinite float additions fail rather than silently wrapping.

Sound requests are delivered through GameplayController.FeedbackRequested; no sound clips/audio bank are bundled. Visual requests flash an existing EntityView and show placeholder feedback text. A compiled presentation subscriber can map sound keys to local clips later; the domain never calls Unity audio/rendering APIs.

## Policies, variables, and sequences

Once allows one attempt per generation. Repeat has no per-rule count bound. Bounded allows MaximumExecutions attempts (>0). Cooldown requires positive seconds; an optional positive cooldown can also constrain any other policy. The first attempt is eligible immediately. Failed conditions consume nothing. Enabling a previously attempted one-shot does not erase its counter; Reset creates a fresh generation.

Variable types are Boolean, Integer (int32), and finite Float (System.Single). No coercion, expressions, arbitrary property access, or scripting. Set/add reject incompatible values. VariableChangedEvent contains previous and new typed values and is emitted only on actual change. Reset restores authored initial values. Runtime dictionaries are read-only to consumers; mutations go through RuleEngine.SetVariable or actions.

A sequence stores only bounded progress/completion, not an unbounded event history. For each event kind used by a step, compare against the next required step. A wrong event of a relevant kind resets progress to zero if ResetOnInvalid=true; it is otherwise ignored. Unrelated event kinds are ignored. An invalid event does **not** automatically restart a prefix. A completed sequence stays complete until ResetSequence or level reset. Trackers update once per dequeued event before rule conditions; repeatedly querying a sequence is side-effect free. Maximum 128 steps and 128 trackers.

## Timers, pause, and stale-work protection

IGameplayClock exposes a finite monotonic Now. ManualGameplayClock provides deterministic Advance for tests. RuleScheduler converts raw elapsed clock time into active gameplay time, discarding intervals while paused, including intervals without intermediate pumps. Equal due times fire in stable start order. Start replaces a same-ID timer. Zero-duration starts are eligible only at the **next pump**, never recursively within the current rule boundary.

Presentation advances its ManualGameplayClock with scaled Time.deltaTime, only while Started and unpaused, and skips the first delta following pause/focus transitions. Thus app suspension and Unity timeScale=0 do not unexpectedly advance timers. An explicit Session.SetPaused pauses the entire rule pump and cancels active input; custom pause systems should use it. Callbacks after resume rebaseline the scheduler rather than applying wall-clock suspension time.

Reset/unload/transition dispose queues and cancel all timers. Completion also disposes queued/timed work and rejects subsequent operational publications. A publisher must retain the session Generation captured when it attaches and call Session.Publish(event, generation). Resetting to the same level ID still changes generation; using only LevelId is insufficient. Old service references reject work after disposal.

## Limits and diagnostics

Defaults: 128 rule attempts per processing cycle, 1024 queued events. Authoring allows limits in [1,100000], at most 2048 rules, 128 timers/trackers, 128 actions per rule, depth 16/256 nodes per tree, and 128 steps per sequence.

Exceeding a queue/execution limit clears queued work and timers and latches RuleEngine.Faulted. Interaction/rendering remain alive; Reset restores a fresh engine. RuleDiagnosticEvent and LastDiagnostic explain the stop, and the scene displays/logs it. The engine does not silently discard a failure or continue a runaway chain next frame. Direct self-triggering variable/state/timer configurations receive conservative authoring warnings; this is not a complete static graph/cycle proof. Multi-rule cycles are bounded dynamically. Intentional repeated timers spanning separate pumps remain scheduled behavior, not one unbounded synchronous chain.

## Future environment integration

Phase 4 can implement compiled domain modules owning physical/environmental state. Use Session.Publish with a captured generation for typed events. Add a whitelisted event kind/payload matcher and validator for new events (for example ObjectIgnited), extend RuleConditions with read-only queries against that module's authoritative state, and route new whitelisted actions to its validated command API. RuleExecutionContext is the explicit dependency seam; expand it when a real module exists rather than adding unused water/fire/wind managers now.

A module owns its state, exposes read-only query methods, receives commands, and participates in session disposal/reset. It must never update presentation transforms as the source of truth. Add a capability/query/action once in engine code; individual levels keep using authored data. There is no dynamic reflection, arbitrary expression evaluator, downloaded code, Unity Physics dependency, or generic async workflow engine.

## Known limits

Synchronous observation subscribers must not throw. The engine prevents recursive pumping but does not isolate arbitrary subscriber exceptions. Call processing at operation boundaries, not between a gesture's internal updates. Runtime rule data is not a save-game contract. Inspector trees use child indices; changing list order requires updating references. Future external event/condition/action kinds require compiled whitelisted code and validation, not runtime plugins. Physical-device findings and measured workload results are in VERIFICATION.md; there is no implied 60 FPS device claim.

## Phase 4A additions

The PhysicsSystem/IPhysicsDriver seam now implements the first compiled environment extension. Physics contact/mode kinds are whitelisted, new conditions query committed state/current native geometry, and physics actions use validated domain commands. Existing event limits, guarded FIFO ordering, policies, and failure semantics remain. On physical levels gameplay time advances per committed fixed step and rules pump after contact/pose commitment; rendering remains read-only. See PHYSICS_SYSTEM.md for units, controls, queries versus contact event history, lifecycle, and restrictions. No force-field/optics/liquid/thermal module is added.

## Phase 4B environmental extension

The existing FIFO supports typed field configuration/membership, magnetic-range and polarity events; current-state environmental conditions; and explicit field/polarity commands. Optional Field Id filters select field events. Commands retain ordered partial-failure semantics and existing cycle/queue limits. Force application occurs only at the existing native fixed-step boundary; conditions/configuration are current-state reads. See FORCE_FIELDS.md for parameter mappings, membership timing, ownership and authoring examples.

## Phase 4C optical extension

Optics evaluates a complete cached/bounded solution before the existing guarded ProcessRules pump. OpticalEvent triggers filter by Source Id or Receiver Id; validated actions update configuration and dirty paths. Receiver/shadow queries retain their last complete solution until the next boundary, while direct source configuration reads reflect commands immediately. Reentrant evaluation from observers is rejected. Existing FIFO/policy/partial-failure semantics remain unchanged. See OPTICS_SYSTEM.md for parameter tables and sample/ray/energy/lifecycle contracts.
