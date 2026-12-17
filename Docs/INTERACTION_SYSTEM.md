# Reusable interaction system — Phase 2

## Ownership and input flow

`InputSystemUIInputModule → GraphicRaycaster/EventSystem → PuzzlePointerInput → GameSession.Interactions → LevelState → EntityView`.

The existing Input System supplies mouse, pen, and touch pointer events; there is no legacy input polling or second device-action map. A viewport component implements down/move/up, potential-drag/begin/drag/end, and cancellation handlers. EventSystem captures the viewport as the press/drag handler. Capture remains valid outside the pressed entity and viewport, until release or cancellation. Only the captured gameplay pointer ID is accepted; another pointer cannot replace or release it. HUD controls continue to receive their own pointer events.

The first GraphicRaycaster result must be an eligible EntityView under this viewport. Eligible entities have raycastable root Graphics; decorative children, target markers, invisible entities, and locked/noninteractive entities do not intercept gameplay hits. A foreground HUD Graphic blocks acquisition even if it overlaps an entity. Starting on HUD never starts gameplay. An already captured drag continues when it crosses HUD, as required by capture semantics.

ScreenPointToLocalPointInRectangle converts pointer positions into the center-relative coordinates of Entity Container. All distances, bounds, sizes, and tap/gesture thresholds use these canvas reference units, not hardcoded screen pixels. Rotation uses that same coordinate system. Duration uses unscaled monotonic Unity time; domain callers supply it through PointerSample. Resizing and safe-area layout use the existing canvas transform. Physical-device layouts remain a separate verification task.

Input cancellation handles EventSystem cancel, cancelled touches, disabled/removed/disconnected devices, component disable, pause, and focus loss. Reset, unload, and completion cancel at the domain boundary. Cancellation clears capture before emitting notifications and restores the gesture's starting position, rotation, and unlocked snap membership. Touch cancellation is checked before treating PointerUp as a successful release.

## Configuration and capabilities

Create a LevelAsset through the existing Create menu. Each AuthoredEntity now also contains rotation, size, category, initial logical state, initial lock state, optional initial snap target, and an AuthoredInteractions block. The adapter copies these into immutable domain definitions. All runtime transformations and logical changes belong to EntityState; EntityView only reads and renders them.

| Capability | Authoring fields and behavior |
| --- | --- |
| Tappable | Enabled flag, maximum movement, maximum duration. Equality at either threshold is a valid tap. Moving away and back still uses maximum displacement. Emits EntityTappedEvent. |
| Draggable | Free/Horizontal/Vertical; optional inclusive bounds for the entity center; gesture-start threshold; return on invalid drop; optional dragging feedback. Keeps the original pointer-to-entity offset. |
| Rotatable | Tap increment, continuous pointer-angle movement, start threshold, optional non-wrapping angle arc, optional angular grid. Increment may be negative. |
| Snappable | Ordered list of stable target IDs. Nearest eligible target wins, with level target order breaking equal-distance ties. |
| Toggleable | At least two distinct named states; optional tap cycling. Initial logical state must be a member. Commands may cycle or choose a named state explicitly. |
| Overlap | Enabled flag and threshold in [0,1]. Any pair with at least one enabled observer is evaluated. |

Tap-triggered rotation/toggling requires Tappable. A single valid tap emits EntityTapped, then applies tap rotation, then toggle cycling. These are reusable capability effects, not puzzle outcomes.

### Gesture conflicts

PointerDown begins Pending. Moving **strictly beyond** the chosen gesture threshold begins Dragging or Rotating and permanently suppresses tap for that gesture. PointerUp also processes its final movement, so a coalesced move/release cannot accidentally count as a tap. A long stationary hold that exceeds the tap duration produces no tap.

Drag + tap rotation is compatible: moving drags, tapping turns. Drag + continuous rotation requires an explicit `gesturePreference` of Drag or Rotate. Only the chosen continuous gesture handles movement; commands can still use the other capability. Automatic preference for this combination is a validation error. There are no two-finger or modifier-key gestures in Phase 2.

### Rotation semantics

