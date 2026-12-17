See [The Cloth Remembers](Press/README.md) for the active catalog, captures and test results. The chapter and development reports below are historical.

# Production Chapter 01 verification — 2026-12-01

## Audit and preservation

Inspected Git status and history, every engine and presentation source file, all six assembly definitions, the twenty-five development fixtures, the shared scene, all existing tests and the previous documentation before changing anything. The existing engine, fixtures, tests and project settings are preserved: no destructive Git command was run, nothing was committed, and no Unity version, package or render-pipeline setting was changed. Phase 4D liquids were already implemented and verified; it was re-checked rather than rebuilt (all liquid domain and play tests pass in this run).

## Architecture changes (reusable, no level-specific scripts)

Added `AnswerSession`/`HintSequence` (authored answer entry, ordered or unordered comparison, idempotent submission, three-step hints), `ProductionProgress` behind an `IProgressStore` port, `SymbolLibraryAsset`/`SocketLibraryAsset` (chapter-wide glyph and socket artwork keyed by id), `ProductionTheme`/`ProductionHud`/`ProductionOpticalGraphic` (shared interface, restrained feedback, committed light paths plus a convex-hull umbra), authored hints and answer ordering in the level snapshot with validation, and a production catalog plus explicit production mode in `GameplayController`. Development fixtures keep their own entry point and chrome. No level-specific gameplay script exists: every outcome comes from level data and the engine's own simulations.

## Production content

Five authored levels, 36 original chapter sprites, 30 chapter prefabs, a chapter symbol library, a socket library and five optical material assets. `Naghsh/Validate Production Chapter` replays each intended solution through a real session and reports the engine result:

```
chapter-01-shadow: coverage=1 pattern=True shadowed=1,1,1,1,1,1,1,1,0,0  (eight shadowed samples, two lit)
chapter-02-tile:   four shards snapped=True, glyph-star revealed, clue visible
chapter-03-wind:   wind field enabled by the fan (verified in Play Mode, native bodies cleared)
chapter-04-orosi:  both panes snapped=True, receiver lit+colour matched, rgb=0.2/1/0.09
chapter-05-cistern: tank 5.83 VU, conservation error 0, clue visible
```

## Automated tests

- **254/254 Edit Mode tests passed**: the previous 247 plus 7 new answer/hint/progression cases.
- **87/87 Play Mode tests passed**: the previous 77 plus 10 production chapter cases.
- **341 total passed**, zero failures, zero skips.
- New Edit Mode coverage: slot placement/removal/clear, ordered vs unordered comparison, incomplete and incorrect submissions, idempotent completion, hint sequencing, progression continuation and persistence, levels without hints.
- New Play Mode coverage: chapter starts on the first production level with the shared interface, all five levels load without rule/optics/liquid faults, the shadow clue reveals but does not complete, tile assembly reveals then wrong and correct submission behaviour, reset restoring puzzle and answer state, wind clearing the leaves through the native physics field, Orosi filters lighting the rosette through the solver, the cistern requiring both valve and spring with zero conservation error, development fixtures staying reachable and separate, and the chapter panel pausing the simulation.
- One existing test (`GameplayLifecycleTests.SceneLoadsResetsSwitchesAndCleansUp`) gained a single line: it now enters the development fixtures explicitly, because the shared scene opens on the production chapter. Every previous assertion in it is unchanged.
- XML: `Docs/TestResults/Chapter01-EditMode.xml` and `Docs/TestResults/Chapter01-PlayMode.xml`.

## Android build

IL2CPP/ARM64 development build succeeded with zero errors, return code 0. APK: `Builds/Android/Naghsh-chapter01-development.apk`, 44,859,488 bytes, SHA-256 `d85340cf2a5bc83c79a38bda54fba01a532fb5b83672dd814302f25a7e04dcf7`. Previous verified APKs are retained. Package identity `nl.maratus.naghsh`, version 0.1.0 (1), API 26 minimum, portrait, ARM64 only, development configuration — all unchanged.

## Device verification

**Pending.** No Android device is attached to this Mac (`adb devices` reports an empty list), so install, launch, touch navigation, puzzle solving, reset, pause/resume, exception logs, screenshots and performance measurements were not performed. Nothing on-device is claimed.

## Visual evidence

`Docs/Preview/` holds one composite per level, produced by `Naghsh/Export Chapter Previews` from the real sprites at their authored positions, sizes and rotations. These are asset composites, not rendered gameplay captures: this Mac runs Unity headless, so no in-game screenshot could be taken.

## Known limitations

- Artwork is concept-quality procedural raster illustration, not final production art.
- No audio assets; every level already emits sound request keys.
- No Persian typography or RTL layout; hints are plain strings and remain localizable.
- Completion-time targets are design estimates, not measured playtest data.
- Level 5 depends on Phase 4D and uses only its verified capabilities (finite source, valve-controlled connection, container capacity, submerged receiver, native buoyancy). No free-flow fluid simulation was added.

---

# Phase 4D implementation and verification — 2026-12-01

## Inspection, preservation and architecture

Inspected Git status, existing session/state/rules/physics/environment/optics/controller/authoring/test sources and the required project documentation. Retained the user's uncommitted work and existing project/cloud/tutorial/build-profile settings, with no branch/commit operation. SHA-256 evidence covers **111 original files**: every previous test and fixture asset/metadata file, previous physical/optical material assets/metadata, six asmdefs, packages and version/render settings. Both main and isolated verification copies retain those hashes. All **twenty original fixture assets and all original material assets** remain unchanged. Unity 6000.6.11f1, URP 2D 17.6.0, Input System 1.20.1 and Android identity/settings are preserved.

Added immutable liquid/container/source/drain/connection/valve/receiver and optional body/material response definitions, per-session runtime state, stable-ID snapshot flow allocation, finite/infinite-source accounting, explicit drains/spills, bounded overflow, command pulses, exact-state receivers/coalesced notifications, capped native buoyancy/resistance, guarded rule integration, standard Inspector DTOs/validation and reusable Canvas fills/streams/labels/gizmos. No second native solver, particle-based gameplay or independent MonoBehaviour simulation loop was introduced. Nonphysical liquid levels use a bounded fixed-step accumulator in the existing controller; physical levels flow/commit/apply buoyancy before the existing Unity 2D step.

Historical catalog APIs retain their original count contracts through CompleteDevelopmentLevelCount=20. LiquidLevelCount=5 and FullDevelopmentLevelCount=25 describe the complete navigation catalog. New indices are 20 Measuring → P, 21 Reservoir and Valves → Q, 22 Floating Clue → R, 23 Overflow → S, 24 Environmental Chain → T. All five are authored data/rules in the shared Gameplay scene; LiquidFixtures is an Editor-only generator, with no fixture-specific runtime controller.

New files: Engine/Liquids/LiquidDefinitions.cs, LiquidRuntimeState.cs, LiquidSimulation.cs; Engine/Validation/LiquidValidator.cs; Infrastructure/Content/AuthoredLiquids.cs; Presentation/Physics/LiquidPresentationAdapter.cs; Editor/LiquidFixtures.cs; Tests/EditMode/LiquidDomainTests.cs; Tests/PlayMode/LiquidPlayTests.cs. Added five level assets and a reusable transparent container hit-target prefab/metadata. Extended existing immutable snapshots, optional material/body fields, session/context/rule/events/validation, native fixed-step integration, controller/catalog and Inspector/setup. Updated README, ARCHITECTURE, ROADMAP, PUZZLE_AUTHORING, PHYSICS_SYSTEM and VERIFICATION; created LIQUID_SYSTEM.md. Full logs/APKs are Git ignored; XML/preservation/device evidence is under Docs.

## Automated verification

- **247/247 Edit Mode tests passed**: 214 original plus 33 liquid cases.
- **77/77 Play Mode tests passed**: 63 original plus 14 liquid/native/fixture/touch/workload cases.
- **324 total passed**, zero failures/skips. All **277 original cases** are unchanged and their exact case names appear as passing in the final XML.
- Final Editor compilation and Android player compilation succeeded, with no C# compiler errors/warnings found. Pre-existing Unity UAC0009 analyzer notices about DEVELOPMENT_BUILD logging directives remain; no warning-free build claim is made.

