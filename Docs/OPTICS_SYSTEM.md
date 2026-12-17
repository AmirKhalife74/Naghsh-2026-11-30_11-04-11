# Light, shadow and optics — Phase 4C

## Architecture and rendering boundary

OpticalDefinition, sources/surfaces/materials/receivers and sample definitions are immutable Core objects. LevelAsset snapshots standard Inspector DTOs and OpticalMaterialAsset presets into them. Each GameSession owns a fresh OpticalSolver with isolated source/material/surface runtime configuration, receiver state, shadow samples, duration and transition history. Core has no Unity, URP, shader, camera, framebuffer, pixel or GPU-readback dependency. The six assembly definitions remain unchanged.

The installed pipeline is URP 2D **17.6.0**, inspected locally in its Light2D, Light2DPoint and ShadowCaster2D package sources. Light2D exposes Point/Freeform/Sprite/Global types, color/intensity/radius and shadow controls for compatible scene renderers. Existing NAGHSH entities are overlay-Canvas Graphics; those do not participate in Sprite-Lit scene illumination. The selected strategy therefore draws the committed optical solution using a reusable MaskableGraphic, preserving the scene, pipeline and scale. No dynamic Light2D or ShadowCaster2D objects are needed. URP stays installed and unchanged.

OpticalPresentationAdapter draws beam segments, reflected segments, source glows, optical boundaries, receiver rings/activation and sampled shadow targets. Display color/alpha is derived from committed energy, with intensity capped only for display. It does not decide illumination or success. Physics interpolation is suppressed for entities participating in optics, so their visible geometry agrees with committed beam endpoints; other physical entities keep their existing optional interpolation. Changing rendering quality does not change outcomes.

## Sources and puzzle-space coordinates

All geometry/range values use existing centre-relative puzzle units. Source kinds are Point, Directional, Cone and Beam. Definitions include stable Id, enabled state, position, angle in degrees, intensity scalar, normalized linear RGB channels, maximum range, cone angle, optional Owner Id and a 32-bit optical visibility mask.

With an owner, position/angle are local offsets rotated/translated by authoritative EntityState. Hidden owners suppress sources, surfaces and receivers; disabled pointer interaction, locking, freezing or snapping do not turn optics off. These states govern transform/input ownership. DisableLightSource or DisableOpticalSurface changes optical power/participation explicitly. Unload destroys the session's service and presentation. Moving/rotating owners uses existing validated interaction/physics commands, never a second transform writer.

- **Point:** direct illumination is sampled along the source-to-receiver/sample ray within range. No inverse-square falloff is implied.
- **Cone:** same direct sampling, restricted to half the configured cone angle around the forward vector.
- **Directional:** parallel rays begin on the plane through the source position perpendicular to its forward direction. Targets must be in the forward half-space and within Range measured along that direction. Lateral extent is unbounded; masks/surfaces constrain visibility.
- **Beam:** a zero-width centre ray follows exact intersections and reflections. Circular receiver geometry detects whether any traced segment intersects its radius. Width in the UI is presentation only.

Point/Cone/Directional receivers use their centre sample, not area integration. Their broad reflected illumination is not simulated: reflection gameplay belongs to Beam sources. Twelve bounded presentation rays depict each direct source, using the same occlusion tracer; those rays do not add receiver energy. Direct receiver rays are also displayed. Shadow samples support Point/Cone/Directional, and reject explicitly referenced Beam sources. Empty shadow source filters ignore beams.

## Explicit optical geometry

OpticalSurfaceDefinition supports Segment, Box, Circle and simple Polygon geometry independently of Rigidbody2D. Segment Width defines endpoints `(-width/2,0)` and `(width/2,0)` in its local frame. Boxes have exact rotated boundaries; circles use analytic intersections; polygons have 3–16 finite simple, distinct, noncollinear vertices. Rotated AABB overlap is never used for optical hits.

A surface may reference a known owning physical Collider Id to reuse its authored Box/Circle/Polygon geometry, offsets and runtime enabled state. Reuse requires zero extra optical local pose, preventing competing geometry offsets. The surface still selects a separate optical material/layer; no physical friction/material property determines optics. Hidden owners or disabled optical/reused colliders do not participate.

