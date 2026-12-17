# Authoring a rule-driven puzzle

## Create content without level-specific scripts

1. Create a Level Definition through Assets → Create → Naghsh. Assign a stable Level Id, schema 1, positive content revision, and display name. Keep Hint Ids and legacy Rule Ids empty; use the inline Rules list.
2. Add entities with stable IDs, local UI Graphic prefabs, centered position/size/rotation, initial visibility/logical state/lock/input-enabled flags, and reusable capabilities. The runtime normalizes prefab root anchors/pivot/scale; authored state controls its pose.
3. Add available answer symbols and a nonempty ordered answer referencing them. This only validates content; final answer-entry UI is not implemented.
4. Configure snap targets and capability references as needed. Follow INTERACTION_SYSTEM.md for axes, bounds, angular constraints, tolerance and occupancy semantics.
5. Declare level Variables with stable IDs and initial Boolean/Integer/Float values. Declare Timer Ids and any Sequence trackers. Every referenced ID must be declared in the same level.
6. Add Rules: ID, enabled flag, trigger and optional filters, condition nodes, ordered actions, priority, policy/count/cooldown. Empty optional source IDs mean any source. Empty condition list means always eligible after trigger/policy checks.
7. Select the level asset and click **Validate Level and Print Rule Summaries**. Fix every error; review cycle warnings. No partial level initialization occurs if validation fails.
8. Add the asset to Gameplay → Development Levels in the shared Gameplay scene. Save. Play in a portrait Game view, navigate with Next DEV Level, and test Reset, incorrect input, repeated input, pause, and level switching.

Rules are immutable snapshots at load; changing Inspector data while playing will not edit the current snapshot. Reset restores that loaded snapshot. Load/reload after changing authoring data.

## Standard Inspector condition trees

Conditions is a flat serialized list describing a tree. Root is index 0. Each ALL/ANY/NOT node's Children list contains indices in the same Conditions list. Leaf nodes have no children. Every authored node must be reachable exactly once. This avoids recursive Unity serialization and persists through save/reopen/build. Duplicate parents, invalid indices, cycles, unreachable nodes, and depth >16 are rejected. Do not reorder nodes without updating child indices.

Example: all pieces are snapped correctly:

| Index | Kind | Entity Id | Reference Id | Children |
| --- | --- | --- | --- | --- |
| 0 | All | | | 1, 2, 3 |
| 1 | SnappedTo | piece-0 | socket-0 | |
| 2 | SnappedTo | piece-1 | socket-1 | |
| 3 | SnappedTo | piece-2 | socket-2 | |

Nested example: `(visible AND (flag OR NOT locked))`:

| Index | Kind | Parameters | Children |
| --- | --- | --- | --- |
| 0 | All | | 1,2 |
| 1 | Visible | EntityId=piece-0, Boolean=true | |
| 2 | Any | | 3,4 |
| 3 | Boolean | ReferenceId=flag, Boolean=true | |
| 4 | Not | | 5 |
| 5 | Locked | EntityId=piece-0, Boolean=true | |

A Position condition uses Position X/Y or a snap-target ReferenceId, plus Tolerance. Rotation uses Number degrees or a target with an authored rotation; tolerance is circular. Integer/Float conditions use variable ReferenceId, Number, Comparison, and explicit Tolerance (integer tolerance zero). Overlap Number is intersection/smaller-AABB threshold, not a pixel threshold.

## Example A: Assembly and Reveal

The committed `dev-rules-assembly` asset is index 5. Three draggable pieces have 45-degree tap rotation and individual targets requiring 0/90/45 degrees. Snap targets initially leave pieces unlocked. One rule listens for EntitySnapped from any entity, with an ALL condition containing SnappedTo, Position, and Rotation tests for each piece.

Ordered actions: LockEntity for each piece, RevealEntity clue-A, RevealSymbol A, RequestSound assembled, RequestFeedback reveal targeting clue-A. Policy Once. The symbol/clue remains hidden until all tests pass. Sound is a presentation request, not a bundled audio clip. Revealing A leaves the level Started; answer validation is separate.

## Example B: Sequence Lock

The `dev-rules-sequence` asset is index 6. Four tappable buttons form the sequence button-0 → button-2 → button-1 → button-3. The tracker has ResetOnInvalid=true. A wrong EntityTapped source resets to zero; other event kinds do not reset it. A completed tracker persists until reset.

