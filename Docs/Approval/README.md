# Approved production state

The project owner has manually tested and approved both production levels on the physical Android device.

- Level 01, The Cloth Remembers (Printer’s Workshop), uses the original nine-block carving, rotation, drag, snap and manual answer submission. Its artwork, level definition, prefabs, solution and shared scene remain identical to the Level 01 checkpoint.
- Level 02, The Garden After Dusk, uses the existing beam and RGB optical simulation, vertical touch dragging, timed receivers and declarative reveal rules. Its solution is documented separately in Docs/Garden/Walkthrough.md.
- Both levels use the shared Gameplay scene and production HUD. Unlocking, replay, three hints, reset, answer retry and completion are covered by the Play Mode suite. Progress preserves the previous save and imports the approved first completion into the current catalog.
- Level 03 is not started. Additional production puzzles and engine phases remain future work.

The final audit ran 261 Edit Mode tests and 85 graphics-enabled Play Mode tests, all passing. XML reports are retained alongside this document. The separately committed physics-fixture correction, e862c2a, retains its original tolerances.

Recovery is available at codex/approved-level-01 (2a46da3). The approved two-level state is tagged approved-level-02 on codex/level-02.

The repository tracks Unity assets and their metadata, source, tests, audio, authoring tools, documentation and archived recovery material. Existing ignore rules exclude Unity caches, logs, local preferences and Android build products. There is no Git LFS configuration. A scan found no private-key or common token patterns or tracked signing-key files. This is a pattern-based audit, not a credential service scan.

The earlier device launch reports document nonfatal AssetPackManager and Swappy library lookup messages. Owner approval now confirms physical gameplay. Quantitative sustained device performance remains unmeasured.

The final Android IL2CPP ARM64 development build succeeded with zero errors. Build artifacts remain local under Builds/Android and are excluded by the existing ignore rules.