Sources use optical Visibility Mask against each surface's Layer (0–31). These layers are local gameplay filters, independent of Unity GameObject layers, URP sorting layers and Physics2D collision masks. Optional receiver Source Ids restrict contributing sources. Empty lists accept every compatible source.

Intersections use normalized directions and a **0.001 puzzle-unit epsilon**. Parallel/collinear segment travel is ignored; segment endpoints and circle tangencies count when forward of epsilon. Closed opaque or mirrored geometry containing the origin (or an epsilon-forward point) blocks immediately. Starting inside transmissive geometry applies its material once before leaving. Origins exactly on a segment do not immediately hit it; a small forward offset avoids zero-distance self-hits. Closed geometry crossed inward from a boundary blocks through the containment check.

Candidate hits are sorted implicitly by distance, with ordinal Surface Id breaking distances tied within 1e-8; edge order breaks same-surface corner ties. Surfaces are cached in stable ID order at load. Overlapping equivalent surfaces choose that stable first boundary; this is an explicit ordering convention, not volume union or spectral layering. Multiple distinct forward filter crossings do accumulate. Query iteration/path/ray budgets bound pathological overlaps. At grazing corners, author practical spacing rather than relying on epsilon-scale gaps.

## Reflection and energy

Specular reflection uses normalized incident direction D and normal N:

`R = D − 2 × dot(D,N) × N`

Segment front normals point left of the ordered endpoint direction (local +Y for the default segment). Closed box/polygon normals point outward regardless of vertex winding. A one-sided mirror reflects only when the incident direction approaches the front (`dot(D,N) < 0`); its back absorbs. Two-sided mirrors reflect from either side. Circle mirrors are rejected: no curved reflection or refraction is implemented.

Each mirror multiplies energy by Reflectivity [0,1]. Transmission multiplies RGB component-wise by Transmission RGB and Attenuation [0,1]. Closed filters attenuate once on entering a volume, including an initial inside state, and again on later reentry. Segment filters attenuate on each crossing. No operation increases a ray's energy. A post-hit epsilon offset prevents immediate self-intersection, and remaining distance decreases on every segment/offset.

Maximum reflections default to 4 (authorable 0–8). Maximum distance defaults to 10,000 puzzle units. Maximum rays default to 2,048; maximum segments to 8,192. Minimum useful peak energy defaults to 0.001. Ray/segment counts include direct receiver/shadow work, even when not drawn. A segment can terminate at a blocker, exhausted range, exhausted reflection count or low useful energy. All processing is iterative and bounded, with no recursive tracing.

Exceeding a ray/segment/iteration budget faults optics until Reset. Paths and active receiver/shadow results clear, the display revision changes, and an observational OpticalDiagnostic is published. It cannot trigger rules. No partially evaluated illumination is published as a successful result.

## Linear RGB gameplay model

Authored channels are linear gameplay numbers in [0,1], with no sRGB conversion, pigment mixing or spectral claim. Source energy is `RGB × intensity`. Different sources accumulate component-wise additively. Receiver Intensity is the maximum accumulated channel; Color is accumulated RGB divided by that maximum (zero energy yields zero color). Thus intensity remains unbounded by 1 at a receiver, while normalized color has a peak channel of 1.

Expected-color matching compares the maximum absolute channel difference of normalized actual/expected colors to Color Tolerance. It requires useful illumination. Black sources are valid and provide no useful energy; expected black is rejected because darkness should use intensity/illumination conditions. White intensity 0.5 has energy (0.5,0.5,0.5); red plus green yields yellow, not pigment brown. Full RGB remains inspectable through Energy.

Beam receivers use the strongest component-wise encounter from a single source path, preventing a looping beam from being counted repeatedly as independent power. Contributions from different sources add. There is no diffuse scattering, surface emission or branch splitting.

Presets are Clear Glass (full transmission), Frosted Glass (0.5 attenuation only), Opaque Wood, Opaque Stone, Mirror (0.9 reflectivity, two-sided), Red Glass, Green Glass and Blue Glass. These are optical assets, separate from physical presets and rendering materials. Frosted Glass has no scattering simulation.

## Receivers and shadows

LightReceiverDefinition includes a stable Id, optional owner, local position, detection radius, minimum intensity, optional expected color, color tolerance, intensity hysteresis, source filter and required duration. Illuminated tests peak energy against the configured threshold; an already illuminated receiver may remain so down to threshold minus Hysteresis, bounded by the global minimum useful intensity. ColorMatched also requires illumination. Activated additionally requires the expected color criterion and uninterrupted required duration. A newly qualifying solution starts at duration zero.

