# Production Chapter 01 — Echoes of Persia

The first authored, playable chapter: five handcrafted puzzles on the shared gameplay scene, all driven by the existing declarative engine. No level-specific gameplay script exists; every signal, condition and reveal is authored data.

## What the chapter is

- Portrait orientation, 720 × 1280 reference resolution, safe-area aware.
- One shared gameplay scene (`Assets/Naghsh/Scenes/Gameplay.unity`) and one shared interface (`ProductionHud`).
- Five production levels plus the preserved development fixtures on a separate entry point.
- The player observes, manipulates, reads the discovered clue, enters it in the answer row and submits.

## Chapter interface

Built once, in code, by `ProductionTheme` and `ProductionHud`; it never appears in the scene file, so it cannot drift between levels.

| Element | Behaviour |
| --- | --- |
| Back arrow (top left) | Opens the chapter panel: every level with its completion mark, and pauses simulation behind it. |
| Level number | Roman numeral of the current production level. |
| Chapter marker | "ECHOES OF PERSIA" in gold above the puzzle. |
| Puzzle viewport | The primary visual focus; the level's authored entities only. |
| Answer row | One slot per authored answer symbol. Tap a filled slot to remove that symbol. |
| Symbol bank | The level's authored symbol set with the chapter glyph artwork; revealed symbols are highlighted. |
| Clear | Empties the answer row. |
| Reset | Engine reset: restores entity state, symbols, variables, timers, answer row and revealed hints. |
| Hint | Reveals the next authored hint in the hint strip. Three per level. |
| Submit | Validates the entered answer. Wrong answers keep every discovered clue. |

## Shared answer system

`Assets/Naghsh/Engine/Answers/AnswerSession.cs`

- Slot count comes from the authored `AnswerDefinition`, never from a hard-coded alphabet.
- `Place` / `RemoveAt` / `RemoveLast` / `Clear` operate on the current selection only.
- `Evaluate` compares slot by slot when `AnswerDefinition.Ordered` is true, and as a multiset when false. Both forms are supported by the data model; this chapter uses ordered answers.
- `Submit` returns `Incomplete`, `Incorrect` or `Correct`. It is idempotent once solved, so completion can never fire twice.
- `Reset` restores the authored answer state.

## Shared hint system

`Assets/Naghsh/Engine/Answers/HintSequence.cs` with `HintDefinition` in the level definition (max eight per level, authored, localization-ready text).

## Progression

`Assets/Naghsh/Infrastructure/Persistence/ProductionProgress.cs`

- One 31-bit mask in PlayerPrefs under `naghsh.chapter01.progress`, behind the `IProgressStore` port.
- `FirstUnfinished(count)` continues from the first unfinished level; a finished chapter returns the last level for replay.
- No accounts, no cloud, no currency, no advertising.

## The five levels

### 01 — The Fish and Its Shadow (tutorial)

Persian room: ivory plaster wall, decorative niche, small oil lamp, brass fish ornament.
Drag the lamp along the wall; the fish's shadow must fall inside the engraved medallion. The reveal is decided by the optical solver's shadow samples, not by a hidden position trigger.

- Capabilities: drag (bounded), snap target (engraved mark), optical source owned by the lamp, three authored opaque polygon surfaces, shadow receiver with ten samples (eight must be shadowed, two must stay lit), `ShadowPatternMatches` condition, reveal actions.
- Solution: the lamp at (-260, 60), the medallion band 26..131 in world y.
- Wrong configurations never reveal: an arbitrary lamp height darkens the upper "must be lit" samples.

### 02 — The Broken Tile (easy)

Antique turquoise tile broken into four shards on a warm ivory workbench.
Tap a shard to turn it a quarter turn, drag it onto its faint outline; every shard locks on snap.

- Capabilities: tap rotation (90°, non-continuous), bounded drag, per-shard snap target with position and rotation tolerance, `LockOnSnap`, `SnappedTo` conditions, reveal actions.
- Solution: every shard turned to 0° and dropped on its socket; the medallion's integrated star becomes the clue.

### 03 — Whispers of the Wind (easy/medium)

