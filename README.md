# NAGHSH

Both production levels are manually tested and approved. See [the approved-state record](Docs/Approval/README.md). Level 03 is not started.

Open `Assets/Naghsh/Scenes/MainMenu.unity` in Unity 6000.6.11f1 and choose a portrait Game view. **Play** resumes the first unfinished puzzle. After both are complete, Play opens Level 02 for replay. The level grid and the in-game chapter panel offer unlocked levels.

1. [The Cloth Remembers](Docs/Press/README.md) is the original printer’s workshop.
2. [The Garden After Dusk](Docs/Garden/README.md) opens after completing the workshop.

**Hint** offers three progressive clues per level. **Clear** empties the answer. **Reset** restores the current puzzle. Every answer requires manual submission. The separate development entry still leads to all 25 fixtures.

## Requirements and quick start

- Unity **6000.6.11f1**, with the existing URP 2D pipeline and packages from `Packages/manifest.json`.
- Open `Assets/Naghsh/Scenes/Gameplay.unity` and press Play. Choose a portrait Game view (for example 720 × 1280).
- **Reset** restores the current level. **Next DEV Level** cycles twenty-five data-driven fixtures in the same scene: the original eight, then Gravity and Collision, Pressure Plate, Domino Chain, Wind and Weight, Magnetic Key, Magnetic Polarity, Environmental Chain, five optical fixtures, and five liquid fixtures.
- The production chapter supplies the working interface (answer slots, symbol bank, hints, submit, reset, chapter panel and local progression). Development fixtures still use the shared scene's original chrome, and Hint/Submit there are display placeholders.
- No fixture-specific runtime script is required. Entity positions are canvas reference units, relative to the puzzle viewport center.

## Author a level

1. Create an asset using **Assets → Create → Naghsh → Level Definition**.
2. Set a stable unique Level Id, schema version 1, positive content revision, and display name.
3. Add entities with unique IDs, stable asset IDs, UI prefabs with a RectTransform and Graphic (for example an Image), center-relative positions, and initial visibility. Use one prefab per asset ID.
4. Add available symbols with unique IDs and display text. Set the answer to an ordered, nonempty sequence of those IDs. Repeated answer symbols are allowed.
5. Leave Hint Ids and legacy Rule Ids empty. Configure inline Rules, Variables, Timer Ids, and Sequences using [Puzzle authoring](Docs/PUZZLE_AUTHORING.md).
6. Configure reusable capabilities, initial rotation/logical/lock state, and optional snap targets as described in [Interaction system](Docs/INTERACTION_SYSTEM.md).
7. Use **Validate Level and Print Rule Summaries** in its Inspector, then add the asset to the Gameplay object's Development Levels array in the scene. Level IDs must be globally unique by authoring convention; collection-wide validation is deferred.

Level assets stay unchanged during play. The loader validates and snapshots authored data before creating independent runtime state. Invalid assets produce an error with the asset name; an invalid replacement preserves the current session.

## Editor tools and checks

- **Naghsh → Configure Project** applies the requested Android identity and player settings without changing external tool paths.
- **Naghsh → Create Missing Development Fixtures** creates missing fixtures and scene only, and adds the scene to the global build scene list. Existing files are preserved. Save your scene before running this creation command, which opens the new scene if it is absent.
- **Naghsh → Create Missing Interaction Fixtures** creates the three Phase 2 fixtures and appends them to the shared scene; existing assets are preserved.
- **Naghsh → Create Missing Rule Fixtures** creates the three Phase 3 fixtures and appends their references to the shared scene. Existing fixture assets are preserved.
- **Naghsh → Create Missing Physics Fixtures** creates three opt-in physics fixtures, six shared material presets, basic collider-matching placeholder prefabs, and appends the Physics Levels list.
- **Window → General → Test Runner**: run EditMode and PlayMode tests. The gameplay scene must be in the global build scene list for the PlayMode test.
- **Naghsh → Build Android Development APK** builds MainMenu and Gameplay to `Builds/Android/Naghsh-garden-development.apk`, using Unity's installed Android tools. It temporarily selects the bundled SDK/NDK/JDK and restores previous External Tools paths in a finally block. The command requires Android support. This development build includes the fixture entry.

Batch equivalents (use a closed project or a separate copy):

