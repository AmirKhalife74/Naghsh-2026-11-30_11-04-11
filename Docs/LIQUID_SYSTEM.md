# Water, liquids and buoyancy — Phase 4D

## Architecture and units

LiquidSystemDefinition and its nested liquid/container/source/drain/connection/valve/receiver definitions are immutable Core snapshots. LiquidSimulation owns isolated per-session volume, reserve, controls, accounting, flow pulses, receiver and membership state. Standard AuthoredLiquids Inspector DTOs extend LevelAsset; optional material/body LiquidResponseDefinition extends existing physics data. All six assembly boundaries remain unchanged. No liquid particle count, rendered pixel, shader or GPU readback determines gameplay.

The logical volume unit is **VU** (volume units), flow is **VU/second**, density is **kg/VU**, and displaced volume is **VU**. Authors may interpret VU as litre equivalents, but vessel capacities are deliberately independent of their visual width/height. Default water density is 1 kg/VU. Regions/poses/heights use existing puzzle units, where 100 puzzle units = 1 metre. Native mass remains kg and applied force remains Newtons.

One water-model liquid definition per level is supported, with stable Id, normalized linear RGB display color, gameplay density and continuous-flow multiplier. Other names may alias that same model, but multiple liquid declarations/mixed references are rejected. No mixing, chemical reactions, viscosity model or thermal state exists.

## Containers, sources and drains

An upright rectangular container has Id, Capacity, Initial Volume, Liquid Id, optional Owner Id, local bottom-centre Position, Width/Height and overflow policy. Height is the maximum fill height. Fill height is `Height × Volume / Capacity`; SurfaceHeight adds the authoritative owner Y and local bottom Y. Queries expose volume, remaining capacity, fill ratio, empty/full and surface height. Empty/full use an absolute 1e-8 VU tolerance.

Owner-relative liquid regions follow authoritative translation. Rotating vessels, initial tilt, manual rotation capabilities, tilted configured snap targets and unconstrained native vessel rotation are rejected. A nonstatic physical vessel owner must freeze rotation. An owner may move upright through existing interactions/physics; there is no separate vessel transform writer and no pouring-by-tilt behaviour.

Hidden containers retain their volume but their regions and connected flow are inactive. Incoming flow backpressures rather than deleting volume. Hidden source/drain owners stop their own operations. Locked, input-disabled or snapped owners remain powered unless explicit liquid controls disable them. Valve opening is authoritative independent of its interactive owner's visibility/input state; rules connect visual toggle states to valve commands explicitly.

A source targets a declared container, has an enabled state and flow rate, and is either finite with remaining supply or **explicitly infinite**. Infinite sources require authored supply zero and expose Infinite=true; finite reserves never overdraw. Only accepted volume is withdrawn or created. An exhausted finite source produces no more flow. Sources may be controlled without an owner, or attached to an interactive entity for presentation/input.

A drain removes from a container at a configured rate. Its optional destination is another bounded container (a reservoir); that is a transfer, not removal. Without a destination, accepted volume increments the explicit Drained ledger. Destination overflow/backpressure applies normally. Drains do not replenish a source's finite reserve; use a reservoir container as the receiving store.

## Snapshot transfer allocation

Continuous flow uses the existing authored fixed timestep (default 1/60 s). Every flow step:

1. Snapshot each container's starting volume and remaining capacity into separate outgoing-availability and incoming-space budgets.
2. Clear step accumulators. Build no dynamic graph or particle list; operation metadata was cached at load.
3. Process source/drain/ordinary connection operations in **ordinal stable operation-ID order**, across all three kinds. Earlier IDs receive priority under competition.
4. Limit each requested transfer by starting source availability/reserve, remaining incoming capacity, valve/rate limits and any explicit overflow route budgets. Reserve accepted amounts once.
5. Audit all planned container/reserve values and conservation before committing the complete batch. No callbacks/rules run while allocations are partial.

New ordinary incoming volume cannot fund another ordinary outgoing connection that step. Outgoing flow does not create additional incoming-space budget until the next step. Thus a completely full cycle can block even while other endpoints plan to drain; this conservative one-step latency is intentional. There is no implicit repeated propagation based on edge evaluation order. Stable-ID priority is deterministic for equivalent logical snapshots; it is not proportional/fair allocation or a pressure-network solver. Rename/reorder IDs deliberately when priority matters.

Connections are one-way, with enabled state, rate, optional valve and mode:

- **Constant:** authored/pumped rate independent of height.
- **Gravity:** requires a higher starting source surface. Rate is also capped by the amount that would equalize the two starting surfaces using their linear height/capacity slopes. Simultaneous other operations still use the same snapshot; this is not realistic pressure balancing.
- **Commanded:** no autonomous continuous flow. Transfer actions move an explicit amount or until blocked.
- **Overflow:** reserved for a container's explicit overflow route; it never drains that container's stored volume autonomously.