Stored angles are normalized to [0,360). Continuous rotation accumulates shortest signed angular deltas between samples, crossing 0/360 without a jump. Exactly 180 degrees resolves positively. A sample at the pivot has no angle; a pointer starting at the pivot establishes its direction on the first usable sample. Angular movement greater than 180 degrees between samples is inherently ambiguous.

For constrained rotation, author `0 <= minimum <= maximum < 360`; wrapping arcs (for example 300→60) are explicitly unsupported. Continuous gestures clamp at arc endpoints. Explicit absolute-angle commands normalize and project outside angles to the nearest arc endpoint. Release snapping is rounded to the nearest increment (ties upward); unconstrained grids start at zero, constrained grids at minimum. Constraints are applied after rounding. Tap increments also apply the configured grid. Increment zero disables snapping, not continuous rotation.

### Snap targets

LevelAsset.snapTargets contains ID, position, optional required rotation, position and angular tolerances, compatible entity IDs and/or categories, exclusivity, and lock-on-snap. Empty compatibility lists allow any referring entity; populated lists use OR semantics. Entity references must exist, categories must be authored by at least one entity, and incompatible references fail validation.

Position tolerance is Euclidean center distance; angle tolerance is shortest circular distance in degrees. Boundaries are inclusive. Optional target rotation is both a drop requirement and the final exact orientation. Successful snapping updates position, rotation, membership, and lock state before EntitySnappedEvent. Nonexclusive targets allow multiple members. Occupancy is derived from EntityState.SnapTargetId, never maintained in a parallel occupancy map.

Moving or rotating an unlocked snapped entity first unsnaps it. Locked entities reject pointer acquisition and interaction commands until reset restores their authored state (or a Phase 3 UnlockEntity action explicitly unlocks them). Initial snap membership is resolved to target pose when LevelState is constructed; lock-on-snap applies to initial membership too. Reset reconstructs original membership/occupancy, rather than retaining previous drop results.

An invalid drop means a Snappable entity has no eligible target on release. With returnOnInvalidDrop enabled it returns to the gesture origin; otherwise it stays where dropped. Free dragging without Snappable has no invalid drop and cannot configure returnOnInvalidDrop. Cancellation always restores the starting pose, independently of drop policy.

### Overlap semantics

Queries use axis-aligned bounding boxes enclosing each rotated authored width/height rectangle. They are **not pixel-perfect or polygon intersection**. Ratio = intersection area divided by the smaller AABB area. Positive area is required even at threshold zero; edge contact is not overlap. For two configured observers the larger threshold wins. Visibility excludes an entity from queries.

Transform commands reevaluate pairs after movement, rotation, snapping, or rollback. Start/reset evaluate initial pairs. Each pair emits one transition event, in authored entity order, rather than duplicate notifications per observer. No event is emitted while a pair remains in the same relationship. Phase 1's public X/Y/Visible setters remain for compatibility; legacy direct changes must call RefreshEntities/EvaluateOverlaps. New code should use commands. This is an O(n²) fixture-scale implementation, with a clear future shape-query/spatial-index replacement point.

## Commands and events

Use the current `session.Interactions` instance:

```csharp
session.Interactions.MoveEntity("piece-0", 40, 70);
session.Interactions.RotateEntity("piece-0", 90, snap: true);
session.Interactions.ChangeEntityState("toggle", "on");
session.Interactions.ToggleEntity("toggle");
session.Interactions.SnapEntity("piece-0", "socket-0");
session.Interactions.UnsnapEntity("piece-0");
```

Commands return false for missing/unsupported/locked entities or invalid numeric input. Snap additionally validates compatibility, occupancy, and tolerances. Move/Rotate require their respective capabilities. Commands affect the same state that gestures and views use. Retained services from a previous reset/load reject mutations after disposal.

All interaction notifications derive from PuzzleEvent and flow through GameSession.EventRaised:

