# Phase 4A — Physics Foundation

## Boundaries and coordinates

Physics is opt-in through EntityDefinition.Physics. All eight original levels have null physics definitions and keep their original state/interaction/rendering path. The existing six assemblies remain: definitions, state, commands, queries, contacts, and events live in the pure C# Core; ScriptableObject snapshots live in Content; the Unity adapter and gizmos live in Presentation; preset/fixture tooling lives in Editor.

PuzzlePhysicsAdapter creates an isolated Scene with LocalPhysicsMode.Physics2D and uses Unity's built-in PhysicsScene2D.Simulate. It is not a custom solver and does not change global Physics2D gravity, simulation mode, layer matrix, SDK paths, packages, or render pipeline. Native bodies/colliders exist in that unrendered local scene, independently of the canvas. UI EntityViews display committed domain poses.

**100 puzzle units = 1 metre.** Positions, collider dimensions/offsets/vertices, velocities, gravity, contact points, and relative velocities use puzzle units (and seconds) in authored/domain data. The adapter converts them to/from metres. Angular values use degrees/degrees per second. Mass is nominal kilograms. Forces/impulses use Newtons/Newton-seconds; torque uses Newton-metres. Screen size, pixel density, canvas scaling, and safe-area layout affect pointer/view conversion only, never simulation size or gravity.

## Configuration

A physics body has Static/Kinematic/Dynamic mode, explicit mass or a material's default mass, gravity enabled/scale, linear/angular damping, freeze X/Y/rotation constraints, initial velocities, Discrete/Continuous detection, optional interpolation, initial frozen state, and 1–8 colliders. Level gravity defaults to (0,−981) puzzle units/s². Static/kinematic bodies must disable gravity/set scale zero; static or initially frozen/locked/snapped bodies require zero initial velocity. Constraint-incompatible initial velocity is invalid.

| Shape | Authoring |
| --- | --- |
| Box | Positive Width/Height, each at least one puzzle unit |
| Circle | Positive Radius, at least 0.5 puzzle units |
| Polygon | One simple path, 3–16 finite distinct vertices, nonzero area; no self-intersections or collinear edges |

Each collider has stable local ID, offset, trigger flag, enabled state, layer index 0–31, collision mask, and optional friction/restitution overrides. Box/circle dimensions and polygon points are local puzzle-space geometry, rotated by the entity's committed rotation. Polygon shapes use Unity PolygonCollider2D; concave decomposition is Unity's responsibility. Holes/multiple polygon paths and arbitrary huge geometry are not supported. Select a physical EntityView in Play Mode's Scene view to see green solid/yellow trigger/gray disabled gizmos.

Collision masks must agree symmetrically for authored collider pairs. Fixtures use only layer 0; no new project layers are created. Native per-collider include/exclude masks and adapter query filtering implement the authored policy. Mask zero intentionally makes a collider non-colliding. Material overrides do not alter collision filtering.

## Physical material assets

Create a Physical Material Preset through Assets → Create → Naghsh, add it to the level's Physical Materials list, and reference its stable ID from a body. Runtime creates a local PhysicsMaterial2D per preset/override and destroys it on unload. These are gameplay presets, not scientifically accurate material simulations.

| ID | Friction | Restitution | Optional default mass |
| --- | --- | --- | --- |
| wood | 0.5 | 0.05 | 1 |
| stone | 0.6 | 0.1 | 3 |
| iron | 0.4 | 0.05 | 5 |
| glass | 0.2 | 0.15 | 1 |
| rubber | 0.8 | 0.8 | 0.5 |
| ice | 0.02 | 0.02 | 1 |

Default mass is used only when UseMaterialMass is enabled. Friction/restitution are in [0,1]. Mass is supported in [0.0001,10000]. Material IDs and initial configurations remain immutable; no temperature, density/buoyancy, flammability, conductivity, or magnetism is modeled.

## Transform ownership