Domain coverage includes invalid capacities/volumes/numbers/references/mixing/tilt/overflow cycles/actions, partial and until-blocked transfers, shared-source/shared-destination competition, one-step snapshot propagation, finite exhaustion/infinite creation, valve limits/rates, drains to reservoirs/sinks, stop/route/spill policies, overflow backpressure, gravity transfer, explicit-add/remove accounting, a **20,000-step closed cyclic conservation test**, zero/full boundaries, submerged proxy fractions, gravity direction/force caps/zero gravity, guarded threshold rules/observer reentry, flow-pulse visibility, notification coalescing with exact receivers, independent state and reset. Empty-to-nonempty transitions intentionally force a volume notification even below the 0.01 VU quantum; the new test was corrected to account for that documented transition.

Play Mode verifies the six-pour 8/5/3 measuring solution and conserved total, incorrect/correct valve gates and finite supply, actual Unity floating/sinking and authoritative synchronization, overflow mechanism/spill ledger, real buoyancy-trigger-optical chain, held/frozen/locked/snapped/static/kinematic/hidden/gravity-disabled response policies, material defaults, membership deduplication, reset/pause/resume/transition/stale-generation protection, unchanged authored assets, rendered synthetic Touchscreen selection through the liquid overlay, all twenty-five fixture loads and representative simultaneous cyclic/native workloads. All previous physics/environment/optical/interaction/rule/timer regressions pass.

Tests/builds use the installed Unity executable and isolated `/tmp/naghsh-phase1-verify`, leaving the user's Editor checkout available. Native tests use the actual local Unity 2D solver and tolerances. Tank floor presentation/collision geometry was aligned with the new logical bottom before final tests. No old test was edited or weakened. XML: Docs/TestResults/Phase4D-EditMode.xml and Phase4D-PlayMode.xml; preservation: Phase4D-preservation.json. Logs: Logs/NaghshPhase4D (Git ignored).

## Conservation and performance evidence

Apple M4 (Mac16,10), macOS 26.5.2, Unity 6000.6.11f1 headless Editor/Mono/native 2D, authored timestep **1/60 s**. Each requested workload uses cyclic simultaneous connections and one opt-in native buoyant body per container. Warm-up: 120 native steps (two simulated seconds). Measurement: 300 native steps (five simulated seconds). Then **6,000 additional flow-only steps** (100 simulated seconds) exercise extended conservation without pretending to benchmark another 100 seconds of native simulation. The pure domain cyclic test separately covers 20,000 steps.

| Containers | Connections | Bodies | Total mean ms | Total worst ms | Flow mean ms | Flow worst ms | Buoyancy mean ms | Buoyancy worst ms | Final volume error VU |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 5 | 5 | 5 | 0.03054 | 0.03850 | 0.00394 | 0.00930 | 0.00898 | 0.01430 | 6.9917405E-12 |
| 15 | 20 | 15 | 0.17309 | 0.21130 | 0.01349 | 0.01810 | 0.04939 | 0.06000 | 2.8137492E-11 |
| 30 | 50 | 30 | 0.59448 | 0.65970 | 0.03097 | 0.04280 | 0.16832 | 0.20420 | 0 |

Total includes liquid allocation/audit/commit, gravity/fields, buoyancy, native simulation/contact queries/snapshot synchronization, liquid boundary/receiver/membership publication, and the empty optical/rule pump. Flow and buoyancy intervals are instrumented separately within the native step. Rendering/UI mesh/GPU work is excluded. These are single-run CPU means/sample maxima, not percentiles, real-time frame durations or mobile FPS results. Extended error values are within 3e-11 VU in these runs; production accounting guards use the documented 1e-7 + 1e-10×reference-volume tolerance rather than claiming exact real arithmetic.

GC.GetAllocatedBytesForCurrentThread returned zero for a known 100,000-byte allocation probe, so managed allocation readings are **unavailable/unreliable**, not proof of zero allocation. Buffers/plans/metadata are reused; typed transition events, enumeration and label/mesh growth may allocate. No blanket zero-allocation claim is made. Rendering cost and sustained physical-device pacing/thermal behaviour are separately unmeasured.

## Android and physical-device verification

Final IL2CPP/ARM64 development build succeeded with **zero build errors**, return code 0. APK: `Builds/Android/Naghsh-development.apk`, 59,265,991 bytes, SHA-256 `753973b758fc60607421135df5b5b2338a72ea15abadde79daff8531f68eeff6`. Previous Phase 4C APK is retained as `Builds/Android/Naghsh-phase4c-development.apk`. Verified package `nl.maratus.naghsh`, version 0.1.0 (1), API 26 minimum/36 target, portrait, debuggable and ARM64 only. APK payload inspection confirms the new liquid fixture data is included.

The Mi Note 10 manual pass covered transfers and reveals Q through T. The player clarified that they did not bring B to four units. Reveal P passed in Play Mode and remains unverified on this phone.

## Known limitations and stopping point

The model supports upright rectangular capacity/height regions, one water-model liquid, and no rotating-vessel pouring. Capacities are independent gameplay VU, not derived from geometric vessel depth. Stable-ID allocation can starve later competing edges and intentionally does not reuse outgoing-freed capacity until the next step. Overflow-only cycles/shared-valve branch configurations are rejected; ordinary cycles are bounded and conservative. Discrete pours commit instantly and stop at capacity; overflow applies to continuous incoming flow. Drains can target reservoir containers, not source reserve fields.

Buoyancy uses a world-aligned proxy/effective displaced volume and maximum overlap fraction, not actual collider integration, pressure, angular hydrodynamics or displacement feedback into water level. Static/kinematic/held/locked/snapped/frozen/hidden bodies get no liquid force. Zero/disabled gravity removes buoyancy but resistance can still oppose motion. Visuals are committed flat fills/streams/labels; no particle fluid/waves or final art is implemented. High-frequency volume events coalesce, while exact state and threshold queries remain current. Dense initial memberships may require suitable queue budgets.

Existing single-solid physical dragging, restricted manual physical rotation, thin-trigger sampling, sampled shadows/direct broad lighting, beam-only reflected gameplay and native platform-dependent trajectories remain. Additional device/aspect-ratio and sustained thermal/GPU measurements require separate evidence. See LIQUID_SYSTEM.md for exact volume ledger, overflow, force, event, command/query timing, lifecycle and authoring contracts.

Phase 4D is the stopping point. Thermal/fire, evaporation/steam/phase changes/reactions, CFD/SPH/terrain fluids, complex mixing, realistic pressure/waves/rotating-vessel hydrodynamics, production art, backend/ads/billing, final answer submission and Phase 4E are not implemented. Future thermal extensions are documented through existing versioned definitions/ledger/events only; unused temperature abstractions were not added.

---

# Phase 4C implementation and verification — 2026-12-01

## Inspection, preservation and architecture

Inspected Git status, existing Core/Content/Presentation/Editor/tests and required project documentation. Existing uncommitted Phase 1–4B work and project/cloud/tutorial/build-profile settings were retained, with no branch or commit operation. Pre-change SHA-256 evidence covers **69 original files**, including every existing test and fixture asset/metadata file, all six asmdefs, package files and renderer/version settings. Both main and isolated verification copies retain all those hashes. All **fifteen original fixture assets** remain unchanged. No Unity/package/pipeline upgrade or Android identity change was made.

Inspected installed URP 2D 17.6.0 Light2D/Light2DPoint/ShadowCaster2D sources. Since the shared gameplay scene renders overlay Canvas Graphics, selected a reusable Canvas optical adapter driven by the pure solution. No scene renderer replacement, dynamic Unity-light proliferation, GPU readback or rendered-pixel truth is introduced. Six assemblies are unchanged. Physical optical participants render committed poses so visible blockers agree with beam endpoints.

Added immutable optical/source/surface/material/receiver/shadow definitions, double-precision geometry/reflection and linear RGB calculations, isolated configuration/state, cached bounded iterative paths, direct and beam receivers, mixed positive/negative shadow samples, gameplay-clock duration/hysteresis, typed changed-only events, validated declarative queries/actions, standard Inspector DTOs/material assets, optical summaries/gizmos and one reusable Canvas overlay. Relevant owner transforms and reused collider flags invalidate the solution; rule processing evaluates complete optical state before FIFO pumping. No fixture-specific runtime gameplay code exists.

The original historical catalog count APIs remain 8/3/11/4/15. OpticalLevelCount=5 and CompleteDevelopmentLevelCount=20 describe the full combined catalog; Next DEV Level and LoadLevel use the full count. Original indices remain unchanged. New fixtures are 15 Shadow Reveal → K, 16 Hall of Mirrors → L, 17 Colored Windows → M, 18 Light and Darkness → N, and 19 Environmental Optical Chain → O. The chain uses actual wind/native body motion/reused collider geometry/beam reception/rules. Mirror success checks receiver geometry, never hardcoded angles.

