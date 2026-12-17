# Architecture — Phases 1–4D

## Boundaries

| Assembly | Responsibility | References |
| --- | --- | --- |
| Naghsh.Core | Immutable definitions, validation, state, events, session lifecycle, interaction commands/gestures/overlap, queued rules, variables, sequences, gameplay clock/timers, pure physics definitions/state/ports/queries/contact aggregation, bounded force fields and pure optics | .NET only; no Unity engine references |
| Naghsh.Content | ScriptableObject authoring, snapshot adapter, local prefab bindings | Core, Unity, uGUI |
| Naghsh.Presentation | Scene ownership, entity views, safe area, unified pointer adapter, entity feedback, fixture UI, isolated Unity 2D physics adapter/gizmos, committed optical Canvas visuals | Core, Content, uGUI, Input System |
| Naghsh.Editor | Configuration, fixture generation, scene creation, development build | Core, Content, Presentation, editor APIs |
| Naghsh.EditModeTests | Domain and authored-content tests | Core, Content, Unity Test Framework; Editor only |
| Naghsh.PlayModeTests | Actual scene lifecycle integration | Core, Content, Presentation, uGUI, Unity Test Framework |

The reserved Game, persistence, art, audio, and symbol folders intentionally have no empty assemblies. No circular references or singleton managers are required. The presentation controller owns and disposes one GameSession. A local content adapter converts authored assets into domain definitions and a copied prefab lookup table.

## Models

`LevelAsset` is the initial Unity authoring format, with private serialized Inspector fields. `CreateDefinition` validates it and produces an immutable `LevelDefinition`: stable ID, schema version, content revision, display name, entities, available symbols, ordered answer, variables, sequences, timers, inline rules/limits, and reserved hint/legacy external rule references. All input collections are copied and exposed through read-only wrappers; nested definitions have getter-only values. The ScriptableObject is never used as mutable runtime state.

`EntityDefinition` contains a local ID, stable asset ID, initial position/rotation/size/visibility/logical state/lock/snap membership, category, and immutable composed capabilities. LevelDefinition also includes snap targets. `SymbolDefinition` contains an ID and display text. `AnswerDefinition` contains ordered symbol IDs. Runtime `LevelState` owns a fresh dictionary of mutable `EntityState` objects and a lifecycle status. Positions use floats but logic has no randomness, Unity physics, or platform-dependent inputs; timers/cooldowns use an injected gameplay clock. Serialization attributes mark domain model intent; there is no save format or serializer contract in Phase 1. Future JSON import should use versioned DTOs that construct these models and pass the same validators. Unity JsonUtility is used only with Unity authoring fields, not as a domain persistence serializer.

Prefab bindings stay outside the pure domain. Phase 1 presentation accepts UI Graphic prefabs; arbitrary world-space sprite prefabs are not supported. Prefab assets remain shared, while every instantiated entity object and domain state is owned by its current level presentation. Asset IDs provide a future local/asset-package lookup seam; no remote delivery or code execution is included.

## Lifecycle

1. **Initialize** makes a new session ready (idempotent).
2. **Load** validates before replacing the current level, unloads any old level, assigns the immutable snapshot, creates fresh state in Loaded status, and emits Loaded.
3. **Start** transitions Loaded → Started and emits Started; other statuses are rejected.
4. **Reset** replaces every runtime entity state from the snapshot, transitions to Started, and emits Reset. A completed level can begin a new attempt this way.
5. **Complete** transitions Started → Completed before emitting the completion event. Repeated calls, including reentrant completion from a handler, return false without another event. Answer evaluation will invoke this in a later phase.
6. **Unload** clears level references before emitting Unloaded; repeated unload is harmless.

`PuzzleEvent` is an immutable typed event with a kind and stable level ID. Event subscriptions are session scoped. The controller's unload handler deactivates, detaches, and destroys old views and target markers; Reset reuses entity views while replacing runtime state. On scene destruction the controller removes button and session subscriptions, disposes the session, and clears remaining views. There are no per-entity subscriptions. Observation subscribers remain synchronous and must not throw. Rules use an explicit FIFO queue and cannot pump recursively from a publishing callback; secondary rule events execute after the current event boundary. Session generations protect resets/transitions and completion disposes pending work.

## Validation

Pure validation reports missing IDs, duplicate entity/symbol IDs, invalid schema/revision, nonfinite positions, missing asset IDs, empty answers, and unknown answer symbols. The Unity adapter additionally checks missing prefab references, UI prefab requirements, and conflicting asset bindings. Invalid authored data is rejected before instantiation. Hints and legacy RuleIds remain unsupported; inline rule definitions and every condition/action/trigger reference are validated before state creation. Global uniqueness of level IDs across a catalog is not yet enforced.

## Presentation and configuration