| State | Pose owner and behavior |
| --- | --- |
| Non-physical entity | Existing domain interaction commands own EntityState; view reads it |
| Free dynamic body | Unity Rigidbody2D owns simulation; adapter commits results to EntityState/PhysicsBodyState |
| Free kinematic body | Native velocity and explicit collision-swept pose commands; solver does not apply gravity |
| Static body | Authored pose; movement commands are unsupported |
| Held physical body | Temporary kinematic mode; collision-swept pointer commands own pose, angular/linear velocity are zero |
| Frozen, locked, or snapped | Effective static mode with zero velocity; original authored mode is retained for restoration |
| Paused/completed | Local simulation is suspended with no catch-up backlog; last committed state remains readable |

PhysicsBodyState.Mode reports the **effective** mode. PhysicsBodyDefinition.Mode remains the nominal authored mode. Held/Frozen and the entity's lock/snap membership determine the effective owner. Body mode transitions publish changed-only typed events. Unfreezing or releasing starts from rest; it does not resurrect velocity from before the hold/freeze. Reset restores authored initial velocities instead.

Rule-driven MoveEntity/RotateEntity/SnapEntity use the same PhysicsSystem/IPhysicsDriver port as pointer commands. Pose commands commit the accepted native result into state. Native step commits never call the pose port, preventing a feedback loop. EntityView does not contain a Rigidbody2D and never teleports a dynamic body from rendering. Legacy public X/Y setters remain for non-physical compatibility; do not write them directly for physical entities.

Interpolation is optional presentation smoothing between two committed poses; conditions and native queries always use the current committed pose. Picking up an interpolated object switches to its committed pose (up to one fixed tick of visual convergence). Fixtures default interpolation off for precise technical interaction. Native root scale is independent of UI scale.

## Dragging, rotation, snapping, and cancellation

Pointer capture/offset and gesture classification remain in InteractionSystem. Picking up a draggable body immediately takes kinematic ownership, even while the gesture is Pending, so gravity cannot pull it away under the pointer. Translation uses Rigidbody2D.Cast with solid filtering and a 0.2-puzzle-unit skin. The nearest blocking hit clamps movement. The body cannot be dragged through a solid wall, and casts do not push other bodies or provide a joint-based grab/throw simulation. Triggers are ignored by the solid sweep.

Supported physical dragging requires one enabled solid collider and a non-static, non-initially-frozen body. Composite-collider dragging is rejected. A frozen X body requires Vertical drag; a frozen Y body requires Horizontal drag; freezing both axes is incompatible with dragging. Runtime disabling that collider or freezing the body cancels capture; a body without an enabled solid collider cannot be picked up. Release clears velocity and restores the appropriate native mode. There is **no automatic throwing**; use an authored impulse action to launch a body.

Manual/tap/continuous rotation is restricted to centered-circle or trigger-only geometry with unfrozen rotation. Solid box/polygon angular motion belongs to the native solver/torque commands; manual collision-aware angular sweeps are deferred and their configurations are rejected. A non-circular Snappable body must freeze rotation and cannot snap to an incompatible target angle. Physical snap placement requires the entire swept move to succeed; blocked snaps fail without teleporting through a wall.

Cancellation and invalid-drop return attempt a collision-checked move to the gesture origin. If another object blocks that return, the body remains at its last safe pose rather than teleporting through it. Original unlocked snap membership is restored only if pose restoration succeeds and occupancy is available. Reset/unload reconstruct/dispose the world and therefore restore the authored state without retaining old blockers. Pause cancels capture before suspending the driver, allowing safe rollback.

## Fixed-step and event order

Default timestep is **1/60 s**, authorable within [1/120,1/30]. Advance accepts at most 0.1 s of a frame and performs at most four substeps by default (configurable 1–8). Excess accumulated whole steps are discarded and counted by DroppedSeconds, not replayed as an uncontrolled backlog. Pause/focus changes clear the accumulator; the first resumed frame delta is skipped. Completion stops stepping.

