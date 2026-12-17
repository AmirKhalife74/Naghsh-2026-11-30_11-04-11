# The Cloth Remembers

A printer left nine blocks face up beside a clean strip of cloth. The only trace of a hand is a polished turquoise burnisher.

## Play

Open MainMenu in portrait and press Play, or choose Levels → 1. Tap a block to turn it clockwise. Follow the peacock across the seams. When the register appears, drag the brass tool onto it. Read the impression from left to right, tap the corresponding bank symbols and press Submit. Tap a filled slot to remove a mark. Clear preserves the puzzle. Reset restores the original arrangement and clears the hints and answer.

![Starting position](01-initial.png)

## Design

I considered a lamp casting a bird silhouette and a tiled watercourse. Both would revisit existing simulation fixtures. Here the player restores a picture and then uses it as a tool. The turquoise neck establishes orientation, the broken contour of the wing anchors the middle and the finer vines and pomegranates resolve the corners. The register repeats the shape of the burnisher. The cloth is deliberately blank until pressure reveals the maker’s small story of night, rain and daylight.

The design draws on Persian qalamkar textile printing. The nine-part plate and its seal are fictional. The time target is 30–120 seconds. No timed player study has been run.

## Solution and live captures

From Reset, tap each block the following number of times.

| Row | Left | Centre | Right |
| --- | ---: | ---: | ---: |
| Top | 1 | 3 | 2 |
| Middle | 2 | 1 | 3 |
| Bottom | 3 | 2 | 1 |

![Plate aligned](02-aligned.png)
![Dragging the burnisher](03-drag.png)

A missed drop returns the tool to the bench. A successful press prints **crescent, drop, sun**. Select bank positions **5, 3, 1** and submit. Even a correct guess before the impression cannot finish this level.

![Printed cloth](04-impression.png)
![Manual submission accepted](05-complete.png)

## Authoring and inventory

- The shared catalog and symbol library live under `Assets/Naghsh/Content`. The two rules, three hints, ordered answer, nine initial angles and centre snap target live in [press-cloth.asset](../../Assets/Naghsh/Content/Levels/press-cloth.asset).
- The first rule checks all nine rotations after a turn, disables the blocks, reveals the register and enables the tool. The second responds to a snap and reveals three print layers and their matching bank symbols. A 74-unit drop tolerance surrounds the visible centre. There is no level-specific runtime behaviour.
- The production HUD accepts an optional reveal prerequisite from the level asset. It defaults off. The menu and gameplay scenes share the same catalog. The menu is first in build order. The editor can also preview Gameplay directly. The five archived levels remain in Backups.
- [Art folder](../../Assets/Naghsh/Art/Press) contains three original generated images. Walnut is the environment, Peacock is the uncut relief source and Burnisher is the transparent movable tool. The editor bake produces nine bevelled block sprites, a separate mount, a glowing register, woven linen and six marks. Moon, rain and sun share their silhouettes with the bank. Eye, flower and seed are distractors. Seventeen [UI prefabs](../../Assets/Naghsh/Content/Prefabs/Press) render the level.
- [PressArt](../../Assets/Naghsh/Editor/PressArt.cs) and [PressLevel](../../Assets/Naghsh/Editor/PressLevel.cs) are editor-only bake sources. The serialized content is ready to use. Rebaking replaces this level’s generated assets and scene bindings.
- Turn and Imprint are original synthesized mono WAV effects for production rotation and snapping. They respect the Sound preference. There is no music track. The lighting is painted into the relief and rotates with the tiles. The register is a static glow. Printing is an instantaneous reveal with no simulated fabric or fluid.
- The production menu and shared answer controls retain their existing visual language. The engine’s physical bodies, fields, optical solver and liquid simulation are available to the 25 development fixtures but unnecessary here.

## Verification

[Edit Mode](EditMode.xml) passed 254/254. [Play Mode](PlayMode.xml) passed 80/80, including three [new tests](../../Assets/Naghsh/Tests/PlayMode/PressPlayTests.cs). They exercise menu launch, a UI raycast and pointer tap, the 18-tap sequence, invalid and valid drops, hiding and restoring the impression, early and incorrect submissions, manual completion, progression and return to menu.

The five images come from the live Unity Play Mode Canvas rendered through a temporary camera at 720 × 1280. Set NAGHSH_CAPTURE=1 for the graphics-enabled RestorePrintRetryAndSubmit test to regenerate them. The solution uses domain pointer samples and UI button callbacks. The [capture run](PlayMode-capture.xml) passed all three new tests but recorded one existing physics pointer test at −249.897308 against −250 ± 0.1. The full headless rerun passed unchanged. The cause of the small discrepancy is unconfirmed.

These captures do not verify physical Android touch, speaker output, cutouts, other aspect ratios or sustained performance.

The active run contains all 247 Edit Mode and 77 Play Mode test names in the Phase 4D reports, seven more Edit Mode cases and the three new press tests. Ten tests specific to the earlier five-level catalog were already archived in Backups before this work. They remain outside the active test suite.

## Android development build

[Development APK](../../Builds/Android/Naghsh-press-development.apk) built with zero errors. Unity included MainMenu, Gameplay, press-cloth, its art, glyph library and both sound effects. ZIP integrity passed. Android package inspection confirmed nl.maratus.naghsh 0.1.0 (1), portrait, debuggable, ARM64, minimum API 26 and target 36. The APK uses the same package identity as earlier development builds. A prior installation can retain the index-based completion marker.

SHA-256 `5f884a6f7e60f0bfdd1bc9648afbed4b39845de0eb9dce3c1b79806f6a722ea8`.

Two more graphics-enabled runs, [without capture](PlayMode-graphics.xml) and [with portrait command-line flags](PlayMode-portrait.xml), each passed 79/80. Both reproduced the same −249.897308 result at PhysicsFixtureTests.cs line 74. That test drives a simulated mouse on the gravity fixture. The three press tests passed in all runs. The editor’s actual window dimensions were not independently confirmed. Neither the physics code nor the existing test tolerance was changed.