New files: Engine/Optics/OpticalDefinitions.cs, OpticalGeometry.cs, OpticalRuntimeState.cs, OpticalSolver.cs; Engine/Validation/OpticalValidator.cs; Infrastructure/Content/AuthoredOptics.cs and OpticalMaterialAsset.cs; Presentation/Physics/OpticalPresentationAdapter.cs; Editor/OpticalFixtures.cs; Tests/EditMode/OpticalDomainTests.cs and Tests/PlayMode/OpticalPlayTests.cs. Added eight optical material assets and five level assets/metadata. Extended immutable level snapshots, existing session/context/rule validation/queries/actions/events, Inspector and catalog/setup. Updated README, ARCHITECTURE, ROADMAP, PUZZLE_AUTHORING and VERIFICATION; created OPTICS_SYSTEM.md. XML/preservation/device evidence is under Docs; APKs/full logs remain Git ignored.

## Automated verification

- **214/214 Edit Mode tests passed**: 177 original plus 37 optical cases.
- **63/63 Play Mode tests passed**: 51 original plus 12 optical/native/fixture/touch/workload cases.
- **277 total passed**, zero failures/skips. All **228 original cases** remain unchanged and their exact case names appear as passing in the final XML.
- Final installed-Editor compilation succeeded. Android outcome is recorded below. Pre-existing UAC0009 analyzer notices for DEVELOPMENT_BUILD logging directives remain; no warning-free compilation claim is made.

Geometry tests exercise segment/circle intersections, grazing/parallel/surface origins, inside opaque/glass, rotated box/circle/polygon occlusion, stable coincident hit ordering and optical masks. Reflection tests exercise normalized vectors, real two-mirror paths/energy, one/two-sided fronts/backs, outward closed-polygon normals, reflection/path limits and self-hit avoidance. Color tests cover additive independent source energy, source filters, RGB transmission and volume attenuation. Receiver/shadow tests cover thresholds, initial and deduplicated transitions, duration/pause/reset, negative shadow samples and baseline eligibility. Guarded rule timing, direct-observer reentry/pending-transition protection, fail-closed budgets, validation-before-replacement, isolation and complete configuration/mirror reset are covered.

Play Mode covers all five authored reveals, moving lamp/filter/occluder transforms, two independent pointer rotations, rendered synthetic Touchscreen taps through real UI routing, static/moving/reflection/shadow workloads, actual physics/force-field integration, reset/pause/completion/unload/stale generations, authoring immutability, quality independence, optical-object teardown/recreation and all twenty fixture loads. Original interaction/native/rule/timer regressions remain intact. Initial new test expectation/setup mistakes were corrected against reflection mathematics and existing Tappable validation; no existing test was edited or weakened.

Tests and builds run with Unity 6000.6.11f1 against `/tmp/naghsh-phase1-verify`, leaving the user's open checkout available. Native integration uses the existing local Unity 2D solver. XML evidence: Docs/TestResults/Phase4C-EditMode.xml and Phase4C-PlayMode.xml. Full logs: Logs/NaghshPhase4C (Git ignored).

## Optical performance evidence

Apple M4 (Mac16,10), macOS 26.5.2, Unity 6000.6.11f1 headless Editor/Mono. Each workload uses the requested source/surface/receiver counts and **16 mixed shadow samples**. Sources alternate beams/direct point sources; two long flat mirrors create repeated reflections, with additional mirror/transmissive surfaces. Warm-up: 30 evaluations. Moving workload: 200 evaluations with a small alternating source-angle change. Cached workload: 1,000 unchanged evaluations, with an assertion that the geometry-evaluation counter does not advance.

| Sources | Surfaces | Receivers | Moving mean ms | Moving worst ms | Cached mean ms | Rays | Segments | Reflected segments drawn | Sample-source evaluations |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 2 | 5 | 2 | 0.02867 | 0.04540 | 0.001769 | 31 | 35 | 4 | 18 |
| 5 | 15 | 5 | 0.15594 | 0.17930 | 0.003560 | 69 | 114 | 14 | 42 |
| 10 | 30 | 10 | 0.70807 | 0.75840 | 0.006871 | 195 | 305 | 23 | 130 |

Times measure OpticalSolver.Evaluate including geometry tracing, contribution/receiver/shadow commitment, threshold/duration logic and transition publication. Source-command setup occurs outside the timed window. Ray/segment/sample counts are from the final dirty evaluation; cached evaluations reuse that solution and create no new traced rays. All workloads assert at least one reflected segment. These are single-run CPU means/sample maxima, not percentiles or sustained real-time results. The optical boundary is driven by existing gameplay updates (normally 1/60 s on physical levels); benchmark iterations are run as fast as the headless process allows, not at display frame cadence.

GC.GetAllocatedBytesForCurrentThread returned **zero for a known 100,000-byte allocation probe**, so its zero workload readings are unreliable and managed allocation measurements are explicitly **unavailable**. Reused arrays/caches/container capacities avoid obvious recurring collection construction, but typed events and mesh/list growth can allocate. Rendering/UI mesh/GPU cost is excluded and remains separately unmeasured; no zero-allocation, device-FPS or thermal claim is made.

## Android and physical-device verification

Final Android IL2CPP/ARM64 development build succeeded with **zero build errors**, return code 0. APK: `Builds/Android/Naghsh-development.apk`, 59,264,631 bytes, SHA-256 `418d07f032bbb9d509c9fe8e4d4a660f59027b1d92edd09c6e483a3d7f102a4f`. Previous Phase 4B APK retained as `Builds/Android/Naghsh-phase4b-development.apk`. Identity `nl.maratus.naghsh`, version 0.1.0 (1), minimum API 26, target API 36, portrait, ARM64 and development/debuggable configuration remain unchanged.

The final APK was installed and launched successfully on the authorized **Xiaomi Mi Note 10**, Android 11/API 30, 1080×2340 portrait. The user accepted the manual check list (corrected polarity index 13, optics 15–19, touch mirror rotation/beam alignment, light/shadow consistency, Reset and background/resume) and reported **“nice, all of them works.”** No code changes followed this manual test; the APK SHA above is the tested build.

Captured process logs independently confirm **K/L/M/N/O** reveals, successful light-switch and wind-switch rules, repeated reveals after reset/level cycling, and no failed-rule records or managed gameplay exceptions/Android fatal crash. The corrected polarity repeat is included in the user's requested-check pass report; the retained process log contains no I reveal for independent corroboration of that individual check. These are manual physical interaction results, not injected-touch claims.

Screenshots visually confirm the current portrait layout and committed optical paths/sample targets. Evidence: Docs/DeviceEvidence/Phase4C-device-launch.png, Phase4C-device-progress.png, Phase4C-device-manual-progress.png, filtered Phase4C-*-events.txt and Phase4C-device-report.json. Full package/activity/memory/graphics/process logs are retained under Logs/NaghshPhase4C/Device (Git ignored).

One later memory snapshot reports **PSS 291,884 kB (~285.0 MiB)**. This is instantaneous process memory during manual fixture use, not a leak test or sustained budget. Android gfxinfo records only three Android UI frames and does not characterize Unity Surface rendering; its percentiles are not used to claim frame rate. **Sustained Unity frame pacing/GPU/thermal behaviour, quantitative device optical CPU cost and additional aspect ratios remain unverified.**

The startup log includes the same nonfatal AssetPackManager ClassNotFoundException seen in retained Phase 3 evidence. The app continued normally. No Play Asset Delivery package/settings change was made. The final automated and manual checks apply to the same corrected Phase 4C build.

## Known limitations and stopping point

Point/Cone/Directional receivers use direct centre samples; broad reflected lighting belongs to Beam sources. Directional lights use a forward plane/depth model with unbounded lateral span. Beam width is visual only; receivers use circular intersection radius. Source intensity/RGB and shadow peak-energy thresholds are gameplay quantities, without inverse-square source attenuation or spectral accuracy. Closed filters attenuate on entry, segment filters on crossings; one-sided backs absorb. Circle mirrors/refraction are rejected.