Duration uses the shared injected gameplay clock. It never uses wall-clock time. Static paths can remain cached while duration advances. Loss of the qualifying illumination/color resets duration. Pause/resume excludes paused time; Reset restores zero. A receiver never completes a puzzle or reveals a clue on its own; authored rules own outcomes.

Read-only queries expose Energy, Intensity, normalized Color, Illuminated, ColorMatched, Activated, Duration and per-source contributions indexed in authored source order. IlluminatedBy tests whether a given source contributes above the useful-intensity floor. Queries inspect the last complete committed optical solution; they never trigger tracing as a side effect.

ShadowReceiverDefinition uses 1–32 authored sample points, local to a receiver position/optional owner. Each sample says Must Be Shadowed or Must Remain Illuminated. For every accepted compatible direct source, the solver evaluates baseline unoccluded energy and actual transmitted energy through shadow-casting surfaces. Source-specific sample intensities are exposed, as well as additive combined intensity.

A sample is shadowed only when its baseline could illuminate it above Minimum Light and its actual combined intensity is below that threshold. Disabled lights, out-of-range samples and points outside cones therefore cannot solve a shadow puzzle merely by making everything dark. Coverage is the fraction of required-shadow samples currently shadowed. ThresholdReached applies coverage hysteresis; PatternMatched additionally requires **every negative sample to remain illuminated** and every sample to have an eligible baseline. ShadowThresholdEntered/Exited events describe transitions of the complete qualifying pattern, including negative samples; Coverage remains separately queryable.

Sampling is an authored approximation, with no pixel-perfect silhouette matching. Sample spacing is the effective resolution; there is no hidden random sampling or GPU comparison. Large occluders covering both required and negative samples fail. Thin moving shadows may cross between evaluation boundaries; use practical sample spacing and speeds.

## Evaluation order and rules

1. Pointer interactions and validated native commands update authoritative state through existing ownership/casts.
2. At each existing GameSession.ProcessRules boundary, after any complete physics batch, optics checks relevant owning entity poses/visibility and reused collider-enabled state.
3. Dirty geometry/configuration triggers a bounded recomputation of the complete solution. Unchanged geometry keeps cached paths/contributions; receiver duration and threshold state still update.
4. Commit all receiver/shadow results before publishing typed transitions. Rule callbacks cannot recursively evaluate optics.
5. Pump the existing guarded FIFO Rule Engine. An optical action updates configuration and marks paths dirty immediately; **illumination/color/shadow queries remain the previous complete solution until the next ProcessRules boundary**. Source Enabled/configuration reads see the command immediately.
6. Synchronize views from state and the solver's revision. No rendered pixel or quality setting feeds back into optics.

Physical levels retain their pre-step input-rule pump and post-step clock/overlap/rule pump; optics evaluates at those existing boundaries. Nonphysical levels advance the gameplay clock then pump once per LateUpdate. Timer conditions follow the same clock. Actions retain existing ordered partial-failure semantics, priorities, cooldowns, limits, and generation guards. There is no independent Unity Update or optical scheduler.

Events are OpticalEvent with stable SourceId or ReceiverId. LightSourceEnabled/Disabled/Changed publish changed-only configuration transitions. LightReceiverActivated/Deactivated and LightColorMatched/Unmatched publish changed-only committed receiver transitions. ShadowThresholdEntered/Exited describe the complete shadow pattern as above. Initial qualifying receivers/patterns emit at first evaluation. No event is emitted for each segment or each unchanged frame. Reset starts fresh transition history; unload/completion discard pending work without synthetic exits. Runtime material/surface commands dirty the solution; resulting receiver transitions publish at the next boundary.

| Conditions | Parameters |
| --- | --- |
| LightSourceEnabled | Reference Id=source, Boolean |
| ReceiverIlluminated | Reference Id=receiver, Boolean |
| ReceiverIntensity | Reference Id, Number/Comparison/Tolerance |
| ReceiverColorMatches | Reference Id, Boolean |
| ReceiverBySource | Reference Id=receiver, State Name=source, Boolean |
| ShadowCoverage | Reference Id=shadow, Number/Comparison/Tolerance |
| ShadowPatternMatches | Reference Id=shadow, Boolean |
| ReceiverDuration | Reference Id=receiver, Number/Comparison/Tolerance in seconds |