The committed reusable scene uses an overlay canvas, width-scaled 720 × 1280 reference layout, normalized vertical regions, safe-area anchors, a clipped puzzle viewport, entity container, header, answer and symbol placeholders, and Reset/Hint/Submit controls. Next DEV Level is an explicit fixture tool. UI input is provided by an InputSystemUIInputModule. Canvas buttons support mouse input in desktop Editor and touch on device. Runtime sets targetFrameRate to 60; actual frame pacing remains device/platform dependent.

Existing URP settings, sample scene, input action asset, package versions, build profile, and Unity-managed SDK/NDK/JDK paths are preserved. The build menu temporarily selects bundled Android tools and restores existing External Tools paths afterward. The development scene is first in the global scene list; the APK command explicitly builds this scene only. Native text is placeholder Latin glyphs: Persian shaping, RTL layout, accessibility, production assets, pooling, persistence, and dynamic content loading remain future work.

## Phase 2 interaction integration

GameSession creates and owns one InteractionSystem per loaded/reset state. Cancellation occurs before old state is discarded. Occupancy is derived from runtime snap membership. Pointer capture and selection are transient service state; durable transforms, logical state, locks, and membership live in EntityState. Unity pointer events are adapted into pure PointerSamples. Views synchronize from state each frame without rebuilding during a gesture. Assembly boundaries are unchanged; PlayModeTests additionally references Unity.InputSystem for virtual-device tests.

[Interaction system](INTERACTION_SYSTEM.md) defines gestures, configuration validation, command permissions, overlap semantics, cancellation, typed event payloads, and Phase 3 integration limits.

## Phase 3 rules and extension boundaries

GameSession now owns RuleEngine and RuleScheduler alongside InteractionSystem. LevelState contains read-only variable/rule/sequence maps and revealed symbols; their runtime values/counters/enabled flags are separate from immutable definitions. Reset/unload/completion dispose queued/timed work. Generation plus level/status checks reject stale publications. LevelStartedEvent retains the existing Started enum value.

Rule triggers are indexed by kind and sorted by priority/authored order. Conditions are pure queries; actions reuse validated domain commands. Presentation advances the injected clock with scaled gameplay time and pumps once in LateUpdate, skipping suspended/resume intervals. Sound and visual actions publish presentation requests; no Unity audio/rendering dependency enters Core. Symbol-bank text refresh is event-driven, and snap lookup avoids per-frame LINQ sorting/closures.

Inspector DTOs use flat condition nodes with validated child indices, copied into immutable nested trees. No recursive Unity serialized graph, dynamic scripting, method reflection, node editor, or per-fixture runtime script is introduced. Six assembly boundaries and dependency directions are unchanged.

Read [RULE_ENGINE.md](RULE_ENGINE.md) for scheduling, failure semantics, safeguards, filters, typed values, pause and generation handling, and compiled extension points. Read [PUZZLE_AUTHORING.md](PUZZLE_AUTHORING.md) to create a puzzle through Inspector data. Future environment modules own authoritative state and expose typed events, read-only queries, and validated commands through these explicit seams; no environmental placeholders are implemented.

## Phase 4A native physics integration

Physics is opt-in per EntityDefinition. PhysicsBodyDefinition/PhysicsColliderDefinition/PhysicalMaterialDefinition/PhysicsWorldDefinition are immutable, and LevelState owns PhysicsBodyState. PhysicsSystem owns explicit command/query boundaries through a pure IPhysicsDriver port. GameSession creates/disposes the service with the generation, after validation and alongside interactions/rules. Core remains independent of Unity Physics APIs; the six assembly definitions are unchanged.

PuzzlePhysicsAdapter lives in Presentation because it translates domain data/state into Unity components, just as EntityView translates state into UI. It creates a private LocalPhysicsMode.Physics2D scene and manually steps Unity's native solver at 1/60 s by default. Rigidbody2D/Collider2D objects never live under the scaled canvas. Fixed conversion is 100 puzzle units/metre. Global gravity/layer settings are preserved; local gravity is a native per-body force.

Free dynamic poses are native-owned. Held poses use kinematic ownership and collision sweeps; frozen/locked/snapped bodies are static. Rules reuse the same physics-aware command path. All simulation poses and contact sets commit before queued rules run; views only read state or presentation interpolation. Current-shape queries avoid stale manifold results after a direct pose command. Contact transitions remain fixed-step snapshots, distinct from Phase 2 AABB overlap.

Native contact/trigger queries use reusable buffers and pair-local broadphase/geometry, not full-scene scans. Collider-pair observations deduplicate into canonical entity relationships. No rule executes inside Unity collision callbacks (this adapter needs none). Session disposal disables bodies, destroys native resources, unloads the local scene, clears contacts, and rejects old generations. Pause clears backlog and cancels capture before suspending physics; completion stops physical gameplay.

Read [PHYSICS_SYSTEM.md](PHYSICS_SYSTEM.md) for precise ownership/order, command compatibility, material/collider authoring, constraints, query/event semantics, contact limits, safe dragging restrictions, and verification. Wind/magnetism are added in Phase 4B; liquids/thermal/optics remain deferred.

## Phase 4B environmental integration