Shadows use authored sample points, including required-lit negative samples; they are not full silhouettes. Initial baseline eligibility prevents simply turning lights off from solving a shadow target. Whole-level bounded recomputation occurs when relevant optical inputs change, with static-path caching rather than a spatial accelerator. Epsilon-scale/grazing cases have explicit stable conventions. Budget overflow fails closed until Reset. Optical configuration changes affect source configuration immediately but receiver/shadow queries at the next rule boundary. Rendering caps displayed paths at 4,096 without changing gameplay, and uses placeholder glows/fans/sample markers rather than photorealistic illumination or full dynamic shadow meshes.

Existing single-solid physical dragging, restricted manual physical rotation, fast thin-trigger sampling and platform-dependent native trajectories remain. Additional aspect ratios, sustained mobile rendering/thermal performance and quantitative device optical CPU cost require separate evidence. Complete architecture, geometry, energy, rule, lifecycle, authoring and limit contracts are in OPTICS_SYSTEM.md.

Phase 4C is the stopping point. Liquids/buoyancy, thermal/fire, refraction/diffraction, curved mirrors, full spectral/photorealistic rendering, production art, final answer submission, backend/ads/billing and Phase 4D are not implemented.

---

# Phase 4B implementation and verification — 2026-12-01

## Implementation and preservation

Inspected the existing source, Git status and required documentation before extending Phase 4A. Existing uncommitted work was retained, with no branch/commit operation. Unity 6000.6.11f1, six assembly definitions, packages, render settings and Android identity/configuration are unchanged. Pre-change SHA-256 evidence covers 56 original test/fixture/assembly/package/render-setting files. Both the main project and tested copy retain those original hashes. All eleven existing fixture assets remain byte-for-byte unchanged. Iron's shared material gains only the optional Attractable magnetic response; its prior physical coefficients/mass remain unchanged. Other presets remain nonmagnetic.

Added immutable field/magnetic definitions, isolated per-session runtime state, bounded field and unique-pair evaluation, force calculation/falloff/gusts/filtering/caps, typed changed-only environmental events, current-state queries, explicit validated rule actions, Inspector DTOs, native fixed-step integration, reusable field/magnetic development indicators, and four authored fixtures. No second solver, competing transform writer, arbitrary scripts or fixture-specific runtime gameplay code was introduced.

Catalog compatibility: the original eight-entry Development Levels and three-entry Physics Levels arrays remain unchanged. Historical TotalDevelopmentLevelCount remains eleven to preserve the existing regression contract. EnvironmentalLevelCount is four; AllDevelopmentLevelCount and navigation cover all fifteen fixtures. Existing indices retain their meaning.

New files: Engine/Environment/ForceFieldDefinitions.cs and ForceFieldSystem.cs; Engine/Events/EnvironmentalEvents.cs; Engine/Validation/ForceFieldValidator.cs; Infrastructure/Content/AuthoredForceFields.cs; Presentation/Physics/ForceFieldVisuals.cs; Editor/ForceFieldFixtures.cs; Tests/EditMode/ForceFieldDomainTests.cs; Tests/PlayMode/ForceFieldPlayTests.cs; four dev-fields level assets and metadata. Extended existing definitions, content snapshots, session/context, native adapter, rule/validation library, scene catalog and fixture setup. Updated README, ARCHITECTURE, ROADMAP, PHYSICS_SYSTEM and PUZZLE_AUTHORING; created FORCE_FIELDS.md. Test XML and preservation evidence are in Docs/TestResults; complete logs are Git ignored under Logs/NaghshPhase4B.

## Automated verification

- **177/177 Edit Mode tests passed**: all 142 original plus 35 environmental cases.
- **51/51 Play Mode tests passed**: all 38 original plus 13 environmental/native/fixture/workload cases.
- **228 total passed**, zero failures/skips. All **180 original tests** remain unchanged and their exact test-case names appear as passing in the final XML.
- Final Editor compilation succeeded. No C# compiler errors/warnings (`error CS`/`warning CS`) were found. Unity still reports the pre-existing UAC0009 analyzer notice for DEVELOPMENT_BUILD logging directives; this is not represented as a warning-free build.

Domain coverage includes validation and rejection before replacement, directional/radial forces, falloff, zero-centre safety, caps/accumulation, entity/category/material filters, wind multipliers, pole attraction/repulsion/nonmagnetic behaviour, unique pairs/equal-opposite contributions, initial/change-only membership, disable/exit, guarded rule effects, isolation, gust phase, all mutable configuration reset, owner movement/hiding and polarity permissions. Native/scene coverage includes different mass acceleration, simultaneous fields, attraction/repulsion, moving owner fields, hidden/held/locked/snapped recipients, resumed forces, pause/reset/completion/transition/stale-generation protection, all four new fixture reveals and all fifteen loads. All original physics, interactions, rules, timer and asset-immutability tests pass.

Tests use the installed Unity executable and isolated project `/tmp/naghsh-phase1-verify`, leaving the user's open Editor checkout available. Native tests call Unity's actual local 2D solver with tolerances; they do not assert exact cross-platform trajectories. The initial new snap test incorrectly attempted snapping outside the established target tolerance; its setup was corrected to move into range before testing ownership. No existing test was changed or weakened.

## Performance evidence

Apple M4, Mac16,10, macOS 26.5.2; Unity 6000.6.11f1 headless Editor/Mono/native 2D. Each workload warms up 120 fixed steps (two simulated seconds), then measures 300 steps at 1/60 s (five simulated seconds). Bodies have mixed North/South/Attractable responses and lightweight simultaneous directional fields. All are dynamic circles; there is no floor in this environmental workload. The final magnetic candidate counts below are response-compatible unordered pair candidates; each pair is considered only once per step.

| Bodies | Fields | Total mean ms/step | Total worst ms/step | Environment mean ms/step | Environment worst ms/step | Magnetic candidates |
| --- | --- | --- | --- | --- | --- | --- |
| 10 | 2 | 0.08071 | 0.37120 | 0.06213 | 0.07300 | 42 |
| 25 | 5 | 0.43266 | 0.49280 | 0.38045 | 0.41840 | 272 |
| 50 | 10 | 1.64400 | 4.13770 | 1.52195 | 1.64100 | 1105 |

Total includes native stepping, contact work, state commitment, gameplay clock and empty rule pumping. Environment instrumentation separately measures force calculation/application, membership calculation and environmental publication around native simulation. Environmental force application includes PhysicsSystem/driver command and snapshot overhead. Stopwatch overhead is included; these are single-run sample means/maxima, not percentiles or real-time frame durations. The recorded 50-body total worst case includes work outside the environmental measurement. Rendering, UI mesh generation, GPU and hardware thermal behaviour are excluded.

Phase 4A's historical 10/25/50-body baseline remains below, with a different gravity/floor workload; it is not a controlled direct subtraction baseline. Maximums are 32 fields/128 physical bodies: at most 4096 field/body checks and 8128 unordered pair candidates. Reused arrays/containers avoid recurring collection allocation, but typed change events and existing pose events can allocate. No zero-allocation or sustained mobile frame-rate claim is made.

## Android and device verification

Final Android IL2CPP/ARM64 development build succeeded with **zero build errors**, return code 0. APK: `Builds/Android/Naghsh-development.apk`, 59,264,631 bytes, SHA-256 `7c39f183bb35cd23c944e202e3a564f7df247f926561db8284aa0e5ad45ba028`. Previous APK retained as `Builds/Android/Naghsh-phase4a-development.apk`. Verified package identity `nl.maratus.naghsh`, version 0.1.0 (1), API 26 minimum/36 target, portrait, ARM64 only and development/debuggable settings.

Mi Note 10 (Android 11/API 30, 1080×2340) was connected and authorized. Installed via adb install -r and launched successfully. The user manually tested all seven Phase 4A/4B fixtures and the requested touch/drag, activation, active-physics reset, background/resume and Phase 3 timer pause/reset checks, reporting **“all of them was OK”**. Device logs independently record D/E/F/G/H/I/J reveals and successful wind activation, polarity reversal and magnetic relay rules. These are manual interaction results corroborated by logs, not injected-touch claims.

Manual testing used APK SHA-256 `f74cac53dd46b27ff0a5689d527e6864fdba62cfad6a3fb0ce5bd67ef7bcd179`, preserved as Naghsh-phase4b-manually-tested.apk. The final build additionally normalizes numeric/name enum spellings in the MagneticPolarity condition (covered by an added assertion and both final suites); fixture assets, force/physics/interaction/lifecycle code are unchanged by that correction. The final APK was installed successfully and UnityPlayerGameActivity launched again; manual fixture tests were not repeated on that rebuild. Separate final-launch evidence records this outcome.