Stone inscription in an autumn courtyard, covered by leaves; a hand fan provides the wind.
Tap the fan to raise a wind field; the leaves are dynamic bodies with authored mass and wind response and are actually blown off the inscription.

- Capabilities: tap toggle, wind force field (rectangle region, authored direction and strength), dynamic bodies with per-material response, static floor and trigger zone, `PhysicsInsideTrigger` and `Visible` conditions, `EntityExitedForceField` and `EntityMoved` triggers.
- Solution: the fan must stay in its "moving" state until every leaf has left the stone.

### 04 — The Orosi Window (medium)

Stained-glass Orosi window, carved wooden geometry, softly lit room, patterned wall.
Two carved frames in the window accept glass panes; the panes must be seated in the correct order along the light path so the rosette receives the required colour.

- Capabilities: bounded drag, two exclusive snap targets with rotation locking, transmissive optical surfaces with authored transmission, point light source, coloured light receiver with `ExpectedColor`, `ReceiverColorMatches` condition, reveal actions.
- Solution: amber pane at (-100, 120) and leaf pane at (60, 120). The solver computes (0.2, 1, 0.09) from the stacked transmission and the receiver matches it. Two decorative panes are decoys.
- Stacked transmission filters are used deliberately; additive mixing of separate sources is a different mechanism and is not used here.

### 05 — The Forgotten Cistern (medium/hard)

Old Persian cistern: ceramic reservoirs, brass valves, stone channels, a floating wooden boat.
Open the brass valve and the spring above the basin; water transfers through the connection into the tank, the level rises and the buoyant boat lifts until the hidden clue is exposed.

- Capabilities: toggle states, liquid source, connection with valve, `OpenLiquidValve`/`CloseLiquidValve`, `EnableLiquidSource`/`DisableLiquidSource`, `LiquidThresholdEntered` on a submerged receiver, native buoyancy through the existing Unity 2D adapter, `LiquidSubmerged` condition, reveal actions.
- Solution: both the valve and the spring open. The basin alone (4 units) cannot raise the level above the shelf; with the spring's six units the tank reaches the threshold and the boat lifts.
- Conservation is checked by the engine (`ConservationError`), and the level is recoverable with Reset at any time.

## Level documentation

| Level | Interactions | Clue | Answer | Bank | Hints | Engine capabilities |
| --- | --- | --- | --- | --- | --- | --- |
| 01 | Drag the lamp | Fish shadow inside the medallion | `glyph-wave` | 6 glyphs | 3 | Drag, snap target, optics source, opaque polygons, shadow samples, rule |
| 02 | Tap to rotate, drag to snap | Star inside the reassembled medallion | `glyph-star` | 6 glyphs | 3 | Tap rotation, drag, snap, lock, conditions, reveal |
| 03 | Tap the fan | Carving under the leaves | `glyph-seed` + `glyph-gate` (2 slots) | 6 glyphs | 3 | Toggle, wind field, dynamic bodies, trigger zone |
| 04 | Drag two panes into frames | Rosette lit in leaf-green | `glyph-eye` | 6 glyphs | 3 | Drag, snap, transmissive surfaces, receiver colour |
| 05 | Open valve, open spring | Clue above the water line | `glyph-star` + `glyph-wave` (2 slots) | 6 glyphs | 3 | Toggle, liquid source, connection, valve, buoyancy |

## How the chapter starts

- Opening the project and pressing Play starts the first unfinished production level.
- The chapter panel (`Back`) lists all five levels with completion marks.
- The original technical fixtures remain reachable: `GameplayController.LoadLevel(index)` loads the twenty-five development fixtures without ever touching production progress; the production interface hides itself for them.

## Playtest notes and completion targets

Targets are design estimates until measured on device: level 1 about 20–45 s, level 2 about 30–75 s, level 3 about 45–90 s, level 4 about 60–120 s, level 5 about 90–180 s.

## Known limitations

- No audio assets are included. Every level already emits `RequestSound` presentation keys (`shadow-aligned`, `tile-complete`, `wind`, `inscription`, `orosi-lit`, `valve-open`, `spring`, `cistern-solved`), so sound can be attached without touching level data.
- Artwork is original but concept-quality (procedural raster illustration), not final production art.
- Puzzle completion times have not been measured on a physical device.
