# Environmental force fields — Phase 4B

Environmental fields use the existing local Unity 2D physics scene and command port. Core calculates gameplay forces; it does not integrate trajectories or write UI transforms. Definitions are immutable snapshots; each GameSession owns fresh ForceFieldSystem state. The six assemblies, native solver, units (100 puzzle units/metre), and Phase 4A ownership restrictions remain in place.

## Definitions and authoring

LevelAsset has Force Fields and Maximum Environmental Force (default 100 N). Each AuthoredForceField snapshots into ForceFieldDefinition: unique Id, initial Enabled, Kind, Region, Position, Direction, Strength, Range, Size, optional Owner Id, entity/category/material filters, Falloff, Maximum Force, optional gust amplitude/period, and magnetic Pole. Author through the standard Inspector and run Validate Level and Print Rule Summaries. No scripting or custom visual editor is needed.

Kinds are Wind, Directional, RadialAttraction, RadialRepulsion, and Magnetic. Regions are Circle and Rectangle. Circle Range is radius in puzzle units. Rectangle Size is full width/height; unowned rectangles are axis-aligned. Membership uses the authoritative **body centre**, not collider intersection or containment. Geometry/membership does not require the body to be force-eligible. This makes held/static bodies queryable while their ownership prevents force application.

Empty filters accept all physical entities. Nonempty lists restrict by entity ID, category, and material ID; the three filter groups combine with AND, entries within a group with OR. Hidden targets are excluded. The owning entity is excluded from its own explicit field. Material filters are gameplay tags, independent of collider friction overrides.

Owner-relative positions/directions rotate and translate with authoritative EntityState, never with canvas or interpolated views. Hidden owners deactivate their fields geometrically without changing the configured Enabled value. Input-disabled, locked, frozen, or snapped owners remain sources: those states govern input/body motion, not field power. DisableField explicitly switches a source off. Disabling an owner's collider does not disable its field. Unload removes the complete service; individual entity removal is not implemented.

For rectangular fields, SetFieldRange is unsupported: edit Size in authored data. SetFieldPosition is supported only for unowned fields; move an owner through existing interactions/commands to move an attached field. Runtime movement of a static owner retains Phase 4A's restrictions.

## Force calculation and units

Direction vectors normalize before use. Strength and force caps are Newtons. Ordinary force/mass relationships in Unity produce different accelerations for different masses. Wind multiplies strength by the body's Wind Response (default 1); Directional does not. Neither models aerodynamic area, drag, turbulence, or fluids.

Radial fields normalize the vector toward/away from the centre. At coincident centres, radial/pair force is zero; it never divides by zero. Magnetic fields use radial direction modified by the configured pole and target response. For circular fields, normalized distance `t = distance / radius`; rectangles use the maximum normalized local-axis distance to their half extents. Outside the region, force is zero.

| Falloff | Multiplier inside region |
| --- | --- |
| Constant | 1 |
| Linear | 1 − t |
| InverseSquare | min(1, 0.01 / max(0.01, t²)) |

Inverse-square is a clamped gameplay curve with a plateau inside 10% of the range, not a physical electromagnetic law. Circular range boundaries are inclusive; linear falloff becomes zero there.

Wind gust multiplier is `1 + amplitude × sin(2π × committedSimulationTime / period)`. Amplitude is in [0,1]; period [0.05,3600] seconds. Phase starts at zero, advances only after committed native steps, pauses with gameplay, and resets with the session. No wall-clock time or random generator drives it.

Each explicit field contribution is capped by Maximum Force. Automatic magnetic pairs cap their individual contribution by Maximum Environmental Force. Contributions accumulate as double-precision vectors in authored field/body order. Frozen axes are projected to zero; the final vector is capped once by the level Maximum Environmental Force. One nonzero ApplyForce command per eligible body reaches the existing native adapter per step. Gravity and explicit rule forces retain their existing semantics and are **outside** the environmental cap. No environmental torque or throw impulse is applied.

## Magnetic responses

PhysicalMaterialDefinition/asset adds optional magnetic data; old serialized assets retain nonmagnetic defaults. PhysicsBodyDefinition can override the material response. The six presets keep their original mass/friction/restitution. Iron defaults to Attractable; wood, stone, glass, rubber, and ice remain None. Metallic naming alone never determines magnetism.