```sh
Unity -batchmode -nographics -projectPath "$PROJECT" -executeMethod Naghsh.Editor.FoundationTools.Setup -quit -logFile setup.log
Unity -batchmode -nographics -projectPath "$PROJECT" -runTests -testPlatform EditMode -testResults editmode.xml -logFile editmode.log
Unity -batchmode -nographics -projectPath "$PROJECT" -runTests -testPlatform PlayMode -testResults playmode.xml -logFile playmode.log
Unity -batchmode -nographics -projectPath "$PROJECT" -buildTarget Android -executeMethod Naghsh.Editor.FoundationTools.BuildAndroidWithUnityTools -quit -logFile android.log
```

Do not use `-quit` with `-runTests`; the test runner exits when complete.

See [Level 02](Docs/Garden/README.md), [Art direction](Docs/ART_DIRECTION.md), [Production level guide](Docs/PRODUCTION_LEVEL_GUIDE.md), [Architecture](Docs/ARCHITECTURE.md), [Roadmap](Docs/ROADMAP.md), and [Verification results](Docs/VERIFICATION.md).

Interact with touch or the left mouse button. Assembly pieces turn 45° on tap and drag into matching sockets; Rotation demonstrates tap and continuous angular motion; Playground demonstrates toggles, overlap, and constrained movement. Reset cancels active gestures and restores all original state. See [Interaction system](Docs/INTERACTION_SYSTEM.md) for controls, data fields, conflicts, and event contracts.

The Phase 3 fixtures are indices 5–7: assemble three pieces to reveal A; tap 0 → 2 → 1 → 3 to open the sequence lock and reveal B; tap the chain switch and wait one gameplay second to reveal C. Rules and all intermediate state are authored data. Reset clears timers, sequences, variables, counters, and reveals.

See [Rule engine contracts](Docs/RULE_ENGINE.md), [Puzzle authoring examples](Docs/PUZZLE_AUTHORING.md), and [current verification evidence](Docs/VERIFICATION.md). Phase 4B adds authored wind, directional/radial forces, and bounded magnetic interactions through the existing Unity 2D adapter.

The physics fixtures are indices 8–10. Hold/drag the stone ball **around** platforms and release it into the goal; move the light/heavy objects onto the plate (only mass >=2 qualifies); tap the first domino to start the native chain. Physical release starts from rest, with gravity restored. Reset reconstructs the local physics world. Physics geometry uses 100 puzzle units/metre, independent of canvas scale. Use a portrait Game view to see the complete fixture area.

For a physical entity, enable Physics, reference a declared Physical Material preset, configure body/collider data, and validate. See [Physics system](Docs/PHYSICS_SYSTEM.md) for ownership, units, restrictions, events, rules, lifecycle, and workload evidence. The original Development Levels array remains eight entries for compatibility; Physics Levels adds three entries, and TotalDevelopmentLevelCount retains its eleven-fixture contract. Environmental Levels adds four entries; AllDevelopmentLevelCount retains its fifteen-fixture contract. See [Force fields](Docs/FORCE_FIELDS.md). Optical Levels appends five fixtures; CompleteDevelopmentLevelCount retains its twenty-fixture contract. Liquid Levels appends five; FullDevelopmentLevelCount/Next DEV Level cover twenty-five. Phase 4E has not started.

The environmental fixtures are indices 11–14: tap the wind switch (G); drag the magnet right above the enclosed key (H); tap the polarity switch to repel the body left (I); tap the environmental chain switch and wait for wind → relay → magnetic key (J). Use **Naghsh → Create Missing Force Field Fixtures** to generate missing assets and append their shared-scene references. Reset restores field configuration, poles, gust phase and physical state.

Optical fixtures are indices 15–19: drag the lamp to left-centre to align the mixed shadow pattern (K); tap both mirrors once (L); drag the red/green windows onto the upper/lower rays near x=-80, y=±50 (M); tap the darkness switch to leave only green light (N); tap the wind switch to clear the beam physically (O). Use **Naghsh → Create Missing Optical Fixtures** for missing content. See [Optics system](Docs/OPTICS_SYSTEM.md) for source types, precise geometry, linear RGB, reflection limits, receiver timing, shadow samples, rules and limitations.

Liquid fixtures are indices 20–24. For Measuring, tap source then destination: **A→B, B→C, C→A, B→C, A→B, B→C** gives B=4 and P while conserving eight units. Open good-valve and keep waste-valve closed for Q. Tap supply to observe floating/sinking (R), overflow accounting (S), or the buoyancy-trigger-optics chain (T). Use **Naghsh → Create Missing Liquid Fixtures** to create missing data. See [Liquid system](Docs/LIQUID_SYSTEM.md) for snapshot allocation, units, conservation, overflow, buoyancy, ownership, authoring and limits.