A valve has normalized Opening [0,1] and Maximum Rate. Effective connection rate is `min(connection rate, valve maximum rate) × opening × liquid flow multiplier`. Zero opening/rate stops transfer. Each valve controls **one connection**; shared-valve branch configurations are rejected. One interactive owner may command several separately declared valves if desired.

Discrete TransferLiquid/TransferLiquidUntilBlocked requires a Commanded connection, enabled/open controls and positive effective base rate. It ignores nonzero rate magnitude because it is an instantaneous measuring operation, and transfers `min(available source, remaining destination capacity, requested limit)`. It does not spill or follow overflow routes. Empty/full no-op transfers succeed without duplication. Consecutive discrete commands see earlier committed results, preserving existing ordered rule semantics.

Explicit AddLiquid creates only accepted destination capacity and increments Added. RemoveLiquid removes only available volume and increments Drained. These commands also stop at capacity/empty rather than spilling an unbounded request. They preserve unrelated continuous-flow history. Discrete command pulses remain visible through at least one rule boundary, even if an autonomous step occurs before publication.

## Overflow and accounting

Policies are:

- **Stop:** reject excess incoming volume. It stays at its originating container/finite source, or is never created by an infinite source.
- **Spill:** accept excess into an explicit sink and increment Spilled.
- **Route:** fill local capacity, then route excess through the configured Overflow-mode connection to another container. The route's enabled/valve/rate budgets limit excess; any blocked remainder backpressures the original producer.

Overflow may cascade through at most the bounded container count (32). Overflow-only cycles are rejected during validation; ordinary continuous cycles remain supported through snapshot budgets. Overflow is the explicit exception to ordinary no-multi-hop flow: newly incoming excess may pass through a full intermediate vessel, consuming route budgets once. It does not become reusable stored outgoing volume. Downstream accepted portions alone debit source supply and route rate. Shared destination capacity competes in originating operation-ID order. There is no infinite routing pass, pressure iteration or silent loss.

The conservation ledger is:

`stored containers + remaining finite supplies + Drained + Spilled − Added = InitialTotal`

Finite-source transfer only relocates liquid. Infinite-source accepted input and explicit additions increment Added. Drains to containers remain stored; drains to sinks and explicit removals increment Drained. Spill policies increment Spilled. Rejected incoming requests are not counted as produced or consumed.

A plan is rejected/faulted before volume commitment if a value is nonfinite, negative, above capacity, overdraws a reserve or fails its audit. The solver does **not** fix an incorrect calculation by clamping the committed result. Reported ConservationError is checked against `1e-7 + 1e-10 × max(1, InitialTotal + Added)` VU. Threshold comparisons use authored tolerances; exact four-unit fixture equality uses 1e-6 VU. Faults stop the existing physical lifecycle with a diagnostic until Reset/content correction.

## Buoyancy and ownership

Bodies opt in through a body override or optional physical-material Liquid Response. Defaults are disabled, preserving all prior physical behaviour and serialized material assets. A response defines effective displaced VU, a centred world-axis-aligned rectangular submerged proxy, buoyancy multiplier, linear water resistance and maximum combined liquid force. The proxy is independent of actual collider shape and does not rotate with the body; it is an explicit gameplay approximation. Defaults can be authored per material, with body overrides replacing the whole response.

Submerged fraction is the proxy's area intersecting the currently filled rectangular region, divided by proxy area. It includes horizontal clipping and water below the current surface. With overlapping same-liquid regions, force uses the **maximum** fraction, not a sum that duplicates buoyancy. Membership/queries can still identify individual regions. Displacement does not raise liquid level or alter logical volume.

Let `g` be effective authored gravity (world gravity × body gravity scale, or zero when gravity is disabled), in puzzle units/s². Liquid force before the cap is:

`−g / 100 × density × displacedVU × submergedFraction × multiplier`

plus water resistance:

`−bodyVelocity / 100 × resistance × submergedFraction`

Resistance uses kg/s and does not modify Rigidbody damping. The combined vector is capped by Maximum Force, projected onto unfrozen body axes, and sent through PhysicsSystem.ApplyForce to the existing native driver. Environmental fields and gravity retain their existing separate caps/semantics. No torque, mass change, joint, teleportation or second solver is introduced.

Only visible, effectively Dynamic, unheld, unfrozen, unlocked, unsnapped bodies receive forces. Static/kinematic/held/locked/snapped/frozen bodies can remain queryable submerged participants but get no liquid force. Release restores normal response at the next step. With zero/disabled gravity, buoyancy is zero; resistance may still oppose existing motion. Upright fill planes remain world-horizontal even with unusual effective gravity, so no realistic sideways/zero-gravity fluid distribution is claimed.