| Concrete payload | Contract |
| --- | --- |
| EntityTappedEvent / DragStartedEvent | Stable LevelId and EntityId |
| EntityMovedEvent | EntityId, final X/Y |
| DragEndedEvent | EntityId, DropAccepted; emitted once on a normal drag release |
| EntityRotatedEvent | EntityId, PreviousAngle, normalized Angle |
| EntitySnappedEvent / EntityUnsnappedEvent | EntityId, TargetId; snapped also reports Locked |
| EntityStateChangedEvent | EntityId, PreviousState, State |
| OverlapChangedEvent | OverlapStarted/OverlapEnded kind, EntityId, OtherEntityId, current Ratio |
| InteractionCancelledEvent | EntityId and explicit Reason; emitted once for an active cancellation |

Notifications are synchronous, ordered after the associated state mutation. A snap may first emit Unsnap/Move/Rotate and then Snapped. Consumers must treat Reset/Unload as world boundaries; disposal does not synthesize OverlapEnded for every old pair. Session subscriptions survive reset by design; scene destruction removes them. Input-device subscriptions are removed on component disable. There is no global event singleton.

Listeners must not throw or initiate nested lifecycle/interaction mutations during notification. Phase 3 now collects these typed events in a FIFO rule queue and executes actions at an explicit processing boundary; see RULE_ENGINE.md.

## Fixtures and authoring example

The original two fixtures remain indices 0/1 so the unchanged Phase 1 integration test keeps its contract. Next DEV Level reaches:

- **Index 2, Assembly:** three draggable pieces with individual sockets, required orientations 0/90/45, 45-degree tap rotation, return on invalid drop, and optional locking. The middle socket remains unlocked.
- **Index 3, Rotation:** tap-45, continuous spin with a 30-degree grid, and a 0–180 arc with a 15-degree grid.
- **Index 4, Playground:** three-state toggle, overlapping movers, horizontal/vertical bounds, and drag plus tap rotation.

Example using Inspector: enable Tappable and Draggable on a piece, set Drag bounds, enable Rotation with On Tap=true/Continuous=false/Increment=45, enable Snappable, and add `socket-0` to its target IDs. Add a target with that ID at (−210,120), require rotation 90 with tolerance 12, position tolerance 35, and the piece's ID in compatible entity IDs. No fixture-specific runtime script is needed.

Naghsh → Create Missing Interaction Fixtures creates only missing assets and appends their references to the existing shared scene, preserving existing fixture assets and scene objects. EntityView uses outlines/tints for selection, dragging, successful snaps, locks, and toggle states. Targets tint yellow when eligible and green when occupied. These are placeholders, not production artwork or puzzle success logic.

## Limits and Phase 3 integration

Single gameplay pointer; UI Graphic entities with centered rectangular size; center bounds; non-wrapping constrained arcs; AABB overlap; synchronous trusted subscribers; no persistence or multi-scene routing. Prefab root orientation/size are controlled by runtime state; binding normalizes root anchors/pivot to center and scale to one. Transformed nested graphic content is outside the authored rectangular overlap model.

Phase 3 adds the declarative ECA layer described in RULE_ENGINE.md. It reuses these commands and adds explicit visibility/lock/input-enabled controls, keeping Unity views independent of puzzle logic. Answer-entry UI, hint economy, backend, remote content, billing, ads, analytics, platformer behavior, and precise overlap shapes remain deferred.

## Phase 4A physical entities

Opt-in physical entities route the same gesture/pose commands through PhysicsSystem and a Unity driver. Non-physical behavior is unchanged. Held bodies use temporary kinematic ownership and collision sweeps, release from rest, and restore the appropriate nominal/frozen/snapped/locked mode. Unsupported collider/rotation combinations are validated. See PHYSICS_SYSTEM.md for exact units, ownership, queries, simulation/event order, cancellation limitations, and lifecycle.

## Phase 4B environmental ownership

Held, locked, snapped, static, kinematic and frozen recipients receive no environmental forces. Held/kinematic magnets can remain sources for other eligible bodies. Release restores the normal force response at the next native step; reset replaces fields, poles, gust phase and membership along with body/rule state. Environmental views are noninteractive. See FORCE_FIELDS.md.