A response has Polarity (None, Attractable, North, South), Strength [0,100], Range [1,100000] puzzle units, and Allow Polarity Change. A body override replaces the entire material response. Null override uses the material.

| Pair | Behaviour |
| --- | --- |
| None with anything | No interaction |
| Attractable + Attractable | No interaction |
| Attractable + either pole | Attraction |
| North + South | Attraction |
| North + North / South + South | Repulsion |

Automatic pairs are evaluated once with `i < j`; each eligible endpoint receives equal/opposite contributions before per-body total caps/constraints. Strength is the product of response strengths, using clamped inverse-square and the smaller authored range. Both bodies must be in that mutual range. Kinematic/static/held/locked magnets may act as sources, but receive no environmental force; their eligible partners still respond. This permits a player-held magnet to guide a dynamic key. Hidden bodies neither source nor receive magnetic forces.

Explicit Magnetic fields use field Strength × target magnetic Strength and field Pole; they are externally powered sources with no reaction body. They coexist with automatic pairs and other fields. If an owner also has a pole, its automatic pair and explicit field are separate authored contributions; use filters/configuration deliberately. No magnetic torque, field-line simulation, or scientific electromagnetism is implemented.

## Simulation, ownership, and event order

1. Pointer input and validated commands use existing ownership/casts. At LateUpdate the queued Rule Engine processes input/timer work.
2. Before each fixed step, synchronize native modes and apply existing local gravity.
3. Resolve current owner transforms/configuration; accumulate explicit fields and unordered magnetic pairs. Apply one capped environmental force per eligible body.
4. Simulate the existing local Unity 2D scene.
5. Validate and commit every native body snapshot. Commit environmental membership and advance gust phase by the authored timestep.
6. Commit the native contact set; publish changed poses/contact events, then environmental membership transitions. No rules execute recursively inside those publications.
7. Advance the shared gameplay clock, evaluate existing Phase 2 overlap, and pump the guarded FIFO rules. A field command changes configuration immediately for subsequent conditions; its physical effect and membership transitions occur at the next fixed step.
8. Render entities and optional field indicators from current state. Visuals never apply forces or decide success.

A force recipient must be visible, effectively Dynamic, unheld, unfrozen, unlocked and unsnapped. Static/kinematic bodies never receive environmental forces. Existing snapping, solid casts, drag/rotation restrictions, zero-velocity release, and physics commands remain authoritative. After release, environmental behaviour resumes at the next eligible step. An input-disabled dynamic body can still move physically.

Pause stops steps and gust phase; resume uses existing accumulator clearing/first-delta suppression. Completion stops evaluation/publication. Reset disposes the previous service and native world, restores field enabled/position/direction/strength/range, poles, gust phase, body state, membership, queued rules/timers and counters from the loaded snapshot. Unload discards state without synthetic exit events. Session generations reject stale publications. Native faults stop environmental work alongside physics until Reset. Native physics is not claimed cross-platform deterministic.

## Events and declarative rules

ForceFieldEvent contains FieldId and, for membership events, EntityId. ForceFieldEnabled, ForceFieldDisabled and ForceFieldChanged publish only on actual configuration changes. MagneticPolarityChangedEvent contains EntityId, Previous and Polarity. Membership transitions are EntityEnteredForceField/EntityExitedForceField and canonical MagneticRangeEntered/MagneticRangeExited (EntityId/OtherEntityId).

Initial members emit Enter at the first committed step. Repeated unchanged membership emits nothing. Disabling a field or hiding a target/owner emits exits at the next committed membership boundary, after the immediate configuration event. Polarity changes may create/remove magnetic-range membership at the next step. Range membership is geometric/response eligibility, independent of whether an endpoint can currently receive force. No per-force/per-step events are generated. Reset begins fresh initial membership; teardown emits no exits.

Triggers have an optional Field Id filter for field events, Entity Id for membership/polarity/range events, and Other Entity Id for magnetic range pairs. Existing priority, policies, cooldowns, FIFO safeguards, generation protection and partial-failure semantics are unchanged.