The demonstrations configure wood mass 0.5 kg/displacement 1 VU to float, and a dense body mass 3 kg/displacement 0.3 VU to sink. Material names alone never determine the result. No wetness, absorption, corrosion, dissolution or realistic hydrodynamics is implemented.

## Simulation and rule order

Physical levels retain their existing loop:

1. Pointer input and the pre-step guarded rule pump apply validated source/valve/connection and entity commands.
2. LiquidSimulation calculates and commits the complete snapshot flow batch.
3. Synchronize existing body ownership and apply local gravity.
4. Calculate/apply capped liquid forces, then existing wind/magnetic environmental forces.
5. Run the existing local Unity 2D scene, validate and commit all native transforms/velocities/contact sets.
6. Existing physics/environment transitions publish. At GameSession.ProcessRules, liquids compute/coalesce volume, receiver and body-region transitions from committed state and publish them.
7. Optics evaluates the complete committed transforms/configuration, publishes its transitions, then the existing guarded FIFO Rule Engine processes queued events.
8. Presentation reads committed volumes, surfaces, flows and body poses. Liquid participants suppress optional visual physics interpolation to keep water/body alignment consistent.

Nonphysical liquid levels use a bounded accumulator **inside the existing GameplayController.LateUpdate**, at the same authored timestep, followed by the existing gameplay-clock/rule callback. No independent MonoBehaviour simulation Update is added. At most 0.1 frame seconds and MaximumSubsteps are accepted; excess backlog is dropped and counted, just as in Phase 4A. Nonliquid legacy levels keep their prior path unchanged.

Continuous control changes take effect at the next flow step. Discrete volume commands commit immediately, so subsequent volume/fill/source queries in the same rule see the new state. Receiver and membership event history updates at the next guarded boundary. Connection Active/LastTransferred describes the last committed step or pending command pulse, rather than predicting future flow from enabled state. Infinite supply comparisons behave as positive infinity against finite thresholds.

Rules never execute recursively from simulation publication. Reentrant Step/PublishBoundary calls from observers are rejected, publication batches are frozen, and pending events remain bounded by existing queue limits. Observer-generated commands queue their own transitions for a later boundary. Existing priority, policies, cooldowns, partial-failure semantics and generation protection remain unchanged.

## Events and rule mappings

LiquidEvent contains ReferenceId, numeric Previous/Value and optional EntityId for body-region events. Triggers use the optional **Liquid Target Id** filter and, for body events, optional Entity Id. Numeric event filters read Value. Reference IDs are globally unique within the liquid configuration.

Events include LiquidSourceEnabled/Disabled, LiquidControlChanged (drain/connection/rate changes), ValveStateChanged, LiquidVolumeChanged, LiquidContainerFilled/Emptied, LiquidThresholdEntered/Exited, LiquidFlowStarted/Stopped and BodyEnteredLiquid/ExitedLiquid. Diagnostics use the existing observational PhysicsDiagnostic boundary.

Volume notifications coalesce to one per container per rule boundary and a 0.01 VU delta since the last notified value, with empty/full transitions forcing notification. Exact state/receivers still update below that notification quantum. Initial empty/full flags do not create fake transitions; initial qualifying receivers and memberships do enter at the first boundary. Flow/membership/threshold events emit only on meaningful changes. Instant pours retain a one-boundary pulse. No per-force events exist. Teardown emits no synthetic exits.

| Conditions | Parameters |
| --- | --- |
| LiquidVolume / LiquidFillRatio | Reference Id=container, Number/Comparison/Tolerance |
| LiquidEmpty / LiquidFull | Reference Id=container, Boolean |
| LiquidSourceEnabled | Reference Id=source, Boolean |
| LiquidSupply | Reference Id=source, Number/Comparison/Tolerance; >0 means supply remains |
| LiquidValveOpen | Reference Id=valve, Boolean |
| LiquidFlowActive | Reference Id=connection, Boolean |
| BodyInsideLiquid | Entity Id, Reference Id=container, Boolean |
| LiquidSubmerged | Entity Id, Reference Id=container, Number/Comparison/Tolerance |

| Actions | Parameters |
| --- | --- |
| EnableLiquidSource / DisableLiquidSource | Reference Id=source |
| EnableLiquidDrain / DisableLiquidDrain | Reference Id=drain |
| OpenLiquidValve / CloseLiquidValve | Reference Id=valve |
| SetLiquidValveOpening | Reference Id=valve, Physics Value [0,1] |
| EnableLiquidConnection / DisableLiquidConnection | Reference Id=connection |
| SetLiquidFlowRate | Reference Id=source/drain/connection, Physics Value in VU/s |
| TransferLiquid | Reference Id=Commanded connection, Physics Value in VU |
| TransferLiquidUntilBlocked | Reference Id=Commanded connection |
| AddLiquid / RemoveLiquid | Reference Id=container, Physics Value in VU |