One rule triggers on any EntityTapped and checks SequenceComplete(lock-sequence). Actions SetState(lock, open), RevealEntity(clue-B), RevealSymbol(B), RequestFeedback(lock-open), then lock the buttons. The virtual lock has Toggleable states closed/open with ToggleOnTap=false and Initial Interaction Enabled=false, allowing commands while preventing pointer input.

## Example C: Delayed Chain Reaction

The `dev-rules-chain` asset is index 7:

1. Tapping switch toggles off→on. A rule filtered to EntityStateChanged(switch,on) enables relay interaction, sets relay=active, and increments integer activations.
2. EntityStateChanged(relay,active) starts declared timer reaction-delay for one gameplay second.
3. TimerElapsed(reaction-delay) sets receiver=done.
4. EntityStateChanged(receiver,done) reveals clue-C and symbol C and requests visual feedback.

Each reaction is authored as its own one-shot rule. Secondary events queue after the current event's rule boundary. Reset during the delay restores off/idle/waiting, activations=0, hidden clue/symbol, zero counters, and no timer. Switching levels prevents an old timer from revealing anything in the new generation.

## Policies and pitfalls

- Once counts attempts, including runtime failures. Use Bounded for N attempts, Repeat for unrestricted matching triggers, or Cooldown with positive seconds. Optional cooldown may also constrain another policy.
- Conditions evaluate **current state** immediately before execution. Event filters inspect the triggering payload. For example a delayed VariableChanged event may refer to value 1 while the current variable already equals 3.
- Integer and Float are different types; assignments/increments do not coerce. Use negative numeric AddVariable values to decrement. Float comparisons use authored tolerance.
- SetPosition/SetRotation/SetState require the corresponding capabilities. Input-disabled entities can still receive commands. Locked pose/state/snap operations fail until UnlockEntity.
- Timer IDs and rule/variable/sequence/symbol/target references must exist. Starting an active timer replaces it; cancelling a declared inactive timer succeeds. Zero duration waits for the next pump.
- A failed action stops later actions but does not undo earlier ones. Inspect RuleDiagnostic and RuleExecuted(Succeeded=false); do not assume transactions.
- RuleExecuted/diagnostic/presentation events are not rule triggers. Execution/queue overflow stops the level rule engine until Reset, with a visible diagnostic.
- Do not write rule subscribers that call Unity transforms or recursively pump rules. Compiled event observers should not throw.

See RULE_ENGINE.md for complete contracts, numeric comparisons, scheduler pause behavior, limits, and compiled extension points for Phase 4.

## Phase 4A: opt-in physics authoring

1. Add existing wood/stone/iron/glass/rubber/ice Physical Material assets to the level's Physical Materials list (or create a new preset with a stable ID, friction/restitution, optional default mass).
2. On an entity, enable Physics and choose Static/Kinematic/Dynamic. Reference a material ID. Set mass, gravity, damping, constraints, initial velocities, collision detection, and optional interpolation. Static/kinematic bodies must disable gravity/set scale zero.
3. Add 1–8 collider definitions with stable local IDs. Box uses Size, Circle uses Radius, Polygon uses 3–16 simple vertices. Offset/geometry/velocities/gravity are in puzzle units; 100 units = 1 metre. Configure triggers, enabled flags, layer/mask, and optional coefficient overrides. Masks must be symmetric; fixtures use layer 0 only.
4. To drag, use a non-static body with exactly one enabled solid collider. Match Vertical/Horizontal drag to a frozen X/Y body axis. Manual rotation is restricted to safe centered-circle/trigger-only geometry. Composite dragging and solid angular sweeps are deliberately unsupported and validated.
5. Add CollisionStarted/Ended, TriggerEntered/Exited, or PhysicsBodyModeChanged triggers, with canonical EntityId/OtherEntityId filters. Contact numbers filter relative speed; a mode filter uses Filter Body Mode/Body Mode. For an event between ball and goal, ball is first by ordinal ID order.
6. Add PhysicsTouching/PhysicsInsideTrigger/PhysicsMode/PhysicsMass/PhysicsSpeed/PhysicsMaterial conditions. Contact pair conditions use EntityId/OtherEntityId; mode uses BodyMode; material uses ReferenceId; mass/speed use numeric comparisons. Inside means overlap with a trigger, not full containment.
7. Add ApplyForce/ApplyImpulse (Position X/Y in N/Ns), ApplyTorque (PhysicsValue in Nm), velocity/gravity/freeze/wake/sleep actions, or collider enable/disable by local ReferenceId. Motion commands require compatible body/ownership state. Existing SetPosition/SetRotation/Snap actions route through the physics driver rather than Unity view transforms.
8. Validate before Play. Select physical EntityViews in the Scene view during Play to see collider/trigger gizmos. Reset while moving/held, switch levels, and test pause/resume. The Physics Levels array appends to the original eight-entry catalog in the same scene.

