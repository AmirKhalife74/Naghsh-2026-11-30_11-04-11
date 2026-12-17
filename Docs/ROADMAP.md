# Roadmap

## Delivered

- Phase 1: immutable authored definitions, isolated runtime state, lifecycle, reusable portrait scene, assembly boundaries, original fixtures/tests, Android tools.
- Phase 2: data-driven tap/drag/rotation/snap/toggle/overlap, pointer capture/cancellation, domain commands/events, and five fixtures.
- Phase 3: guarded FIFO ECA rules, typed variables, logical/sequence conditions, ordered actions, policies/cooldowns, injected-clock timers, diagnostics/limits, Inspector authoring, and eight fixtures.
- **Phase 4A: Physics Foundation** — opt-in Unity 2D bodies/colliders, six physical material presets, local gravity/forces, explicit native/held/domain ownership, collision-swept dragging with restrictions, native contact/trigger events and queries, rule integration, lifecycle, and three additional fixtures (eleven total). See PHYSICS_SYSTEM.md and VERIFICATION.md.
- **Phase 4B: Force Fields** — delivered authored wind/directional/radial/magnetic fields, bounded pair interactions, material/body responses, guarded rules, ownership/lifecycle, four fixtures and verification. See FORCE_FIELDS.md.
- **Phase 4C: Optics** — delivered pure bounded optical geometry/reflections, linear RGB/filter materials, light receivers, mixed shadow samples, guarded rules, committed Canvas visuals, five fixtures and verification. See OPTICS_SYSTEM.md.

- **Phase 4D: Liquids** — delivered volume-based containers, finite/infinite sources, drains, snapshot transfers, valves/overflow, audited accounting, capped native buoyancy, rules, Canvas visuals and five fixtures. See LIQUID_SYSTEM.md.

- **Production Chapter 01: Echoes of Persia** — five handcrafted playable puzzles (fish shadow, broken tile, wind-swept inscription, Orosi window, cistern), shared production interface, answer entry and validation, three authored hints per level, local progression, original chapter artwork, production tests and Android development APK. See PRODUCTION_CHAPTER_01.md and ART_DIRECTION.md.

## Planned, not implemented

- **Phase 4E: Thermal and Fire** — temperature, ignition/extinguishing, material reactions, and conservation/performance decisions.
- **Phase 4F: Environment Integration** — cross-system event/condition/action behavior, lifecycle, authoring, performance budgets, and original puzzle validation.

Later work: final answer submission, hints, offline progression/save migration, catalog validation, Persian typography/RTL, accessibility, precise non-physics overlap shapes, production artwork and handcrafted puzzles. Versioned JSON data/migration should precede remote assets; never load downloaded executable code.

Production Chapter 01 is the current stopping point. Phase 4E thermal/fire, final production art, audio, localization/RTL, cloud saves, backend, advertising and billing remain deferred.