For physical levels:

1. Input commands run outside simulation, update ownership, and perform collision-swept pose changes through the port.
2. At LateUpdate, queued rules can apply validated commands. Timers use the shared gameplay clock, advanced only by committed fixed steps on physical levels.
3. Before each step, synchronize changed ownership/constraints and apply level gravity as native AddForce(mass × configured acceleration). Rigidbody gravityScale is zero, avoiding any change to global gravity. Sleeping bodies are not woken merely by reapplying gravity.
4. Run the local Unity 2D scene for one authored fixed timestep.
5. Read native contact manifolds and localized trigger overlaps into reusable buffers. No rule actions execute in Unity collision callbacks; no callbacks are needed by this adapter.
6. Commit all body poses/velocities. Atomically install the complete contact set. Publish changed poses and sorted logical contact transitions.
7. Advance gameplay clock by the fixed step, reevaluate the unchanged Phase 2 AABB system, and pump the guarded FIFO rules. Secondary events/actions retain Phase 3 ordering/failure limits.
8. Render EntityViews from state or optional interpolation. Unchanged native transforms are not written from views.

Native force/torque requests affect the next simulation step. Impulse/velocity requests update velocity immediately and are reflected in runtime state. Pose commands take effect immediately through the driver. Rule conditions querying physical geometry see the current native pose, including a preceding command in the same action boundary; event contact history is committed only at fixed steps.

## Queries and events

PhysicsSystem.Touching uses pair-local native shape distance within the native contact offset (at least 0.5 puzzle units). InsideTrigger means shape overlap with a collider marked Trigger on the referenced entity; it does **not** require full containment. These read-only queries only inspect colliders on the two known entities, respect masks/enabled flags, and avoid stale manifold data after an explicit pose command. Without a native driver, pure tests can inject committed contact state through PhysicsContacts.

PhysicsContacts tracks step snapshots separately. Repeated manifold points, reporting from both bodies, and multiple collider pairs are deduplicated into one logical entity relationship. Losing one collider pair does not emit End while another remains. CollisionStarted/Ended use native solver contacts; TriggerEntered/Exited use Unity's exact localized collider-overlap query at committed steps. Trigger overlap can include static entities; static-static bodies do not create native solver collision events. Fast motion entirely across a thin trigger between steps can be missed; continuous solid collision detection is not continuous trigger sweeping.

Events use ordinal canonical EntityId/OtherEntityId order. Payloads contain trigger-role flags, contact point in puzzle units, Unity normal with sign adjusted for canonical ordering, and relative velocity in puzzle units/s. Trigger normal is zero and point is a native closest-point sample. End events carry the last observed contact sample. Transitions publish in sorted entity-pair order. Do not assume cross-platform deterministic rigid-body results.

PhysicsBodyModeChanged includes previous/current effective mode. PhysicsDiagnostic is observational and cannot trigger rules. Each adapter/PhysicsSystem is generation-bound. Dispose disables native bodies, destroys owned materials/objects, unloads the local scene, clears contact state, and rejects old commits/publications. There are no global physics subscriptions or delayed collision callbacks crossing sessions.

## Rule library additions

Conditions: PhysicsTouching, PhysicsInsideTrigger, PhysicsMode, PhysicsMass, PhysicsSpeed, PhysicsMaterial. Contact conditions use EntityId/OtherEntityId and Boolean; mode uses BodyMode; mass/speed use Number/Comparison/Tolerance; material uses ReferenceId. Speed is puzzle units/s; mass is configured kg.

Actions: ApplyForce/ApplyImpulse (Position X/Y = Newtons/Newton-seconds), ApplyTorque (PhysicsValue), SetLinearVelocity (Position X/Y in puzzle units/s), SetAngularVelocity (PhysicsValue degrees/s), EnableGravity/DisableGravity, SetGravityScale (PhysicsValue), FreezeBody/UnfreezeBody, WakeBody/SleepBody, and EnableCollider/DisableCollider (ReferenceId = local collider ID).