Receivers detect Volume, FillRatio, Empty, Full, Flow or Submerged thresholds. They do not reveal symbols themselves. Reuse existing entity-state, reveal, timer, feedback, physics, optics and field actions for outcomes. Invalid IDs, rates, capacities, geometry, supply, thresholds, mixed liquid, tilt, overflow cycles and unsupported controls reject the level before replacement.

## Authoring, visuals and fixtures

The level's Liquids section declares the liquid, containers, sources, drains, connections, valves and receivers. Body/physical-material Liquid Response remains opt-in; Override Liquid Response selects body-specific data. The standard validation button prints liquid counts and scheduling notices. Author interactive owners using existing Tap/Toggle capabilities and rules. No liquid-specific gesture/controller is needed.

LiquidPresentationAdapter is a single reusable noninteractive Canvas graphic plus bounded cached labels. It renders committed fill quads/surface lines, pipe/flow arrows, source/drain streams, valve percentages, reserve/volume labels and explicit drained/spilled accounting. Empty or blocked sources do not display active flow. Dirty revisions/owner-pose/visibility checks avoid rebuilding unchanged fill meshes. Particles are not used. Scene-view gizmos expose regions/surface heights. These are placeholder visuals, not a fluid surface renderer or final art.

Liquid Levels appends indices 20–24. Historical count APIs retain their 8/3/11/4/15/5/20 contracts. LiquidLevelCount=5 and FullDevelopmentLevelCount=25 cover full navigation; LoadLevel/Next DEV Level use that full count.

- **20 Water Measuring (P):** tap a source vessel, then a different destination. Tap A→B, B→C, C→A, B→C, A→B, B→C to obtain (1,4,3). A selected vessel stays selected if tapped again; choosing a different vessel performs the pour and clears selection. Rules use the existing integer selected variable and six Commanded connections. Total stored volume remains eight.
- **21 Reservoir and Valves (Q):** open good-valve and keep waste-valve closed. An 8 VU finite source fills the network; target must reach exactly four with the correct valve state. Incorrect valve state blocks the reveal rule.
- **22 Floating Clue (R):** tap supply. Rising water physically lifts the configured light body while the dense body stays on the aligned tank floor. Native trigger entry plus submerged-fraction condition reveals R.
- **23 Overflow and Flow Receiver (S):** tap supply. The upper vessel fills, excess flows to the lower vessel, then an explicit spill sink. Active overflow changes the mechanism's logical state and reveals S. This is not hydraulic power simulation.
- **24 Environmental Chain (T):** tap supply. Buoyancy lifts a body into a native trigger, whose rule enables an existing optical beam; its receiver reveals T.

All five use authored data and reusable systems in the existing shared scene. LiquidFixtures is an Editor-only content generator. The original twenty fixture assets and original physical/optical material assets remain unchanged.

## Lifecycle, budgets and future work

Reset recreates the service from the loaded snapshot, restoring volumes, supplies, enabled states, rates, valves, receivers, membership, pulses, accounting, pending events and body/rule/interaction state. Pause stops flow/physics and clears backlog; application suspension cannot accumulate water. Completion stops work and removes liquid presentation. Unload disposes state/pending work and removes all owned graphics/labels, with no global subscriptions. Session generations reject old publications.

Limits: 32 containers, 16 sources, 16 drains, 96 connections, 32 valves, 64 receivers and 64 buoyancy participants. Ordinary source/connection loops are bounded; overflow recursion is validated acyclic and capped by container count. Membership/force queries use known level-local regions and reused arrays, not scene searches. Event bursts obey existing queue budgets; author those budgets for dense overlapping regions. There is no unbounded pressure iteration or particle allocation.

See VERIFICATION.md for 5/15/30-container cyclic/native workloads, mean/worst flow/buoyancy times, long-run error, allocation-counter availability, Android build and device evidence. Rendering cost, sustained device frame pacing/thermal behaviour and unsupported checks are reported separately. No Editor CPU result implies mobile FPS.

A later thermal/fire phase may extend the versioned liquid definition and consume these existing volume/query/event boundaries. Any future evaporation/removal would need explicit ledger semantics. No temperature fields, thermal placeholders, wetness, phase-change state or unused cross-system abstractions are added now. Full fluids, SPH, terrain water, waves, rotating vessels, realistic pressure, mixing/reactions, fire/temperature/steam, backend and answer submission remain outside Phase 4D.