Collected device screenshots, typed rule/reveal logs, package, activity, memory and graphics samples. One sample reports PSS 282,903 kB (~276.3 MiB); this is instantaneous process memory during manual use, not a sustained budget or a leak test. Android gfxinfo reported only three Android UI frames and does not characterize Unity Surface rendering, so its percentiles are not used to claim Unity frame rate. **Sustained GPU frame pacing, thermal behaviour and quantitative device environmental CPU timings remain unverified.**

The startup log includes a nonfatal AssetPackManager ClassNotFoundException also present in the retained Phase 3 log. The app continued normally; no new managed gameplay exception or Android fatal crash was observed in the captured log. No Play Asset Delivery dependency/settings were added. Detailed source logs remain in Logs/NaghshPhase4B/Device; filtered evidence and the explicit manual report are in Docs/DeviceEvidence/Phase4B-*.

## Known limits and stopping point

Region membership uses authoritative body centres. Falloff and magnetism are bounded gameplay models. Mutual magnetic range is the smaller endpoint range; externally powered Magnetic fields have no reaction body. Body/material magnetic overrides replace the complete response. Held/static/kinematic/locked/snapped/frozen bodies can act as sources but cannot receive environmental forces. Hidden sources/targets are excluded; input-disabled owners remain powered unless their field is explicitly disabled. Owner-local fields cannot be repositioned by SetFieldPosition, and rectangle range changes require authored Size edits. Existing single-solid-collider dragging and restricted manual rotation remain unchanged.

Membership/trigger transitions are fixed-step samples; fast crossings between samples can be missed. Initial membership can create a bounded burst of events; author queue/execution limits accordingly. Automatic magnetism uses a bounded pair pass rather than a spatial grid. Development indicators cap displayed pair links at 32 and saturate strength-arrow length; they never determine gameplay. Native physics remains platform-dependent. Complete contracts/examples are in FORCE_FIELDS.md.

Phase 4B is the stopping point. Optics, liquids/buoyancy, thermal/fire, scientific fluid/electromagnetic simulation, production art/puzzles, final answer submission and backend/ads/billing are not implemented. Phase 4C has not started.

---

# Phase 4A implementation and verification — 2026-12-01

## Inspection, preservation, and design decisions

Reviewed the existing source and README, ARCHITECTURE, ROADMAP, VERIFICATION, INTERACTION_SYSTEM, RULE_ENGINE, and PUZZLE_AUTHORING before integration. The main conflict was competing writes from native dynamics, pointer commands, rule actions, and canvas rendering. The solution is a level-local native physics scene with a pure domain port, explicit effective ownership modes, committed snapshots, and read-only presentation. Physics geometry is independent of canvas/screen scale at 100 puzzle units/metre.

Unity remains 6000.6.11f1, URP 2D 17.6.0, Input System 1.20.1. All six assembly definitions, package manifests/lockfiles, renderer settings, original tests, and eight original fixture assets were preserved. Pre-change SHA-256 evidence covers 45 original test/fixture/assembly/package/render-setting files; preservation results are stored in Docs/TestResults/Phase4A-preservation.json. Existing uncommitted Phase 1–3 work, cloud/tutorial/player settings, and Android profile were retained. No branch or commit operation was made.

The original Development Levels array remains the original eight-entry catalog; a Physics Levels array appends three fixtures. DevelopmentLevelCount preserves its existing base-catalog contract and TotalDevelopmentLevelCount is eleven. Next DEV Level cycles all eleven. The old eight-fixture integration test was neither edited nor weakened; new coverage checks the full combined catalog.

## Delivered implementation

- Immutable body/collider/material/world data; isolated PhysicsBodyState; typed commands, queries, events, and a pure IPhysicsDriver port. Core has no Unity Physics references.
- Static/kinematic/dynamic native bodies; mass/default mass, local gravity, damping, constraints, initial velocities, detection mode, optional interpolation; Box/Circle/Polygon geometry, offsets, enabled flags, symmetric masks, and physical materials.
- Six reusable material assets: wood, stone, iron, glass, rubber, ice. They are gameplay presets, not environmental/scientific material models.
- LocalPhysicsMode.Physics2D scene using Unity's solver, default 1/60 s, bounded substeps/backlog, native shape casts, reusable contact/query buffers, committed snapshots, and canonical entity contact aggregation. Global Physics2D gravity/layer/simulation configuration remains unchanged.
- Physics-aware pointer ownership and collision-swept dragging; zero-velocity release; collision-checked snap/rollback; mode restoration; pause/completion/teardown/generation handling. Unsupported composite dragging and solid manual angular sweeps are rejected rather than silently teleporting geometry.
- Physical contact/mode triggers, side-effect-free geometry/mode/mass/speed/material conditions, and explicit force/impulse/torque/velocity/gravity/freeze/wake/sleep/collider actions through existing rule validation/failure semantics.
- Current-shape queries after explicit commands avoid stale manifold reads; collision/trigger transition history is fixed-step data. Faults retain last committed state/queries, reject subsequent work, and recover through Reset. Native snapshots are validated as a batch before commitment.
- Three authored fixtures: index 8 Gravity and Collision → D; index 9 simplified mass-qualified Pressure Plate → E; index 10 native Domino Chain → F. No dedicated runtime fixture scripts. Runtime Scene-view collider/trigger gizmos and basic circle/box/domino/trigger placeholder prefabs are included.

## Automated tests and compilation

- **Edit Mode: 142/142 passed** (111 original + 31 new physics cases).
- **Play Mode: 38/38 passed** (16 original + 22 new native/UI/fixture/performance cases).
- **180 tests passed**, zero failures/skips. All **127 original tests** are preserved unchanged.
- Editor compilation succeeded with no NAGHSH C# warnings/errors in the final test logs. Android compilation/build outcome is recorded below.

Tests use the installed Unity executable and isolated verification copy `/tmp/naghsh-phase1-verify`, leaving the user's Editor checkout available. Original 127 tests are retained unchanged. Native tests call the actual local Unity 2D solver with fixed steps/tolerances, not a custom or mocked solver. Domain tests inject a port only to verify pure command/ownership contracts. XML evidence is Docs/TestResults/Phase4A-EditMode.xml and Phase4A-PlayMode.xml; detailed logs are under Git-ignored Logs/NaghshPhase4A.

Coverage includes invalid mass/material/numeric/geometry/filter/ownership data; collider-pair deduplication; typed payloads/filters; committed queries and fault behavior; gravity/collision/trigger entry-exit; constrained casts/no tunneling/release; physical rotation/snap/lock/reset; native polygon/material/filter configuration; pause/completion/catch-up protection; interpolation; physical rule impulses; disposal/stale events; pressure-light rejection/heavy activation; native domino completion; rendered virtual-mouse input/state synchronization; reset/level transitions; authored-asset immutability; Phase 3 timer reset; all eleven fixtures; and every prior non-physical regression.

## Representative performance workloads

Environment: Apple M4 (Mac16,10), macOS 26.5.2, Unity 6000.6.11f1 headless Editor/Mono/native 2D physics. Each workload has the specified dynamic circle count plus one static floor. Warm-up: 120 fixed steps. Measurement: 300 steps at 1/60 s (five simulated seconds), including local native simulation, gravity, snapshot commitment, contact queries/aggregation, and an empty indexed rule pump. No UI/GPU/device workload is included.

| Dynamic bodies (+1 static floor) | Fixed steps | Measured total | Mean per step | Final logical pairs |
| --- | --- | --- | --- | --- |
| 10 | 300 | 4.824 ms | 0.0161 ms | 10 |
| 25 | 300 | 13.917 ms | 0.0464 ms | 25 |
| 50 | 300 | 192.744 ms | 0.6425 ms | 50 |


These are single-run Editor CPU measurements, not Android frame-rate results or a universal performance guarantee. Typed change events can allocate; common native query paths reuse arrays and contact containers. Rendering does not repeatedly teleport bodies, and unrelated rules are not polled. Sustained Android performance remains unverified.

## Android build and device verification

Final Android development build succeeded with **zero build errors**. APK: `Builds/Android/Naghsh-development.apk` (59,265,388 bytes), SHA-256 `01429f591bb87a9302aabcd32b71980dde951a968cbdac03b1b13011aa40b631`. Verified manifest/package: `nl.maratus.naghsh`, version 0.1.0 (1), minimum API 26, target API 36, portrait, debuggable, ARM64 only. The previous Phase 3 APK is retained as `Builds/Android/Naghsh-phase3-development.apk`.