Examples are the three committed physics assets: dev-physics-gravity (goal reveal D), dev-physics-pressure (trigger occupancy plus >=2 kg rule reveals E), and dev-physics-domino (tap impulse/torque, native collision chain, final trigger reveals F). Pressure is an authored mass check, not a load-cell model. Physics release has no automatic throwing; explicit impulse rules provide launches. See PHYSICS_SYSTEM.md for casts, blocked-origin rollback, trigger sampling, queries, exact simulation order, and supported ranges. No environmental simulation or per-fixture runtime script is required.

## Phase 4B force-field authoring

Declare Force Fields on the level with stable IDs, shape/dimensions, normalized direction intent, nonnegative strength, falloff, force cap, filters and optional owner. Configure body Wind Response and optional Override Magnetism, or shared material magnetic data. Allow Polarity Change explicitly before using SetMagneticPolarity. Add typed Field Id trigger filters, environmental conditions and actions through the standard rule lists. Validate references, dimensions, numeric bounds and ownership before play. Example assets dev-fields-wind, dev-fields-key, dev-fields-polarity and dev-fields-chain occupy indices 11–14. See FORCE_FIELDS.md for parameter mappings, initial membership, rule timing, restrictions, exact calculations and reset behaviour. Buoyancy remains deferred to Liquids.

## Phase 4C optical authoring

On the level Optics section, declare Optical Material assets, Sources, Surfaces, Light Receivers and Shadow Receivers. IDs must be unique across the optical declarations. Sources/surfaces/receivers may reference owning entities; all local offsets use puzzle units/degrees and authoritative transforms. Sources use optical visibility masks independent of physical collision layers. Reused physical collider geometry requires a declared owner/collider and zero competing optical pose. Mirrors use segment width and local +Y front normals; Two Sided controls backside reflection. Circle mirrors are rejected.

Configure receiver minimum intensity, optional expected RGB/tolerance, hysteresis, source filters and required gameplay duration. Shadow samples explicitly mark both required shadow and required illumination; include negative samples to reject a blanket occluder. Source/Receiver Id trigger filters select typed optical events; Reference Id selects conditions/actions. RGB actions use Position X/Y for R/G and Physics Value for B, preserving the existing serialized action format. See OPTICS_SYSTEM.md for complete parameter tables and event/query timing.

Create missing examples with Naghsh → Create Missing Optical Fixtures. The standard validation button prints optical counts/limits and rule summaries before Play. Optical Levels appends indices 15–19 to the shared scene; CompleteDevelopmentLevelCount is twenty. Reset restores source/material/surface data, mirror/entity transforms, receiver/shadow state, duration and transition history. No per-level runtime script, URP migration or GPU readback is used.

## Phase 4D liquid authoring

Declare one water-model liquid and upright rectangular containers with capacity/initial volume, bottom-centre local position, size, optional owner and explicit overflow policy. Add finite or explicitly infinite sources (infinite supply field zero), drains, one-way connections and per-connection valves. Use Constant/Gravity for continuous snapshot flow, Commanded for measuring actions, and Overflow only for a declared acyclic overflow route. A valve controls one edge. Hidden regions retain their volume and backpressure flow; rotating vessels are rejected.

Opt in buoyant bodies through Physics → Override Liquid Response, or authored material defaults. Configure effective displaced VU, submerged proxy size, multiplier, resistance and force cap; mass/displacement determine floating, not material names. Use the Liquid Target Id trigger filter, Reference Id for liquid queries/actions, and Entity Id for submerged bodies. Existing numeric/typed variables and tap/toggle rules implement vessel selection and valves without fixture scripts. See LIQUID_SYSTEM.md for all parameter tables and exact conservation/publication semantics.

Liquid Levels appends indices 20–24; FullDevelopmentLevelCount=25 is the current full navigation API. Reset during flow, background/resume and level transitions must restore reserves/volumes/controls/accounting/membership along with existing body/rule state. The standard Inspector validation prints liquid counts and snapshot/cycle scheduling notices. Create missing examples with Naghsh → Create Missing Liquid Fixtures. Thermal/fire and wetness remain deferred.