GameSession owns a pure ForceFieldSystem beside PhysicsSystem. Immutable ForceFieldDefinition and optional body/material MagneticResponseDefinition snapshot through the existing Content assembly. Runtime fields/poles/gust/membership are isolated per session. PuzzlePhysicsAdapter invokes bounded force accumulation before native simulation and commits membership after authoritative body snapshots. One capped environmental ApplyForce reaches each eligible body through the existing port. No second solver or transform owner is introduced. Rules access typed environmental events, current-state queries and validated commands through the existing context and FIFO. The six assembly definitions remain unchanged. See FORCE_FIELDS.md for exact order, ownership, event and lifecycle contracts.

## Phase 4C optical integration

GameSession owns a pure OpticalSolver built from immutable OpticalDefinition/source/surface/material/receiver/sample data. Its runtime configuration, geometry cache, complete solutions, duration and transition history are session scoped. Standard Content DTOs and OpticalMaterialAsset presets extend existing Inspector authoring. ProcessRules evaluates optics against committed interaction/native transforms before pumping FIFO rules. Runtime optical commands mark paths dirty; subsequent geometry queries see the last complete solution until the next boundary. Relevant owner poses/visibility/collider flags invalidate the cache; static paths reuse contributions while gameplay-clock durations advance. No physics callback, shader or rendered pixel can run optical rules.

URP 2D 17.6.0 APIs were inspected locally. Overlay Canvas entities are visualized using OpticalPresentationAdapter, which draws committed paths/boundaries and sampled targets with one noninteractive graphic, without adding Unity lights or changing the renderer. Optical participants render committed poses rather than interpolated native poses, preserving endpoint alignment. Reset replaces state and cache; unload/completion dispose work and remove presentation. The six assemblies and original fifteen fixture assets are preserved; Optical Levels adds five technical fixtures. See OPTICS_SYSTEM.md for precise geometry, energy, sample, lifecycle and limit contracts.

## Phase 4D liquid integration

GameSession owns LiquidSimulation beside the existing physics/environment/optics services. Immutable liquid/container/source/drain/connection/valve/receiver/response definitions snapshot through existing Content DTOs. Runtime volumes/reserves, controls, bounded flow pulses, accounting and membership are session scoped. Stable-ID snapshot allocation reserves starting volume/capacity, audits conservation and commits atomically. Explicit overflow is bounded and accounted. Buoyancy applies capped forces through PhysicsSystem before the existing Unity native step; no second solver or transform authority is introduced.

Nonphysical liquid levels advance a bounded accumulator inside the existing controller LateUpdate, using the existing fixed timestep and gameplay-clock/rule callback. Physical levels commit liquid flow before forces/native simulation; post-commit liquid transitions publish at the guarded rule boundary before optical evaluation and FIFO pumping. One reusable Canvas adapter draws committed fills/streams/labels, and liquid participants render committed body poses. Six assemblies, packages, previous twenty fixture/material assets and old count APIs are preserved; FullDevelopmentLevelCount exposes all twenty-five. See LIQUID_SYSTEM.md for full contracts.


## Production chapter layer (Chapter 01)

Added on top of the engine without changing its ownership rules:

- `Naghsh/Engine/Answers` — `AnswerSession` (authored slots, ordered or unordered comparison, idempotent submission, reset) and `HintSequence` (authored hints, revealed one at a time). Pure domain, no Unity.
- `LevelDefinition.Hints` and `AnswerDefinition.Ordered` extend the immutable snapshot; `LevelAsset` authors them (`hints`, `answerOrdered`) and `LevelValidator` checks identifier uniqueness and per-level limits.
- `Naghsh/Infrastructure/Persistence/ProductionProgress` — one 31-bit completion mask behind the `IProgressStore` port; `PlayerPrefsProgressStore` is the only Unity-touching implementation.
- `Naghsh/Infrastructure/Content/SymbolLibraryAsset` and `SocketLibraryAsset` — chapter-wide glyph and socket artwork keyed by authored identifier, so no alphabet is assumed and no level bakes its own bank.
- `Naghsh/Presentation/Production` — `ProductionTheme` (palette and generated UI sprites), `ProductionHud` (interface, answer entry, hints, chapter panel, progression, restrained feedback) and `ProductionOpticalGraphic` (committed light paths, source glow and a convex-hull umbra derived from the same authored surfaces the solver samples).
- `GameplayController` gains a production catalog beside the development catalogs, an explicit mode switch (`IsProductionLevel`), `LoadProductionLevel`, `CompleteSession`, `AdvanceAfterCompletion` and `EnterProductionChapter`. Completion is only reachable through `AnswerSession.Submit`; the controller never completes a level by itself.
- Development fixtures keep their own entry point (`LoadLevel`) and their original chrome; production UI hides itself for them, and production levels never enter the development catalog.
- Authoring is unchanged in kind: `Naghsh/Editor/ProductionFixtures` creates art, prefabs, libraries, materials and level assets and wires the shared scene; `Naghsh/Editor/ChapterPreview` composites review images. No level-specific runtime script exists.