No device was attached during final verification (`adb devices -l` empty). Phase 4A physical touch, active-physics/timer reset, background/resume, and sustained device performance therefore remain **unverified**. Previous Phase 3 manual fixture success does not validate these new physics fixtures. Editor/native-solver and virtual-pointer coverage passed as recorded above.

Open Gameplay and use Next DEV Level eight times to reach index 8 (Gravity and Collision); the next two fixtures are Pressure Plate and Domino Chain. Reset recreates physics state and the local native scene.

## File inventory

New Core files: Engine/Physics/PhysicsDefinitions.cs, PhysicsBodyState.cs, PhysicsContacts.cs, PhysicsSystem.cs, PhysicsActionMap.cs; Engine/Events/PhysicsEvents.cs; Engine/Validation/PhysicsValidator.cs. Extended LevelDefinition/LevelState/GameSession, InteractionSystem, typed event kinds, and the existing rule definitions/queries/engine/validation.

New Content files: AuthoredPhysics.cs and PhysicalMaterialAsset.cs; extended LevelAsset/AuthoredEntity and AuthoredRules with optional physics fields. New Presentation files: Physics/PuzzlePhysicsAdapter.cs and PhysicsColliderGizmo.cs; extended GameplayController/EntityView for physics catalog, ownership, stepping/rendering, and diagnostics. New Editor file: PhysicsFixtures.cs; FoundationTools.Setup creates missing physics fixtures. New tests: PhysicsDomainTests.cs, PhysicsFoundationTests.cs, PhysicsFixtureTests.cs. All existing test files/assembly definitions remain unchanged.

Added three physics level assets, six material assets, four placeholder prefabs, one generated circle sprite PNG and Unity metadata, plus the appended physics scene references. Added PHYSICS_SYSTEM.md; updated README, ARCHITECTURE, ROADMAP, PUZZLE_AUTHORING, RULE_ENGINE, INTERACTION_SYSTEM, and VERIFICATION. XML/preservation evidence is included; APKs/logs remain Git ignored.

## Known limitations and next steps

Collision-aware dragging supports one enabled solid collider per draggable body; body-axis constraints require aligned drag axes. Manual physical rotation supports centered-circle/trigger-only geometry, not solid box/polygon angular sweeps. Physical casts clamp at blockers, do not push via a joint or throw, and blocked cancellation cannot teleport back to an occupied origin. Force/impulse rules provide explicit launches. Non-circular snap configurations require compatible frozen rotation.

Trigger events are exact-shape overlap samples at fixed steps, so very fast travel across a thin trigger between steps may be missed. Touching conditions use native contact-offset proximity while collision events use native solver manifolds; these are deliberately distinct from Phase 2 AABB queries. Static-static solver contacts are not emitted. Native physics is not claimed cross-platform deterministic. Shape/buffer/body/contact limits are explicit, and overflow faults require Reset. Inspector content is not a save-game schema; no persistence or final answer submission was added.

The pressure plate is a configured mass plus overlap check (including a held qualifying object), not a load cell. Physical material names do not imply buoyancy, heat, flammability, magnetism, or reactions. Wind fields, magnetism, water/buoyancy, optics, fire/temperature, thermal phase changes, ropes/destruction, backend/ads/billing, final artwork and production puzzles remain outside scope. Phase 4B has not started.

---

# Phase 3 implementation and verification — 2026-11-30

## Inspection and preservation

Read the existing sources and README, ARCHITECTURE, ROADMAP, VERIFICATION, and INTERACTION_SYSTEM. Kept Unity 6000.6.11f1, URP 2D 17.6.0, Input System 1.20.1, six assembly boundaries, current Android configuration, and all five existing fixtures. Git already contained the uncommitted Phase 1/2 foundation, modified build/player/tutorial settings, and Android build profile; these were preserved. No branch/commit operation was performed. Pre-change hashes cover every original test and fixture asset/metadata file.

## Implementation

Added immutable rule/trigger/condition/action/variable/sequence/limit definitions and isolated runtime counters/state; indexed FIFO rule execution with guarded processing boundaries; current-state conditions; ordered commands; strict typed variables; bounded sequence trackers; injected-clock gameplay timers; generation/status protection; failure diagnostics and queue/execution safeguards. No transactional rollback is claimed. Diagnostics/presentation events cannot trigger rules. Existing interaction commands remain the pose/state source of truth; visibility/lock/input controls emit changed-only typed events.

Added standard Inspector DTOs, a validated index-based condition tree representation, validation/summary button, and three data-only fixtures appended to the same scene: indices 5 Assembly and Reveal, 6 Sequence Lock, 7 Chain Reaction. Sound actions emit presentation requests; no sound clips are bundled. Symbol reveal never completes a level. Rendering remains placeholder UI. Conditional development-build logs identify rule executions, symbol discovery, timer expiration, and pause boundaries for device evidence.

## Tests and compilation

- **111/111 Edit Mode tests passed**, including all 61 original cases and 50 new rule/serialization/workload cases.
- **16/16 Play Mode tests passed**, including all nine original cases and seven new rule-fixture cases.
- **127 total passed; all original 70 tests retained unchanged.** No failures/skips in final runs.
- New tests cover typed filters, priority/tie order, current-state AND/OR/NOT and pose conditions, variable types/tolerance, sequences, policies/cooldowns, ordered effects and queued secondary events, failures without rollback, cycle/queue limits, timers/cancellation/pause, generation/reset/isolation, strict authoring validation, save/reimport persistence, deterministic discrete sequences, complete assembly through rendered pointer routing, sequence lock, delayed chain, reset/transition while work is active, presentation synchronization, and all eight fixtures.
- Final compilation/build outcome: Editor and Android player compilation succeeded; final development APK succeeded with **zero build errors**, and no NAGHSH C# warnings/errors were found in final logs..

Tests run with the installed Unity Editor against the isolated copy `/tmp/naghsh-phase1-verify`, leaving the user's Editor open. Synthetic-device Play Mode tests use deterministic Input System updates and restore global test settings. No old test was edited to accommodate the new engine. XML evidence is `Docs/TestResults/Phase3-EditMode.xml` and `Phase3-PlayMode.xml`; prior phase XML is retained. Logs are in Git-ignored `Logs/NaghshPhase3`.

## Representative rule workloads

Measured in the headless Unity Editor/Mono process on this Mac, using the actual RuleEngine, a changed integer action per rule, explicit event boundaries, and no hardware/rendering workload:

| Rules matching EntityTapped | Input events | Rule executions | Measured elapsed |
| --- | --- | --- | --- |
| 10 | 1,000 | 10,000 | 8.835 ms |
| 100 | 1,000 | 100,000 | 63.637 ms |

Equivalent unrelated EntityMoved workloads caused **zero additional candidate evaluations**, verified by the engine counter. These are single-run CPU measurements, not a benchmark guarantee or device FPS result. Mono's per-thread allocation counter returned zero despite known event allocations, so allocation measurements are marked unavailable; no zero-allocation claim is made. Indexing avoids unrelated rule evaluation, conditions run only on matching events, timers use a bounded scheduler, symbol text updates only when needed, and snap lookup no longer allocates LINQ sorting/filtering chains each frame.

## Android build and physical-device evidence

Final APK: `Builds/Android/Naghsh-development.apk` (59,222,348 bytes, 56.5 MiB), built using the shipped FoundationTools.BuildAndroidWithUnityTools command. SHA-256: `7c9d8f1ffeb37cc337ef38b3f534d2b30d6258e411cb2972626cde2e6bc32796`. Prior APKs are preserved as Naghsh-phase1-development.apk and Naghsh-phase2-development.apk. Original External Tools paths were restored by the build wrapper.

APK inspection confirms `nl.maratus.naghsh`, version 0.1.0/code 1, minimum API 26, automatic target resolved to 36, portrait orientation, debuggable development output, and ARM64/IL2CPP native libraries. Package manifests/lockfiles and renderer settings remain unchanged. Unity/Gradle generated-tool warnings did not prevent the successful build.

An authorized **Xiaomi Mi Note 10, Android API 30, 1080×2340** was available. The APK installed with `adb install -r -t` (preserving app data), launched successfully, and rendered the portrait/safe-area layout. Android rejected automated taps with an INJECT_EVENTS permission error; no device security setting was changed. The user chose manual testing and confirmed **all three new fixtures worked**.