| Actions | Parameters |
| --- | --- |
| EnableLightSource / DisableLightSource | Reference Id=source |
| SetLightIntensity | Reference Id, Physics Value scalar |
| SetLightColor | Reference Id, Position X/Y=R/G, Physics Value=B |
| SetLightDirection | Reference Id, Angle in local degrees |
| SetLightRange | Reference Id, Physics Value puzzle units |
| EnableOpticalSurface / DisableOpticalSurface | Reference Id=surface |
| SetOpticalReflectivity | Reference Id=mirror material, Physics Value [0,1] |
| SetOpticalTransmission | Reference Id=transmissive material, Position X/Y=R/G, Physics Value=B |
| SetOpticalAttenuation | Reference Id=transmissive material, Physics Value [0,1] |

Optical triggers use Source Id for source events and Receiver Id for light/shadow receiver events; they do not use Entity Id. Unknown references, mismatched event types, invalid coefficients, malformed polygons, invalid ranges/colors/limits, excessive samples and conflicting reuse poses reject the level before replacement. The Inspector validation button prints optical counts/limits and existing readable rule summaries.

## Lifecycle, fixtures and limits

Reset replaces the solver from the loaded snapshot along with entity transforms, physics/environment state, source direction/color/intensity/range/enabled state, surface/material configuration, receiver/shadow state, duration, cache and transitions. Pause stops evaluation and duration accumulation. Completion disposes paths/pending work and removes optical graphics; Reset recreates presentation. Unload removes all optical objects with the existing scene/session cleanup. Generation-scoped publications reject old-session events. No global subscriptions or deferred optical callbacks exist.

The original fifteen fixtures remain unchanged. Optical Levels adds five at indices 15–19. DevelopmentLevelCount=8, PhysicsLevelCount=3, TotalDevelopmentLevelCount=11 and AllDevelopmentLevelCount=15 retain historical tested contracts. OpticalLevelCount=5 and CompleteDevelopmentLevelCount=20 describe the full navigation catalog.

- **15 Shadow Reveal (K):** drag the lamp from upper-left to left-centre; cover the two magenta samples while the cyan samples stay lit.
- **16 Hall of Mirrors (L):** tap each mirror once to rotate 45°. The beam actually intersects both mirrors and the receiver; no rule checks mirror angles.
- **17 Colored Windows (M):** drag red/green windows onto their respective upper/lower rays (near x=-80, y=±50). Their filtered contributions mix to yellow.
- **18 Light and Darkness (N):** tap the switch to disable red while green remains. A green-only intensity condition plus 0.25 gameplay seconds reveals the clue and N. Incorrect or entirely dark lighting fails.
- **19 Environmental Optical Chain (O):** tap the switch. Wind moves the lightweight physical occluder upward, its reused collider geometry clears the beam, and sustained receiver illumination reveals O.

All are Inspector-authored definitions/rules in the shared Gameplay scene. OpticalFixtures only generates content in Editor; there is no fixture-specific runtime gameplay script.

Practical limits: 16 sources, 64 surfaces, 32 materials, 32 light receivers, 16 shadow receivers, 128 total shadow samples. Per-shadow limit 32 samples and polygon limit 16 vertices. Global rays/segments/iterations/reflections/distance/energy further bound processing. World geometry, transmission flags, contribution arrays and transition/path containers are reused. Static paths are not recalculated. Event objects and growing presentation mesh/container capacities may allocate. Allocation measurements need a working runtime counter; no blanket zero-allocation claim is made.

One reusable graphic draws at most 4,096 path segments for vertex-budget safety, plus bounded geometry/targets. This display cap does not change the full gameplay solution or query budgets. Glows/fans and sample dots are placeholder development visualization, not physically complete lighting/shadow meshes. No expensive post-processing or final art is added. Runtime Scene-view gizmos show committed beam paths when the overlay is selected.

See VERIFICATION.md for final automated results, static/moving/reflection/shadow workloads, Android build and physical-device evidence. Editor CPU measurements exclude rendering/GPU and cannot establish mobile frame rate. Refraction, diffraction, curved mirrors, spectral/radiometric physics, liquids/buoyancy, thermal/fire, backend and answer submission remain outside Phase 4C.