Forces/impulses/torque, gravity, wake/sleep require nominal Dynamic mode. Kinematic bodies allow velocity commands. Static bodies reject forces/velocity/freezing. Held/frozen/locked/snapped bodies reject motion commands until released/unlocked/unfrozen; gravity settings may be prepared while frozen. Frozen position axes and rotation constraints reject incompatible commands. Float parameters are finite/bounded. Invalid references/types reject the full level before adapter creation. Runtime failures stop remaining rule actions and retain earlier effects, as in Phase 3.

Physics event triggers support canonical entity/other-entity filters, relative-speed numeric filters on contact events, and BodyMode filters on mode-change events. Existing event queue limits, priority/tie ordering, counters, cooldowns, and diagnostics are unchanged. Physics collision/trigger queries do not change Phase 2 rotated AABB overlap semantics.

## Fixtures, limits, and verification

The original eight-entry Development Levels list is preserved. Physics Levels is a separate appended three-entry list; TotalDevelopmentLevelCount is eleven and Next DEV Level cycles both. Existing indices 0–7 retain their contract.

- Index 8, Gravity and Collision: stone ball, static floor/platform/slope, goal trigger, and an authored reveal rule. Move around platforms rather than through them.
- Index 9, Pressure Plate: light 0.5 kg / heavy 3 kg bodies, a plate trigger, and an authored >=2 kg plus occupancy condition. This is a simplified mass-plus-overlap check, including held objects, not a load-cell simulation.
- Index 10, Domino Chain: tap the first dynamic box to apply impulse/torque; native contacts propagate the chain, and the final body's trigger entry reveals F.

Practical limits: 128 bodies, 256 colliders, 8 colliders/body, 16 polygon vertices, bounded native query buffers and active contact pairs. Query/pair overflow or nonfinite native state stops physical stepping with a diagnostic until Reset. All snapshots are checked before batch commitment; faulted queries retain the last committed contact state and new commits/commands are rejected. Per-body/collider metadata and buffers are created at load, not every frame. Common casts/queries reuse arrays; step sets/dictionaries/lists retain capacity. Typed events allocate when changes occur. Native physics is not a deterministic offline replay solver.

See VERIFICATION.md for 10/25/50-body Editor CPU workloads, test counts, Android build/device evidence, and remaining checks. No sustained 60 FPS device result is implied. Phase 4B adds force fields and magnetism. Optics, liquids, thermal/fire and buoyancy remain deferred.

## Phase 4B extension

ForceFieldSystem uses the existing native scene/command port immediately before simulation. Environmental vectors accumulate and clamp once per eligible dynamic body; hidden/held/static/kinematic/frozen/locked/snapped recipients are excluded. Authoritative snapshots commit before membership transitions publish; rules process after the existing fixed-step boundary. Existing force commands and gravity remain independent of the environmental cap. See FORCE_FIELDS.md for complete force, magnetism, event, query and lifecycle contracts. The original TotalDevelopmentLevelCount=11 API remains for compatibility; AllDevelopmentLevelCount=15 covers Environmental Levels as well.

## Phase 4D liquid forces

Liquid flow snapshots/commits immediately before the existing native fixed step. Optional body/material liquid responses compute submerged proxy fractions and capped buoyancy/resistance, applying through PhysicsSystem alongside existing gravity and force fields. Held/static/kinematic/frozen/locked/snapped/hidden recipients receive no liquid force. Gravity-disabled/zero-gravity bodies have no buoyancy; resistance can still oppose existing motion. No water particle solver, body mass rewrite or liquid displacement feedback is added. Original material assets/default behaviour are preserved. See LIQUID_SYSTEM.md for VU/density/force units, ownership, conservation, lifecycle and ordering.