| Conditions | Parameters |
| --- | --- |
| FieldEnabled | Reference Id, Boolean |
| EntityInsideField | Reference Id=field, Entity Id, Boolean |
| FieldStrength | Reference Id, Number/Comparison/Tolerance |
| FieldDirection | Reference Id, Position X/Y=desired vector, Tolerance in degrees |
| HasMagneticResponse | Entity Id, Boolean |
| MagneticPolarity | Entity Id, State Name=None/Attractable/North/South |
| MagneticDistance | two physical magnetic Entity Ids, Number/Comparison/Tolerance in puzzle units |

Direction conditions compare current world directions with circular angular tolerance. Disabled fields retain their configured direction. Membership queries inspect current authoritative transforms/configuration, while membership event history commits at fixed boundaries.

| Actions | Parameters |
| --- | --- |
| EnableField / DisableField | Reference Id=field |
| SetFieldStrength | Reference Id, Physics Value in N |
| SetFieldDirection | Reference Id, Position X/Y vector; Wind/Directional only |
| SetFieldRange | Reference Id, Physics Value radius; Circle only |
| SetFieldPosition | Reference Id, Position X/Y; unowned field only |
| SetMagneticPolarity | Entity Id, Text=None/Attractable/North/South; requires authored permission |

Invalid references/types/numbers/ownership combinations reject the level before replacement. Runtime commands also validate; failure stops the rule's remaining actions and retains earlier effects, as in Phase 3. Environmental change cycles use the existing bounded queue/execution safeguards. At large field/body counts, size authored queue limits for initial membership bursts.

Example: EntityTapped(switch) → EnableField(wind). TriggerEntered(light, relay) → EnableField(magnetic), DisableField(wind), LockEntity(light). TriggerEntered(goal, key), conditioned on PhysicsInsideTrigger(key, goal) → LockEntity(key), RevealSymbol(J). All are Inspector data in dev-fields-chain.

## Fixtures and presentation

Indices 0–10 remain unchanged. Environmental Levels appends indices 11–14. DevelopmentLevelCount=8, PhysicsLevelCount=3, and TotalDevelopmentLevelCount=11 preserve their regression-tested historical contracts. EnvironmentalLevelCount=4 and AllDevelopmentLevelCount=15 describe the full catalog; LoadLevel and Next DEV Level use the full count.

- 11 Wind and Weight: tap switch; equal force accelerates 0.5 kg and 4 kg bodies differently; light target reveals G.
- 12 Magnetic Key: drag the kinematic magnet horizontally above the enclosure toward the right; the iron key follows within its constrained horizontal corridor and reveals H. Wood remains unaffected.
- 13 Magnetic Polarity: opposite poles initially attract; tap switch to change the permitted pole to North, repel toward the left goal, and reveal I.
- 14 Environmental Chain: tap switch; wind moves the light body to a broad relay, enabling a magnetic field that moves the key to reveal J.

No fixture-specific runtime scripts exist. Goal/relay sizes and speeds are broad enough for fixed-step trigger sampling. Existing fast-body/thin-trigger limitations still apply.

One reusable UI graphic per explicit field draws its boundary and direction/radial indicator; arrow length increases with strength and saturates for readability. Active wind/directional indicators are blue, magnetic fields pink, disabled fields grey. A single overlay shows at most 32 magnetic pair links: blue attraction, red repulsion. These graphics are noninteractive and independent of solver results. Scene-view runtime gizmos expose field bounds/direction. Final art, wind particles, shaders and magnetic torque are deferred.

## Limits and evidence

Maximum 32 fields and 128 physical bodies. Direct field work is bounded by 4096 field/body candidates; automatic magnetism by 8128 unordered pair candidates. Noninteracting responses skip force calculation. This bounded level-local pass avoids scene searches and unbounded pair work; it is not a spatial-grid accelerator. Numerical caps, centre-zero handling and reused accumulators/membership arrays prevent singularities and recurring container allocation. Typed events allocate only on changes. Physics commands/poses retain existing event allocations. Visualization mesh rebuilding can allocate in Unity and is outside the headless CPU measurements.

See [VERIFICATION.md](VERIFICATION.md) for final tests, mean/worst workload timings, Android build, device evidence and limitations. Headless measurements include representative magnetic pairs but do not establish sustained mobile frame rate. Fluid/buoyancy, optics, thermal/fire and all later phases remain outside Phase 4B.

Phase 4C appends five optical fixtures without changing these historical count APIs; CompleteDevelopmentLevelCount and Next DEV Level now cover twenty. See OPTICS_SYSTEM.md for wind-driven optical integration.
