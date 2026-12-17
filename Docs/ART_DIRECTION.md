> This page documents the archived chapter. See [The Cloth Remembers](Press/README.md) for the active level’s generated artwork, procedural layers and live captures.

# Art Direction — Echoes of Persia

The visual identity of the first chapter. Everything here is original work: the assets were drawn procedurally by `Assets/Naghsh/Editor/ArtCanvas.cs` and `ChapterArt.cs`, using no third-party artwork, no copyrighted game imagery and no image-generation model.

## Identity

Timeless, quiet, handcrafted. The chapter should feel like a set of objects placed in a real Persian interior and lit by one warm lamp: plaster, glazed ceramic, brass, carved wood, stained glass, stone and autumn leaves. Restraint over decoration; legible silhouettes over detail.

Deliberately avoided: photorealistic rendering, plastic-looking objects, medieval European fantasy, generic debug geometry, heavy gold ornament, saturated neon colour and any imitation of an existing game's art.

## Palette

| Name | Hex | Use |
| --- | --- | --- |
| Persian turquoise | `#287D80` | glazed tile body, water, cool highlights |
| Deep indigo | `#22354B` | night walls, Orosi room, shadow core |
| Ivory parchment | `#E8DFCB` | plaster, paper, interface plates |
| Antique gold | `#BD985B` | brass, engraved guides, ornament lines |
| Terracotta | `#A65F49` | ceramic accents, autumn leaves, warnings |
| Muted sage | `#788B70` | courtyard stone, secondary foliage |
| Charcoal | `#283533` | ink outlines, type, unlit objects |

The palette is a starting point for art direction, not a per-object rule: each level derives a small local range from it.

## Style rules

1. One light source of mood per scene, warm and low, with a cool falloff into shadow.
2. Ink outlines are thin (1.5–2.6 px at authoring size) and slightly softened; no pure black.
3. Ornament is geometric: eight- and twelve-point stars, interlaced knots, arch profiles, lattice.
4. Every surface carries a faint paper grain and a gentle vignette, so nothing looks digitally flat.
5. Interactive objects are separate sprites with transparent backgrounds and centred pivots; they are never baked into the scene.
6. Hit areas come from the sprite rectangle plus the authored size, so art can change without touching logic.

## Asset inventory

All files live in `Assets/Naghsh/Art/Chapter01/`, imported as sprites at 100 pixels per unit, uncompressed, no mipmaps, FullRect mesh, centre pivot.

| Asset | Size | Role |
| --- | --- | --- |
| `chapter-room` | 700×800 | Level 1 background: plaster wall, floor, niche, engraved medallion |
| `chapter-lamp` | 160×200 | Level 1 interactive brass oil lamp |
| `chapter-fish` | 340×240 | Level 1 ornamental fish screen (opaque shadow caster) |
| `chapter-glint` | 140×140 | Revealed-clue glint, shared |
| `chapter-workbench` | 700×800 | Level 2 background |
| `chapter-tile-ghost` | 380×380 | Level 2 faint outline of the whole tile |
| `chapter-tile-part-0..3` | 190×190 | Level 2 four shards with broken edges |
| `chapter-courtyard` | 700×800 | Level 3 background, autumn light |
| `chapter-inscription` | 440×240 | Level 3 obscured inscription |
| `chapter-leaf-0..2` | 120×90 | Level 3 falling leaves, three tints |
| `chapter-fan` | 200×200 | Level 3 hand fan |
| `chapter-orosi` | 700×800 | Level 4 stained-glass window and dark room |
| `chapter-glass-amber/leaf/rose/indigo` | 140×180 | Level 4 glass panes, each with a carved mark |
| `chapter-mirror` | 180×40 | Level 4 decorative mirror strip |
| `chapter-rosette` | 200×200 | Level 4 carved rosette receiver |
| `chapter-slot` | 160×180 | Carved socket marker used by the socket library |
| `chapter-cistern` | 700×800 | Level 5 vault, floor, brass pipe |
| `chapter-vessel-large/small` | 280×360 / 240×300 | Level 5 ceramic reservoirs |
| `chapter-valve` | 130×130 | Level 5 brass valve |
| `chapter-float` | 130×130 | Level 5 floating wooden boat |
| `chapter-blank` | 4×4 | Transparent physical body sprite |
| `glyph-seed/wave/eye/star/gate/knot` | 128×128 | Chapter symbol bank |

## Interface art

The interface is drawn in code by `ProductionTheme`: rounded plates generated as 9-slice sprites, a circle sprite for dots, and LegacyRuntime type. No interface atlas is shipped yet, and no interface element is baked into a level.

## Clue design

Every clue is a shape inside the object being solved, never text laid over it: the star inside the reassembled medallion, the eye of the Orosi rosette, the wave of the fish shadow. The revealed glint marks the spot without naming the answer.

## Known limitations

- Concept-quality raster illustration, not final production art: no hand-painted texture passes, no normal maps, no parallax layers.
- No audio assets. Levels already emit sound request keys.
- The interface uses LegacyRuntime text; no Persian typography or RTL layout is implemented, and no localized strings are shipped.
- The previews in `Docs/Preview/` are composites of the real assets at their authored positions, sizes and rotations. They are not rendered gameplay captures.