App-owned development logs independently corroborate A reveal/assembly rule once per attempt in generations 11 and 12, B reveal/sequence lock in generation 14, and ordered switch→relay→timer→receiver→C chains in generations 16 and 17. Relay-start to timer-elapsed intervals were approximately **1.006 s and 1.007 s** for the one-gameplay-second timer. No failed-rule or relevant NAGHSH runtime exception lines were found in the captured app log. A screenshot shows the completed C clue and symbol display synchronized with state.

Evidence: `Docs/DeviceEvidence/Phase3-device-launch.png`, `Phase3-chain-complete.png`, `Phase3-rule-events.txt`, and `Phase3-device-report.json`. Full app log is retained locally under Logs/NaghshPhase3/Device. These are manual-device results corroborated by logs, not automated injected-touch claims.

**Still unverified physically:** reset specifically during an active timer, background/resume timer timing, broader devices/resolutions, quantitative touch/drag accuracy, and sustained frame rate/thermal performance. Their reset/pause/generation logic is covered by automated tests; no 60 FPS device claim is made.

## File inventory

New Core files: Rules/RuleDefinitions.cs, RuleRuntimeState.cs, RuleQueries.cs, RuleScheduler.cs, RuleEngine.cs; Events/RuleEvents.cs; Validation/RuleValidator.cs. Extended GameSession, LevelDefinition, LevelState, PuzzleEvent, LevelValidator, and existing InteractionSystem with reusable control commands and allocation-free snap lookup.

New Content file: AuthoredRules.cs; extended LevelAsset/AuthoredEntity with inline rules, typed variables, sequences, timers, limits, and initial input-enabled state. New Editor files: RuleFixtures.cs and LevelAssetInspector.cs; FoundationTools.Setup creates missing rule fixtures. New tests: RuleEngineTests.cs, RuleSerializationTests.cs, RuleFixtureTests.cs. Updated GameplayController, EntityView, and PuzzlePointerInput for rule pumping, gameplay clock/pause, feedback, symbols, and input-enabled state. Added three rule assets and metadata, appended their references to Gameplay.unity. Six asmdefs and original tests/fixtures remain intact. Updated README, ARCHITECTURE, ROADMAP, INTERACTION_SYSTEM, VERIFICATION; added RULE_ENGINE and PUZZLE_AUTHORING documentation, XML, and device evidence.

## Limits and next steps

Finite whitelisted conditions/actions/events; no runtime scripting, expression language, reflection invocation, or downloaded code. Sequence history is bounded progress, and condition trees/queues/actions/content have explicit limits. Static cycle warnings are conservative direct-self warnings; multi-rule cycles are guarded at runtime. Processing-limit faults stop the level rule engine until Reset. Event observers must not throw; no subscriber exception sandbox exists. Inspector condition indices must be maintained when reordering. Float arithmetic uses tolerances, not bitwise cross-platform simulation determinism. Phase 2 AABB overlap and UI entity restrictions remain.

Environmental types require compiled event/query/command extensions through the documented ownership seams. No water/fire/wind/body/light/temperature simulation, answer-entry UI, hint economy, final art, backend, ads, billing, analytics, or remote delivery was added. Next work is a separately scoped Phase 4 Physics & Environment Foundation; it has not started.

---

# Phase 2 implementation and verification — 2026-11-30

## Inspection and preservation

Reviewed README, architecture/roadmap/Phase 1 verification, all existing domain/content/presentation/editor/test sources, scene authoring, and the six assembly definitions. Unity remains 6000.6.11f1, URP 2D 17.6.0, Input System 1.20.1. No package upgrades, renderer changes, or new assemblies. The working tree already contained the entire uncommitted Phase 1 foundation, modified player/build/tutorial settings, and an untracked Android profile; those changes were preserved. No commits or branch changes were made.

## Delivered architecture and fixtures

- Added immutable capability, movement-bound, and snap-target definitions; extended entity/level definitions with optional backward-compatible fields under schema 1.
- Added a level-scoped pure C# InteractionSystem, pointer classification/capture, movement/rotation/toggle/snap/unsnap commands, cancellation/rollback, AABB overlap queries, and typed event payloads.
- Extended EntityState with rotation, logical state, lock, and snap membership. Occupancy is derived from membership. GameSession constructs/disposes the service on load/reset/unload and cancels on completion.
- Added PuzzlePointerInput and EntityView to the existing Presentation assembly. EventSystem/uGUI raycasts handle HUD barriers, topmost eligibility, and capture; live eligibility checks cover the frame before graphic flags refresh. Root anchors/pivots/scales are normalized to the domain pose model.
- Added authored capability/target DTOs to Content and InteractionFixtures editor tooling. The shared scene retains the original two fixtures followed by Assembly, Rotation, and Playground. All fixture behaviors are authored data, with no fixture-specific runtime scripts.
- Migrated the original technical fixture assets to content revision 2 with explicit initial sizes/rotations matching their prefab poses, preserving the original diamond orientation. Stable IDs, positions, counts, and original tests remain unchanged.

## Automated verification

- **Edit Mode: 61/61 passed**, including all 13 original Phase 1 tests and 48 interaction cases; zero failures/skips.
- **Play Mode: 9/9 passed**, including the unchanged original Phase 1 lifecycle test and eight virtual-device/UI interaction tests; zero failures/skips.
- **Editor and Android player compilation succeeded**, with no NAGHSH C# warnings or errors in the final runs.
- XML evidence: `Docs/TestResults/Phase2-EditMode.xml` and `Phase2-PlayMode.xml`. Original Phase 1 XML remains intact. Logs: `Logs/NaghshPhase2` (Git ignored).

Tests run using the installed Unity executable in the existing isolated verification project `/tmp/naghsh-phase1-verify`, leaving the user's open Editor uninterrupted. Delivered scripts/assets/metadata are compared against the verified copy before delivery.

Play Mode uses real InputSystemUIInputModule/GraphicRaycaster routing with synthetic MouseState/TouchState events. The test harness temporarily uses manual Input System updates and routes devices to the Game view, so headless focus does not discard synthetic events; all settings are restored in teardown. The HUD test waits for the new Graphic to register with the canvas before checking its raycast barrier. No gameplay handlers are directly substituted for device events.

Coverage: tap/drag thresholds and exclusivity; one-pointer capture/offset; movement axes/bounds; normalized angles and circular deltas; release angle snapping and constraints; snap distance/rotation tolerances; exclusive/nonexclusive occupancy; locks and initial snap state; toggle transitions; overlap ratios/transitions/rotation; typed payloads; cancel/reset/old-service disposal; invalid definitions and conflicts; authored snapshot independence; actual mouse/touch routing; live topmost eligibility; foreground HUD blocking; rendered entity state synchronization; focus/pause/reset/transition cancellation; all five shared-scene fixtures; unchanged Phase 1 lifecycle regression.

## Android and device verification

**Final development APK: Succeeded, zero build errors.** Built through the shipped `FoundationTools.BuildAndroidWithUnityTools` command after the final input fixes and original-pose migration. Output: `Builds/Android/Naghsh-development.apk`, 59,222,348 bytes (56.5 MiB).

APK inspection with the installed aapt/unzip confirms package `nl.maratus.naghsh`, version 0.1.0/code 1, minSdk 26, targetSdk/compileSdk 36, portrait orientation, debuggable=true, and exclusively arm64-v8a native libraries including libil2cpp.so. SHA-256: `e50f935a8890621b9574ca7116b2b9289bd8206948e0bfdec3ec04813e1b3f40`.

Unity's generated Gradle project reports template deprecation/SDK metadata warnings; these did not prevent the successful APK build. No NAGHSH compiler warning or error was reported.

Unity's bundled SDK/NDK/JDK are selected only for the build, with original tool-path preferences restored in finally. Project identity/version, portrait orientation, API minimum/automatic target, Input System, IL2CPP, ARM64, and runtime 60 FPS target remain unchanged. The original Phase 1 APK is retained separately as `Builds/Android/Naghsh-phase1-development.apk` before the new build replaces the usual development output.

`adb devices -l` returned an empty device list. No authorized physical device was available; APK installation, real touch accuracy/rotation, physical safe areas, pause/resume on Android, resolution coverage, and sustained frame pacing remain **unverified**. Synthetic mouse/touch tests verify routing and lifecycle, not hardware/GPU performance or final appearance.

## Files added or changed

