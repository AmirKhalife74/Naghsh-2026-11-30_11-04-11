# The Garden After Dusk

**Level 02** takes place in a courtyard after the last visitors have gone. The ornament on the wall and the reflections below belong to the same instrument. The visual language shifts from the warmth of the printer’s bench to deep glazed blues and isolated pools of light. No instructions interrupt the scene.

[Opening view](01-arrival.png) · [Tall portrait view](01-tall.png) · [Spoilers — full walkthrough and later captures](Walkthrough.md)

## Play and progress

Finish the printer’s puzzle to unlock the garden. Play resumes the first unfinished entry. Both selectors preserve replay access. Submitting the last correct answer returns to the main menu. Hint, Reset, Clear and the manual answer bank use the existing shared HUD. The 60–120 second first-time duration is a design target pending player observation.

The Mi Note 10 had a legacy completion mask of 31 from an earlier five-slot catalog. Reading slot two unconditionally would mark new content complete. The current catalog uses `naghsh.press.progress`. If absent, the game reads only bit zero of `naghsh.chapter01.progress`, the bit previously used by the approved printer’s puzzle. Older versions do not encode which puzzle originally set bit zero. The game retains it to respect previous completion. On completion of a new level the game writes the active mask. The archived mask stays intact. The saved order is append-only.

## Content and presentation

- [Level asset](../../Assets/Naghsh/Content/Levels/garden-night.asset) and [editor authoring source](../../Assets/Naghsh/Editor/NightGarden.cs). Authoring runs offline. The shared scene instantiates ordinary image prefabs. No new runtime puzzle class, solver or scene was introduced.
- Existing one-axis drag, touch capture, RGB beam tracing, timed receivers, declarative events and conditions, visibility changes, symbol reveals and sound requests. Optical visuals follow committed solver paths. The chapter retains its original six glyphs.
- [Artwork](../../Assets/Naghsh/Art/Garden) includes three generated sources (courtyard, brass lamp, enamel flower) and seven procedural layers (filigree frame, chain, coloured glass, halo, setting, diamond and fireflies). The 55 [prefabs](../../Assets/Naghsh/Content/Prefabs/Garden) use replaceable layers and shared sprites. The pool is painted scenery. The scene uses a 2D light simulation and static glow textures. It does not simulate fluid or volumetric light.
- [Four synthesized glass chimes](../../Assets/Naghsh/Resources/NaghshSounds) use the existing Sound setting. Production sound requests resolve authored names to clips. The optical presenter uses softer receiver overlays to keep enamel visible.
- [Play Mode checks](../../Assets/Naghsh/Tests/PlayMode/GardenPlayTests.cs) cover both selectors, replay, scene entry, simulated touchscreen input, a viewport drag, interrupted exposure, reset, all sound references, incomplete discovery, retry, submission, persistence and final navigation. The printer’s existing end-to-end test now expects automatic entry into Level 02. The solver, press level asset, artwork, prefabs and shared scenes are unchanged from the checkpoint.
- Captures are live Unity Canvas renders at 720 × 1280 and 720 × 1560. Set NAGHSH_GARDEN_CAPTURE=1 and run GardenJourney with graphics enabled to reproduce them. The separate [physics investigation](Tests/Physics.md) includes the original failing report and unchanged tolerance.

## Verification

- [Edit Mode](Tests/EditMode.xml) passed 261/261. Tests include legacy masks 0, 1, 2 and 31, re-creating the store client after completion and preserving the original save.
- [Graphics-enabled Play Mode](Tests/Graphics.xml) passed 85/85. [Headless Play Mode](Tests/Headless.xml) passed the same 85 tests. The simulated touchscreen was connected before scene initialization in the final test, after a first version missed its opening press with late device setup.
- Both suites cover the existing gravity fixture, both menu paths, the approved workshop sequence, the garden’s complete playthrough, its three hints in the level data, retry, and progression back to the main menu. The geometry correction affects only the test setup.
- Unity tests simulate input and gameplay time. Physical speaker quality and first-time duration still need a human playthrough.

## APK

[Android development APK](../../Builds/Android/Naghsh-garden-development.apk) is 67,864,541 bytes (64.72 MiB), package nl.maratus.naghsh 0.1.0 (1), ARM64. Unity reported zero build errors. Archive integrity passed and the installed base APK on the Mi Note 10 matched SHA-256 `9d015be69ed40563c738a8f702f44ee1d646c0a557850e8abf693cd08d1c40e5`. An in-place installation retained the app UID, first install timestamp and legacy save.

[Mi Note 10 main menu](MiNote10-menu.png) was captured on Android 11 after a second cold launch. Both launches logged `NAGHSH catalog=2 completed=1 nextIndex=1`. The selection persisted across process restart. AAudio started successfully. No fatal crash was seen. The existing AssetPackManager class lookup and Swappy library warnings remain. Android refused injected taps with INJECT_EVENTS, so the end-to-end Play gesture was verified in Unity, with the physical menu left ready for manual evaluation.