New runtime/source files: Engine/Interactions/InteractionDefinitions.cs, InteractionMath.cs, InteractionSystem.cs; Engine/Validation/InteractionValidator.cs; Engine/Events/InteractionEvents.cs; Infrastructure/Content/AuthoredInteractions.cs; Presentation/Gameplay/EntityView.cs and PuzzlePointerInput.cs; Editor/InteractionFixtures.cs; Tests/EditMode/InteractionTests.cs; Tests/PlayMode/PointerInteractionTests.cs.

Extended existing LevelDefinition, LevelState, PuzzleEvent, LevelValidator, GameSession, LevelAsset, GameplayController, FoundationTools, and the PlayModeTests assembly's Input System reference. Original SessionTests.cs and GameplayLifecycleTests.cs were not edited or weakened. Added three fixture level assets and InteractionPiece.prefab, appended them to Gameplay.unity, and explicitly preserved the original fixtures' initial prefab poses. Updated README, ARCHITECTURE, ROADMAP, VERIFICATION; added INTERACTION_SYSTEM.md and Phase2 test XML evidence. Unity metadata is included. Package manifests/lockfiles and the render pipeline are unchanged.

## Known limits and next steps

One active gameplay pointer; UI Graphic entities; center-based movement bounds; non-wrapping angular constraint arcs; rotated AABB overlap, not precise shape/pixel overlap; O(n²) overlap pair evaluation; no persistence. Phase 1's public position/visibility setters remain compatible but require RefreshEntities/EvaluateOverlaps after direct writes; new code should use commands. Subscribers must not throw or issue nested mutations during synchronous dispatch. Phase 3 should queue rule commands outside event dispatch.

Next: verify the APK on physical portrait Android devices, review interaction feel/tolerances, then separately design declarative ECA rules. No full rule engine, production puzzle logic, answer UI, hint economy, final art, platformer mechanics, remote delivery, backend, advertising, billing, or analytics were added. Phase 3 has not started.

---

# Phase 1 inspection and verification — 2026-11-30

## Existing project

- Unity 6000.6.11f1, revision 34837772f4f8. No Unity upgrade or package changes.
- URP 17.6.0, with the existing UniversalRP asset and Renderer2D used by quality settings. The default GraphicsSettings pipeline reference is empty; per-quality URP overrides are preserved.
- Input System 1.20.1 is installed and active (`activeInputHandler = 1`). Existing InputSystem_Actions and build-settings action references are retained. No legacy input calls were introduced.
- Test Framework 1.8.0 and uGUI 2.6.0 are installed. Other direct packages include 2D Animation 16.0.1, Aseprite 6.0.0, PSD Importer 15.0.1, SpriteShape 16.0.0, Tilemap Extras 9.0.1, 2D Tooling 4.0.1, Timeline 6.6.0, Visual Scripting 1.9.13, IDE integrations, Collaborate, and the template's tutorial framework. The complete unchanged inventory is in `Packages/manifest.json` and `Packages/packages-lock.json`.
- Existing content consisted of SampleScene, URP settings/template scenes, input actions, and Unity's welcome/tutorial assets. These remain intact.
- Android Build Support, bundled SDK, NDK, OpenJDK, and Gradle are installed for this Editor version. The machine's preexisting External Tools preference selects an older external SDK at `/Users/busnet/Library/Android/sdk`; NDK and JDK already use Unity's bundled paths.
- Git repository exists. Before implementation, ProjectSettings.asset and the tutorial framework settings had uncommitted changes, and an Android build profile was untracked. These were preserved. No commit or branch operation was performed.

## Android configuration

| Setting | Result |
| --- | --- |
| Company / product | Maratus / Naghsh |
| Android identifier | nl.maratus.naghsh |
| Version / version code | 0.1.0 / 1 |
| Orientation | Portrait |
| Minimum API | 26 |
| Target API | Automatic; installed stable API 36 selected in generated Gradle configuration |
| Backend / architecture | IL2CPP / ARM64 |
| Input | New Unity Input System |
| Frame rate | Application.targetFrameRate = 60 in gameplay startup |

Configuration uses Unity Editor APIs, with a checked serialized setting for activeInputHandler because no public PlayerSettings setter is available. The frame-rate request is a target, not measured device performance. No external tool installation or permanent tool-path replacement is required by the project.

## Verification method

The existing Unity Editor remained open. Compilation, asset/scene generation, and tests ran using the installed Unity executable against an isolated copy at `/tmp/naghsh-phase1-verify`. Generated assets and their metadata were brought back into the original checkout. The temporary verification helper is excluded from delivery.

- **Edit Mode: 13/13 passed**, zero failures/skips. Covers initialization, independent state, reset, missing/duplicate IDs, missing asset references, invalid answers, unknown symbols, immutable input copying, completion deduplication (including reentrant completion), and switching/unloading.
- **Play Mode: 1/1 passed**, zero failures/skips. Loads the actual scene, exercises the Reset and Next DEV Level button wiring, verifies entity counts and state isolation across switching, and checks session disposal on scene unload. The final run uses the installed version's recommended FindAnyObjectByType API.
- **Compilation verified** by Unity's actual Editor and Android player compilation. No NAGHSH C# warnings or errors remain in the final compile run.
- **Android development APK succeeded**, with zero build errors, using Unity's bundled SDK/NDK/JDK. The output is `Builds/Android/Naghsh-development.apk` (approximately 40 MiB). APK inspection confirms `nl.maratus.naghsh`, version 0.1.0/code 1, minimum SDK 26, target SDK 36, and only arm64-v8a native libraries including libil2cpp.so.
- The initial attempt with the machine's preexisting external SDK failed during SDK updating because its tools were too old. Retrying with the bundled tools succeeded. The shipped build menu temporarily selects those tools and restores previous path preferences afterward. Unity/Gradle still emits tool-generated SDK XML and Gradle option deprecation warnings; these are not C# compilation errors.
- No APK installation or physical-device run was performed. Rendered appearance, touch, notch layouts, and sustained performance are not verified by headless testing.

Test XML is included as source evidence under `Docs/TestResults`. Detailed local logs are copied to `Logs/NaghshPhase1` (ignored by Git). The first Play Mode attempt caught unloaded asset references during scene generation; the generator now reacquires assets after opening a scene, and the final scene/test passes.

## Changed files

Added the `Assets/Naghsh` tree, containing:

- Core: LevelDefinition (including EntityDefinition, SymbolDefinition, AnswerDefinition), LevelState/EntityState, GameSession, PuzzleEvent, and LevelValidator.
- Content adapter: LevelAsset, AuthoredEntity, and AuthoredSymbol.
- Presentation: GameplayController and SafeAreaRoot.
- Editor: FoundationTools for configuration, missing-fixture creation, scene generation, and development APK builds.
- Six meaningful assembly definitions: Core, Content, Presentation, Editor, EditModeTests, PlayModeTests.
- Two level assets (`dev-shapes-01`, `dev-shapes-02`), Square and Diamond UI prefabs, Gameplay scene, and Unity metadata.
- SessionTests and GameplayLifecycleTests, plus reserved folders retained with `.gitkeep` files.

Added README.md, Docs/ARCHITECTURE.md, Docs/ROADMAP.md, and this report. Test XML evidence is stored under Docs/TestResults. Modified ProjectSettings/ProjectSettings.asset for identity/version/orientation and Android identifier, preserving preexisting cloud/project values; modified EditorBuildSettings.asset to prepend the development scene while retaining SampleScene and input actions. Unity also added the existing global InputSystem_Actions asset to preloadedAssets during the verified build. Other requested Android settings were already at the desired values and are reasserted by the configuration tool.

## Known limitations and next steps

The scene uses placeholder Latin text and UI shapes. Hint/Submit are disabled; there is no symbol selection, answer evaluator, reveal interaction, progression, save system, or rule execution. Hint/rule references are reserved and rejected when nonempty. Entity prefabs must use RectTransform and Graphic. Level-ID uniqueness across a future catalog is an authoring convention. Subscriber handlers are synchronous and expected not to throw or initiate nested level switches.

Physical-device touch, notches, Persian typography/RTL, GPU rendering, and sustained frame pacing require manual device checks. Headless Play Mode verifies lifecycle/UI wiring rather than rendered appearance. No production or release build claim is made.

Recommended next work is to verify the development scene on portrait Android devices, then separately approve Phase 2's declarative interactions and answer-entry design. No Phase 2 features have been implemented.
