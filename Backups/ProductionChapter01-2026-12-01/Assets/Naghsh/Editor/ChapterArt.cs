using System.Collections.Generic;
using Naghsh.Presentation;
using UnityEngine;

namespace Naghsh.Editor
{
    // Original, procedurally drawn chapter artwork: no third-party art, no generated imagery from
    // an image model. Every asset is a separate PNG so interactive objects are never baked into
    // backgrounds. Style: handcrafted layered illustration with paper grain, muted Persian palette,
    // clear silhouettes and restrained gold linework.
    internal static class ChapterArt
    {
        public const string Root = "Assets/Naghsh/Art/Chapter01/";
        public const float BackgroundWidth = 700f, BackgroundHeight = 800f;

        // Shared layout constants used by both the artwork and the level authoring so the engraved
        // guides always sit exactly where the authored shadow/optics geometry expects them.
        public static readonly Vector2 ShadowMedallion = new Vector2(210f, 78f);
        public static readonly Vector2 ShadowMedallionSize = new Vector2(210f, 190f);
        public static readonly Vector2 TileCentre = new Vector2(0f, 40f);
        public static readonly Vector2 InscriptionCentre = new Vector2(0f, -150f);
        public static readonly Vector2 RosetteCentre = new Vector2(232f, 120f);

        public static readonly string[] GlyphIds = { "glyph-seed", "glyph-wave", "glyph-eye", "glyph-star", "glyph-gate", "glyph-knot" };

        public static string Path(string name) => Root + name + ".png";

        private static Color Ink => ProductionTheme.Charcoal;
        private static Color Gold => ProductionTheme.Gold;
        private static Color Ivory => ProductionTheme.Ivory;
        private static Color Turquoise => ProductionTheme.Turquoise;
        private static Color Terracotta => ProductionTheme.Terracotta;
        private static Color Sage => ProductionTheme.Sage;
        private static Color Indigo => ProductionTheme.Indigo;

        public static void GenerateAll()
        {
            Glyphs();
            Glint();
            WallRoom();
            Lamp();
            FishScreen();
            Workbench();
            TileAndFragments();
            Courtyard();
            Inscription();
            Leaves();
            Fan();
            Orosi();
            GlassPanels();
            Mirror();
            Rosette();
            SocketPlate();
            Cistern();
            Vessels();
            Valve();
            Float();
        }

        // ---- shared drawing helpers ------------------------------------------------------------

        private static Vector2[] Star(Vector2 centre, float outer, float inner, int points, float phase = 0f)
        {
            var result = new Vector2[points * 2];
            for (var i = 0; i < result.Length; i++)
            {
                var radius = i % 2 == 0 ? outer : inner;
                var angle = phase + i * Mathf.PI / points;
                result[i] = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return result;
        }

        private static Vector2[] Ellipse(Vector2 centre, float rx, float ry, int points, float phase = 0f)
        {
            var result = new Vector2[points];
            for (var i = 0; i < points; i++)
            {
                var angle = phase + i * Mathf.PI * 2f / points;
                result[i] = centre + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
            }
            return result;
        }

        private static void Paper(ArtCanvas canvas, Color baseColor, int seed, float grain = 0.035f)
        {
            canvas.Fill(baseColor);
            canvas.SoftDisc(canvas.Width * 0.42f, canvas.Height * 0.72f, canvas.Width * 0.55f, canvas.Width * 0.3f, new Color(1f, 0.98f, 0.92f, 0.16f));
            canvas.SoftDisc(canvas.Width * 0.7f, canvas.Height * 0.2f, canvas.Width * 0.5f, canvas.Width * 0.3f, new Color(0.32f, 0.30f, 0.26f, 0.10f));
            canvas.Grain(grain, seed);
            canvas.Vignette(0.22f);
        }

        private static void Border(ArtCanvas canvas, Color color, float inset, float thickness)
        {
            var w = canvas.Width; var h = canvas.Height;
            canvas.Path(new[]
            {
                new Vector2(inset, inset), new Vector2(w - inset, inset),
                new Vector2(w - inset, h - inset), new Vector2(inset, h - inset)
            }, thickness, color, true);
            canvas.Path(new[]
            {
                new Vector2(inset + 9, inset + 9), new Vector2(w - inset - 9, inset + 9),
                new Vector2(w - inset - 9, h - inset - 9), new Vector2(inset + 9, h - inset - 9)
            }, thickness * 0.55f, new Color(color.r, color.g, color.b, color.a * 0.6f), true);
            foreach (var corner in new[] { new Vector2(inset + 26, inset + 26), new Vector2(w - inset - 26, inset + 26),
                new Vector2(w - inset - 26, h - inset - 26), new Vector2(inset + 26, h - inset - 26) })
                canvas.Polygon(Star(corner, 13, 5, 8), new Color(color.r, color.g, color.b, color.a * 0.85f));
        }

        private static void Band(ArtCanvas canvas, float y, float height, Color color)
        {
            var w = canvas.Width;
            canvas.Box(0, y, w, y + height, color);
            for (var x = 18f; x < w - 10; x += 38f)
                canvas.Polygon(Star(new Vector2(x, y + height / 2f), 9, 3.4f, 6), new Color(color.r, color.g, color.b, 0.55f));
        }

        // ---- glyphs ---------------------------------------------------------------------------

        public static void Glyph(ArtCanvas canvas, int index)
        {
            var centre = new Vector2(canvas.Width / 2f, canvas.Height / 2f);
            var line = Gold;
            canvas.SoftDisc(centre.x, centre.y, 52, 22, new Color(Gold.r, Gold.g, Gold.b, 0.16f));
            switch (index)
            {
                case 0: // seed
                    canvas.Polygon(Ellipse(centre, 34, 26, 20), new Color(Turquoise.r, Turquoise.g, Turquoise.b, 0.5f));
                    canvas.Ring(centre.x, centre.y, 34, 2.4f, line);
                    canvas.Polygon(new[] { centre + new Vector2(-36, 30), centre + new Vector2(0, 58), centre + new Vector2(6, 26) }, new Color(Sage.r, Sage.g, Sage.b, 0.85f));
                    canvas.Polygon(new[] { centre + new Vector2(36, 30), centre + new Vector2(0, 58), centre + new Vector2(-6, 26) }, new Color(Sage.r, Sage.g, Sage.b, 0.55f));
                    canvas.Disc(centre.x, centre.y, 6, line);
                    break;
                case 1: // wave
                    for (var i = 0; i < 3; i++)
                    {
                        var y = centre.y + 26 - i * 26;
                        canvas.Path(new[]
                        {
                            new Vector2(centre.x - 44, y), new Vector2(centre.x - 14, y + 16),
                            new Vector2(centre.x + 14, y - 16), new Vector2(centre.x + 44, y)
                        }, 5.5f, line);
                    }
                    break;
                case 2: // eye
                    canvas.Polygon(new[]
                    {
                        centre + new Vector2(-48, 0), centre + new Vector2(0, 34), centre + new Vector2(48, 0),
                        centre + new Vector2(0, -34)
                    }, new Color(Turquoise.r, Turquoise.g, Turquoise.b, 0.35f));
                    canvas.Path(new[]
                    {
                        centre + new Vector2(-48, 0), centre + new Vector2(0, 34), centre + new Vector2(48, 0),
                        centre + new Vector2(0, -34)
                    }, 4f, line, true);
                    canvas.Disc(centre.x, centre.y, 11, line);
                    canvas.Disc(centre.x, centre.y, 4, new Color(Terracotta.r, Terracotta.g, Terracotta.b, 1f));
                    break;
                case 3: // star
                    canvas.Polygon(Star(centre, 46, 19, 8, Mathf.PI / 8f), new Color(Gold.r, Gold.g, Gold.b, 0.4f));
                    canvas.Polygon(Star(centre, 46, 19, 8, Mathf.PI / 8f), new Color(0, 0, 0, 0));
                    canvas.Path(Star(centre, 46, 19, 8, Mathf.PI / 8f), 4f, line, true);
                    canvas.Polygon(Star(centre, 20, 8, 8), new Color(Terracotta.r, Terracotta.g, Terracotta.b, 0.9f));
                    break;
                case 4: // gate
                    canvas.Path(new[]
                    {
                        new Vector2(centre.x - 38, centre.y - 40), new Vector2(centre.x - 38, centre.y + 20),
                        new Vector2(centre.x, centre.y + 46), new Vector2(centre.x + 38, centre.y + 20),
                        new Vector2(centre.x + 38, centre.y - 40)
                    }, 5f, line);
                    canvas.Box(centre.x - 46, centre.y - 46, centre.x + 46, centre.y - 38, line);
                    canvas.Box(centre.x - 6, centre.y - 38, centre.x + 6, centre.y + 18, new Color(Turquoise.r, Turquoise.g, Turquoise.b, 0.8f));
                    break;
                default: // knot
                    canvas.Path(new[]
                    {
                        new Vector2(centre.x - 34, centre.y - 34), new Vector2(centre.x + 34, centre.y - 34),
                        new Vector2(centre.x + 34, centre.y + 34), new Vector2(centre.x - 34, centre.y + 34)
                    }, 5f, line, true);
                    canvas.Path(new[]
                    {
                        new Vector2(centre.x - 34, centre.y + 34), new Vector2(centre.x + 34, centre.y - 34)
                    }, 5f, new Color(Terracotta.r, Terracotta.g, Terracotta.b, 0.9f));
                    canvas.Path(new[]
                    {
                        new Vector2(centre.x - 34, centre.y - 34), new Vector2(centre.x + 34, centre.y + 34)
                    }, 5f, new Color(Terracotta.r, Terracotta.g, Terracotta.b, 0.9f));
                    canvas.Disc(centre.x, centre.y, 9, line);
                    break;
            }
        }

        private static void Glyphs()
        {
            for (var i = 0; i < GlyphIds.Length; i++)
            {
                var canvas = new ArtCanvas(128, 128, 3);
                Glyph(canvas, i);
                canvas.Save(Path(GlyphIds[i]));
            }
        }

        private static void Glint()
        {
            var canvas = new ArtCanvas(140, 140, 3);
            var centre = new Vector2(70, 70);
            canvas.SoftDisc(70, 70, 54, 26, new Color(Gold.r, Gold.g, Gold.b, 0.42f));
            canvas.SoftDisc(70, 70, 24, 18, new Color(1f, 0.97f, 0.86f, 0.75f));
            canvas.Polygon(Star(centre, 62, 10, 4, Mathf.PI / 2f), new Color(1f, 0.95f, 0.8f, 0.5f));
            canvas.Ring(70, 70, 44, 2f, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            canvas.Save(Path("chapter-glint"));
        }

        // ---- level 1 ---------------------------------------------------------------------------

        private static void WallRoom()
        {
            var canvas = new ArtCanvas(700, 800, 2);
            Paper(canvas, new Color(0.905f, 0.872f, 0.792f, 1f), 11);
            // Floor
            canvas.Box(0, 0, 700, 140, new Color(0.72f, 0.62f, 0.52f, 1f));
            canvas.Box(0, 132, 700, 142, new Color(0.55f, 0.44f, 0.36f, 0.75f));
            for (var x = 20f; x < 700; x += 96f)
                canvas.Line(new Vector2(x, 0), new Vector2(x, 138), 2f, new Color(0.5f, 0.42f, 0.34f, 0.25f));
            // Niche with arch
            var niche = new Vector2(392, 452);
            canvas.Polygon(new[]
            {
                new Vector2(268, 250), new Vector2(268, 560), new Vector2(392, 664), new Vector2(516, 560), new Vector2(516, 250)
            }, new Color(0.845f, 0.802f, 0.714f, 1f));
            canvas.Path(new[]
            {
                new Vector2(268, 250), new Vector2(268, 560), new Vector2(392, 664), new Vector2(516, 560), new Vector2(516, 250)
            }, 4.5f, new Color(Gold.r, Gold.g, Gold.b, 0.85f));
            canvas.Polygon(new[]
            {
                new Vector2(292, 262), new Vector2(292, 552), new Vector2(392, 640), new Vector2(492, 552), new Vector2(492, 262)
            }, new Color(0.70f, 0.66f, 0.58f, 0.55f));
            Band(canvas, 250, 12, new Color(Gold.r, Gold.g, Gold.b, 0.55f));
            // Engraved medallion where the shadow has to fall
            var centre = new Vector2(ShadowMedallion.x + 350, ShadowMedallion.y + 400);
            var half = ShadowMedallionSize / 2f;
            for (var i = 0; i < 4; i++)
            {
                var corner = centre + new Vector2(i % 2 == 0 ? -half.x : half.x, i < 2 ? -half.y : half.y);
                canvas.Path(new[]
                {
                    corner + new Vector2(i % 2 == 0 ? 26 : -26, 0), corner,
                    corner + new Vector2(0, i < 2 ? 26 : -26)
                }, 2.6f, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            }
            canvas.Ring(centre.x, centre.y, 96, 1.6f, new Color(Gold.r, Gold.g, Gold.b, 0.22f));
            // Wall ornaments
            foreach (var x in new[] { 90f, 610f })
                canvas.Polygon(Star(new Vector2(x, 520), 30, 12, 12), new Color(Gold.r, Gold.g, Gold.b, 0.22f));
            Border(canvas, new Color(Gold.r, Gold.g, Gold.b, 0.75f), 20, 2.6f);
            canvas.Save(Path("chapter-room"), 1024);
        }

        private static void Lamp()
        {
            var canvas = new ArtCanvas(160, 200, 3);
            var brass = new Color(0.78f, 0.62f, 0.32f, 1f);
            var dark = new Color(0.52f, 0.38f, 0.17f, 1f);
            canvas.SoftDisc(80, 28, 58, 20, new Color(0.2f, 0.15f, 0.08f, 0.35f));
            canvas.Polygon(Ellipse(new Vector2(80, 58), 56, 28, 24), dark);
            canvas.Polygon(Ellipse(new Vector2(80, 62), 52, 24, 24), brass);
            canvas.Polygon(Ellipse(new Vector2(74, 70), 34, 12, 20), new Color(0.95f, 0.85f, 0.62f, 0.85f));
            canvas.Disc(80, 58, 12, new Color(0.36f, 0.26f, 0.12f, 1f));
            canvas.Box(66, 86, 94, 104, dark);
            canvas.Polygon(new[] { new Vector2(80, 104), new Vector2(96, 140), new Vector2(80, 176), new Vector2(64, 140) }, new Color(1f, 0.86f, 0.48f, 0.95f));
            canvas.Polygon(new[] { new Vector2(80, 112), new Vector2(89, 140), new Vector2(80, 162), new Vector2(71, 140) }, new Color(1f, 0.97f, 0.82f, 1f));
            canvas.SoftDisc(80, 142, 34, 22, new Color(1f, 0.84f, 0.4f, 0.32f));
            canvas.Ring(80, 58, 40, 2f, new Color(0.96f, 0.88f, 0.68f, 0.75f));
            canvas.Save(Path("chapter-lamp"));
        }

        private static void FishScreen()
        {
            var canvas = new ArtCanvas(340, 240, 3);
            var centre = new Vector2(170, 120);
            var brass = new Color(0.80f, 0.65f, 0.36f, 1f);
            var brassDark = new Color(0.56f, 0.42f, 0.20f, 1f);
            // Hanging cord
            canvas.Line(new Vector2(170, 240), new Vector2(170, 208), 3.4f, new Color(0.36f, 0.28f, 0.16f, 0.85f));
            canvas.Disc(170, 205, 8, brassDark);
            // Body, tail, dorsal fin: the three pieces the optics uses as opaque surfaces.
            canvas.Polygon(Ellipse(centre, 104, 56, 22), brassDark);
            canvas.Polygon(Ellipse(centre + new Vector2(2, 3), 100, 52, 22), brass);
            canvas.Polygon(new[] { new Vector2(-96, 0) + centre, new Vector2(-160, 46) + centre, new Vector2(-160, -46) + centre }, brassDark);
            canvas.Polygon(new[] { new Vector2(-96, 0) + centre, new Vector2(-152, 38) + centre, new Vector2(-152, -38) + centre }, brass);
            canvas.Polygon(new[] { new Vector2(-4, 46) + centre, new Vector2(52, 54) + centre, new Vector2(10, 92) + centre }, brassDark);
            // Scale ornament and eye
            for (var i = 0; i < 3; i++)
                canvas.Ring(centre.x + 10 - i * 26, centre.y, 22 - i * 4, 1.6f, new Color(0.95f, 0.88f, 0.70f, 0.7f));
            canvas.Disc(centre.x + 58, centre.y + 12, 7, new Color(0.20f, 0.16f, 0.12f, 1f));
            canvas.Path(new[]
            {
                new Vector2(-70, 16) + centre, new Vector2(-20, 26) + centre, new Vector2(34, 10) + centre, new Vector2(88, 22) + centre
            }, 2.4f, new Color(0.96f, 0.90f, 0.72f, 0.55f));
            canvas.Save(Path("chapter-fish"));
        }

        // ---- level 2 ---------------------------------------------------------------------------

        private static void Workbench()
        {
            var canvas = new ArtCanvas(700, 800, 2);
            Paper(canvas, new Color(0.90f, 0.845f, 0.755f, 1f), 23);
            canvas.Box(0, 0, 700, 300, new Color(0.80f, 0.70f, 0.58f, 1f));
            for (var y = 40f; y < 300; y += 46f)
                canvas.Line(new Vector2(0, y), new Vector2(700, y + 14), 2.2f, new Color(0.55f, 0.44f, 0.33f, 0.18f));
            canvas.Box(0, 292, 700, 304, new Color(0.52f, 0.40f, 0.30f, 0.6f));
            canvas.Polygon(new[]
            {
                new Vector2(60, 300), new Vector2(640, 300), new Vector2(600, 30), new Vector2(100, 30)
            }, new Color(Sage.r, Sage.g, Sage.b, 0.35f));
            canvas.Path(new[] { new Vector2(60, 300), new Vector2(640, 300), new Vector2(600, 30), new Vector2(100, 30) }, 2.4f, new Color(0.42f, 0.34f, 0.26f, 0.4f), true);
            Border(canvas, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 20, 2.4f);
            canvas.Save(Path("chapter-workbench"), 1024);
        }

        private static ArtCanvas TileCanvas()
        {
            var canvas = new ArtCanvas(380, 380, 3);
            var centre = new Vector2(190, 190);
            canvas.Polygon(Ellipse(centre, 186, 186, 4, Mathf.PI / 4f), new Color(0.62f, 0.52f, 0.40f, 1f));
            canvas.Polygon(new[] { new Vector2(10, 10), new Vector2(370, 10), new Vector2(370, 370), new Vector2(10, 370) }, new Color(0.20f, 0.48f, 0.50f, 1f));
            canvas.Polygon(new[] { new Vector2(22, 22), new Vector2(358, 22), new Vector2(358, 358), new Vector2(22, 358) }, new Color(0.28f, 0.58f, 0.58f, 1f));
            canvas.Polygon(new[] { new Vector2(22, 22), new Vector2(358, 22), new Vector2(358, 358), new Vector2(22, 358) }, new Color(1f, 0.98f, 0.92f, 0.14f));
            canvas.Polygon(Star(centre, 168, 70, 12), new Color(0.94f, 0.90f, 0.80f, 0.95f));
            canvas.Path(Star(centre, 168, 70, 12), 3f, new Color(0.18f, 0.42f, 0.44f, 0.9f), true);
            canvas.Polygon(Star(centre, 96, 40, 8), new Color(0.24f, 0.52f, 0.53f, 0.9f));
            canvas.Polygon(Star(centre, 74, 30, 8), new Color(0.90f, 0.86f, 0.74f, 1f));
            foreach (var corner in new[] { new Vector2(70, 70), new Vector2(310, 70), new Vector2(310, 310), new Vector2(70, 310) })
            {
                canvas.Polygon(Star(corner, 34, 14, 6), new Color(0.92f, 0.88f, 0.78f, 0.9f));
                canvas.Disc(corner.x, corner.y, 8, new Color(0.72f, 0.42f, 0.30f, 0.9f));
            }
            // The answer glyph is integrated into the reconstructed medallion.
            var glyph = new ArtCanvas(128, 128, 3);
            Glyph(glyph, 3);
            return Blend(canvas, glyph, centre - new Vector2(64, 64), 0.92f);
        }

        private static ArtCanvas Blend(ArtCanvas target, ArtCanvas source, Vector2 at, float alpha)
        {
            var pixels = source.Bake();
            var scale = 1;
            for (var y = 0; y < source.Height; y++)
                for (var x = 0; x < source.Width; x++)
                {
                    var pixel = pixels[y * source.Width + x];
                    if (pixel.a == 0) continue;
                    var px = (int)(at.x * scale + x); var py = (int)(at.y * scale + y);
                    target.Disc(px + 0.5f, py + 0.5f, 0.75f, new Color32(pixel.r, pixel.g, pixel.b, (byte)(pixel.a * alpha)));
                }
            return target;
        }

        private static void TileAndFragments()
        {
            var tile = TileCanvas();
            tile.Save(Path("chapter-tile-ghost"));
            for (var quadrant = 0; quadrant < 4; quadrant++)
            {
                var x = quadrant % 2 == 0 ? 0 : 190;
                var y = quadrant < 2 ? 190 : 0;
                var fragment = tile.Extract(x, y, 190, 190);
                // Broken edges: a few irregular chips on the two cut sides.
                var seed = 71 + quadrant;
                var random = new System.Random(seed);
                for (var i = 0; i < 7; i++)
                {
                    var along = (float)random.NextDouble() * 190f;
                    var depth = 6f + (float)random.NextDouble() * 10f;
                    var cutX = quadrant % 2 == 0 ? 190f : 0f;
                    fragment.Disc(quadrant % 2 == 0 ? 190 - depth / 2 : depth / 2, along, depth / 2, new Color(0, 0, 0, 0));
                    var cutY = quadrant < 2 ? 0f : 190f;
                    fragment.Disc(along, quadrant < 2 ? depth / 2 : 190 - depth / 2, depth / 2 - 1f, new Color(0, 0, 0, 0));
                }
                fragment.Save(Path("chapter-tile-part-" + quadrant));
            }
        }

        // ---- level 3 ---------------------------------------------------------------------------

        private static void Courtyard()
        {
            var canvas = new ArtCanvas(700, 800, 2);
            Paper(canvas, new Color(0.80f, 0.78f, 0.68f, 1f), 37);
            canvas.Box(0, 0, 700, 210, new Color(0.66f, 0.61f, 0.50f, 1f));
            for (var x = 0f; x < 700; x += 84f)
                canvas.Line(new Vector2(x, 0), new Vector2(x + 12, 210), 2f, new Color(0.42f, 0.38f, 0.30f, 0.2f));
            for (var y = 40f; y < 800; y += 74f)
                canvas.Line(new Vector2(0, y), new Vector2(700, y - 6), 2.4f, new Color(0.40f, 0.36f, 0.28f, 0.18f));
            // Warm autumn light from above
            canvas.SoftDisc(560, 740, 260, 160, new Color(0.96f, 0.80f, 0.52f, 0.15f));
            // Stone inscription recess
            var centre = new Vector2(InscriptionCentre.x + 350, InscriptionCentre.y + 400);
            canvas.Box(centre.x - 220, centre.y - 118, centre.x + 220, centre.y + 118, new Color(0.58f, 0.55f, 0.46f, 1f));
            canvas.Box(centre.x - 208, centre.y - 106, centre.x + 208, centre.y + 106, new Color(0.68f, 0.65f, 0.55f, 1f));
            canvas.Path(new[]
            {
                new Vector2(centre.x - 208, centre.y - 106), new Vector2(centre.x + 208, centre.y - 106),
                new Vector2(centre.x + 208, centre.y + 106), new Vector2(centre.x - 208, centre.y + 106)
            }, 2.6f, new Color(0.36f, 0.33f, 0.26f, 0.6f), true);
            var glyphA = new ArtCanvas(128, 128, 2); Glyph(glyphA, 0);
            var glyphB = new ArtCanvas(128, 128, 2); Glyph(glyphB, 4);
            canvas = Blend(canvas, glyphA, centre + new Vector2(-108, -64), 0.55f);
            canvas = Blend(canvas, glyphB, centre + new Vector2(-20, -64), 0.55f);
            Border(canvas, new Color(Gold.r, Gold.g, Gold.b, 0.65f), 20, 2.4f);
            canvas.Save(Path("chapter-courtyard"), 1024);
        }

        private static void Inscription()
        {
            var canvas = new ArtCanvas(440, 240, 3);
            canvas.Box(6, 6, 434, 234, new Color(0.52f, 0.49f, 0.40f, 1f));
            canvas.Box(16, 16, 424, 224, new Color(0.66f, 0.63f, 0.53f, 1f));
            var glyphA = new ArtCanvas(128, 128, 3); Glyph(glyphA, 0);
            var glyphB = new ArtCanvas(128, 128, 3); Glyph(glyphB, 4);
            canvas = Blend(canvas, glyphA, new Vector2(78, 56), 0.95f);
            canvas = Blend(canvas, glyphB, new Vector2(232, 56), 0.95f);
            canvas.Path(new[] { new Vector2(24, 24), new Vector2(416, 24), new Vector2(416, 216), new Vector2(24, 216) }, 2.6f, new Color(0.34f, 0.31f, 0.24f, 0.55f), true);
            canvas.Grain(0.03f, 91);
            canvas.Save(Path("chapter-inscription"));
        }

        private static void Leaf(ArtCanvas canvas, Color color, Color vein, float size)
        {
            var centre = new Vector2(canvas.Width / 2f, canvas.Height / 2f);
            canvas.Polygon(new[]
            {
                centre + new Vector2(-size, 0), centre + new Vector2(-size * 0.32f, size * 0.42f),
                centre + new Vector2(size * 0.86f, 0), centre + new Vector2(-size * 0.32f, -size * 0.42f)
            }, color);
            canvas.Polygon(new[]
            {
                centre + new Vector2(-size * 0.9f, 0), centre + new Vector2(-size * 0.3f, size * 0.34f),
                centre + new Vector2(size * 0.7f, 0), centre + new Vector2(-size * 0.3f, -size * 0.34f)
            }, new Color(1f, 1f, 1f, 0.10f));
            canvas.Line(centre + new Vector2(-size, 0), centre + new Vector2(size * 0.9f, 0), 1.8f, vein);
            for (var i = 1; i <= 4; i++)
            {
                var x = -size * 0.5f + size * 0.36f * i;
                canvas.Line(centre + new Vector2(x, 0), centre + new Vector2(x + size * 0.2f, size * 0.24f), 1.2f, new Color(vein.r, vein.g, vein.b, vein.a * 0.7f));
                canvas.Line(centre + new Vector2(x, 0), centre + new Vector2(x + size * 0.2f, -size * 0.24f), 1.2f, new Color(vein.r, vein.g, vein.b, vein.a * 0.7f));
            }
        }

        private static void Leaves()
        {
            var colours = new[]
            {
                new Color(0.80f, 0.52f, 0.24f, 1f), new Color(0.66f, 0.38f, 0.29f, 1f), new Color(0.55f, 0.51f, 0.32f, 1f)
            };
            for (var i = 0; i < colours.Length; i++)
            {
                var canvas = new ArtCanvas(120, 90, 3);
                canvas.SoftDisc(60, 32, 46, 12, new Color(0.2f, 0.16f, 0.1f, 0.22f));
                Leaf(canvas, colours[i], new Color(0.30f, 0.24f, 0.14f, 0.75f), 40f);
                canvas.Save(Path("chapter-leaf-" + i));
            }
        }

        private static void Fan()
        {
            var canvas = new ArtCanvas(200, 200, 3);
            var pivot = new Vector2(100, 44);
            for (var i = 0; i < 9; i++)
            {
                var angle = Mathf.Lerp(-160f, -20f, i / 8f) * Mathf.Deg2Rad;
                var tip = pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 134f;
                canvas.Line(pivot, tip, 2.2f, new Color(0.42f, 0.28f, 0.14f, 0.85f));
            }
            canvas.Polygon(new[]
            {
                pivot + new Vector2(-132, 6), pivot + new Vector2(0, 148), pivot + new Vector2(132, 6), pivot
            }, new Color(0.86f, 0.72f, 0.44f, 0.9f));
            canvas.Path(new[]
            {
                pivot + new Vector2(-132, 6), pivot + new Vector2(0, 148), pivot + new Vector2(132, 6)
            }, 3f, new Color(0.52f, 0.34f, 0.16f, 0.9f));
            for (var i = 0; i < 13; i++)
            {
                var t = i / 12f;
                canvas.Disc(Mathf.Lerp(pivot.x - 116, pivot.x + 116, t), pivot.y + 12 + Mathf.Sin(t * Mathf.PI) * 92f, 4f, new Color(Terracotta.r, Terracotta.g, Terracotta.b, 0.75f));
            }
            canvas.Box(pivot.x - 11, 8, pivot.x + 11, 52, new Color(0.46f, 0.30f, 0.15f, 1f));
            canvas.Disc(pivot.x, 14, 11, new Color(0.78f, 0.62f, 0.32f, 1f));
            canvas.Save(Path("chapter-fan"));
        }

        // ---- level 4 ---------------------------------------------------------------------------

        private static void Orosi()
        {
            var canvas = new ArtCanvas(700, 800, 2);
            Paper(canvas, new Color(0.16f, 0.20f, 0.28f, 1f), 59, 0.025f);
            canvas.Wash(0, 0, 700, 800, new Color(0.10f, 0.13f, 0.20f, 1f), new Color(0.22f, 0.26f, 0.34f, 1f));
            // Wooden lattice window
            canvas.Box(150, 300, 550, 740, new Color(0.42f, 0.30f, 0.19f, 1f));
            canvas.Box(172, 322, 528, 718, new Color(0.55f, 0.42f, 0.26f, 1f));
            var glassColours = new[] { Turquoise, Terracotta, Gold, Sage };
            for (var i = 0; i < 4; i++)
            {
                var rect = new Rect(180 + (i % 2) * 174, 330 + (i / 2) * 196, 166, 188);
                canvas.Box(rect.xMin, rect.yMin, rect.xMax, rect.yMax, new Color(glassColours[i].r, glassColours[i].g, glassColours[i].b, 0.75f));
                canvas.SoftDisc(rect.center.x, rect.center.y, 70, 40, new Color(1f, 0.96f, 0.86f, 0.18f));
            }
            for (var x = 180f; x <= 528; x += 58f) canvas.Line(new Vector2(x, 322), new Vector2(x + 26, 718), 3.4f, new Color(0.34f, 0.24f, 0.14f, 0.95f));
            for (var y = 330f; y <= 718; y += 56f) canvas.Line(new Vector2(172, y), new Vector2(528, y - 18), 3.4f, new Color(0.34f, 0.24f, 0.14f, 0.95f));
            canvas.Path(new[] { new Vector2(150, 300), new Vector2(550, 300), new Vector2(550, 740), new Vector2(150, 740) }, 6f, new Color(0.30f, 0.21f, 0.12f, 1f), true);
            // Floor and panel below the window
            canvas.Box(0, 0, 700, 250, new Color(0.20f, 0.24f, 0.30f, 1f));
            canvas.Box(60, 60, 640, 232, new Color(0.26f, 0.31f, 0.38f, 1f));
            canvas.Path(new[] { new Vector2(60, 60), new Vector2(640, 60), new Vector2(640, 232), new Vector2(60, 232) }, 3f, new Color(Gold.r, Gold.g, Gold.b, 0.5f), true);
            Border(canvas, new Color(Gold.r, Gold.g, Gold.b, 0.5f), 20, 2.4f);
            canvas.Save(Path("chapter-orosi"), 1024);
        }

        private static void GlassPanel(Color tint, string name, int emblem)
        {
            var canvas = new ArtCanvas(140, 180, 3);
            canvas.Box(10, 10, 130, 170, new Color(0.30f, 0.22f, 0.13f, 1f));
            canvas.Box(18, 18, 122, 162, new Color(tint.r, tint.g, tint.b, 0.55f));
            canvas.Box(18, 18, 122, 162, new Color(1f, 1f, 1f, 0.12f));
            canvas.SoftDisc(46, 132, 34, 20, new Color(1f, 1f, 1f, 0.22f));
            if (emblem == 0) canvas.Polygon(Star(new Vector2(70, 90), 30, 12, 8), new Color(0.98f, 0.94f, 0.84f, 0.55f));
            else
            {
                canvas.Path(new[]
                {
                    new Vector2(46, 90), new Vector2(64, 116), new Vector2(96, 116), new Vector2(112, 90),
                    new Vector2(96, 64), new Vector2(64, 64)
                }, 3f, new Color(0.98f, 0.94f, 0.84f, 0.55f), true);
            }
            canvas.Path(new[] { new Vector2(10, 10), new Vector2(130, 10), new Vector2(130, 170), new Vector2(10, 170) }, 3.4f, new Color(0.92f, 0.80f, 0.56f, 0.95f), true);
            canvas.Save(Path(name));
        }

        private static void GlassPanels()
        {
            GlassPanel(new Color(1f, 1f, 0.15f), "chapter-glass-amber", 0);
            GlassPanel(new Color(0.20f, 1f, 0.60f), "chapter-glass-turquoise", 1);
            GlassPanel(new Color(1f, 0.35f, 0.45f), "chapter-glass-rose", 1);
            GlassPanel(new Color(0.35f, 0.40f, 1f), "chapter-glass-indigo", 0);
        }

        private static void Mirror()
        {
            var canvas = new ArtCanvas(180, 40, 3);
            canvas.Box(6, 8, 174, 32, new Color(0.34f, 0.24f, 0.13f, 1f));
            canvas.Box(12, 13, 168, 27, new Color(0.80f, 0.86f, 0.88f, 1f));
            canvas.Box(12, 21, 168, 27, new Color(0.96f, 0.98f, 1f, 0.9f));
            canvas.Line(new Vector2(20, 17), new Vector2(160, 17), 1.2f, new Color(0.52f, 0.58f, 0.62f, 0.8f));
            canvas.Save(Path("chapter-mirror"));
        }

        private static void Rosette()
        {
            var canvas = new ArtCanvas(200, 200, 3);
            var centre = new Vector2(100, 100);
            canvas.Disc(100, 100, 82, new Color(0.28f, 0.22f, 0.15f, 1f));
            canvas.Disc(100, 100, 74, new Color(0.62f, 0.50f, 0.30f, 1f));
            canvas.Polygon(Star(centre, 66, 26, 12), new Color(0.90f, 0.85f, 0.72f, 0.9f));
            canvas.Polygon(Star(centre, 40, 16, 8), new Color(0.24f, 0.46f, 0.48f, 0.9f));
            canvas.Ring(100, 100, 26, 2.4f, new Color(0.94f, 0.90f, 0.78f, 0.85f));
            canvas.Disc(100, 100, 12, new Color(0.96f, 0.93f, 0.84f, 0.95f));
            canvas.Save(Path("chapter-rosette"));
        }

        private static void SocketPlate()
        {
            var canvas = new ArtCanvas(160, 180, 3);
            canvas.Box(8, 8, 152, 172, new Color(0.44f, 0.32f, 0.18f, 1f));
            canvas.Box(16, 16, 144, 164, new Color(0.58f, 0.44f, 0.26f, 1f));
            canvas.Box(22, 22, 138, 158, new Color(0.20f, 0.26f, 0.30f, 0.55f));
            canvas.Path(new[] { new Vector2(22, 22), new Vector2(138, 22), new Vector2(138, 158), new Vector2(22, 158) }, 2.6f, new Color(0.94f, 0.86f, 0.66f, 0.85f), true);
            canvas.Polygon(Star(new Vector2(80, 90), 26, 11, 8), new Color(0.94f, 0.86f, 0.66f, 0.45f));
            canvas.Save(Path("chapter-slot"));
        }

        // ---- level 5 ---------------------------------------------------------------------------

        private static void Cistern()
        {
            var canvas = new ArtCanvas(700, 800, 2);
            Paper(canvas, new Color(0.30f, 0.34f, 0.36f, 1f), 97, 0.028f);
            canvas.Wash(0, 0, 700, 800, new Color(0.22f, 0.26f, 0.28f, 1f), new Color(0.34f, 0.38f, 0.40f, 1f));
            // Barrel vault
            for (var i = 0; i < 2; i++)
            {
                var y = 520f + i * 90f;
                canvas.Polygon(new[]
                {
                    new Vector2(40, y), new Vector2(40, y + 78), new Vector2(350, y + 128), new Vector2(660, y + 78), new Vector2(660, y)
                }, new Color(0.26f + i * 0.03f, 0.30f + i * 0.03f, 0.32f + i * 0.03f, 1f));
                canvas.Path(new[]
                {
                    new Vector2(40, y), new Vector2(40, y + 78), new Vector2(350, y + 128), new Vector2(660, y + 78), new Vector2(660, y)
                }, 2.6f, new Color(0.16f, 0.19f, 0.20f, 0.9f));
            }
            canvas.Box(0, 0, 700, 210, new Color(0.34f, 0.32f, 0.30f, 1f));
            for (var x = 0f; x < 700; x += 70f)
                canvas.Line(new Vector2(x, 0), new Vector2(x + 16, 210), 2f, new Color(0.20f, 0.19f, 0.17f, 0.35f));
            canvas.Box(0, 205, 700, 216, new Color(0.16f, 0.16f, 0.15f, 0.5f));
            // Brass pipe along the wall
            canvas.Line(new Vector2(20, 452), new Vector2(680, 452), 10f, new Color(0.62f, 0.48f, 0.24f, 1f));
            canvas.Line(new Vector2(20, 456), new Vector2(680, 456), 3f, new Color(0.84f, 0.70f, 0.42f, 1f));
            foreach (var x in new[] { 120f, 350f, 580f })
            {
                canvas.Disc(x, 452, 14, new Color(0.52f, 0.40f, 0.20f, 1f));
                canvas.Ring(x, 452, 9, 2f, new Color(0.86f, 0.72f, 0.44f, 1f));
            }
            canvas.SoftDisc(350, 620, 240, 140, new Color(0.90f, 0.86f, 0.70f, 0.10f));
            Border(canvas, new Color(Gold.r, Gold.g, Gold.b, 0.35f), 20, 2.2f);
            canvas.Save(Path("chapter-cistern"), 1024);
        }

        private static void Vessel(int width, int height, string name, Color stone)
        {
            var canvas = new ArtCanvas(width, height, 3);
            var w = (float)width; var h = (float)height;
            var body = new[]
            {
                new Vector2(16, 14), new Vector2(w - 16, 14), new Vector2(w - 6, h * 0.62f),
                new Vector2(w - 26, h - 10), new Vector2(26, h - 10), new Vector2(6, h * 0.62f)
            };
            canvas.Polygon(body, stone);
            canvas.Polygon(new[]
            {
                new Vector2(16, 14), new Vector2(34, 14), new Vector2(30, h - 10), new Vector2(26, h - 10)
            }, new Color(1f, 1f, 1f, 0.14f));
            // Interior opening, transparent so the committed water fill shows through.
            canvas.Polygon(new[]
            {
                new Vector2(22, 22), new Vector2(w - 22, 22), new Vector2(w - 16, h * 0.62f),
                new Vector2(w - 30, h - 18), new Vector2(30, h - 18), new Vector2(16, h * 0.62f)
            }, new Color(0, 0, 0, 0));
            canvas.Path(body, 3f, new Color(0.16f, 0.15f, 0.13f, 0.85f), true);
            canvas.Path(new[] { new Vector2(20, h - 12), new Vector2(w - 20, h - 12) }, 5f, new Color(0.74f, 0.58f, 0.30f, 1f));
            for (var i = 0; i < 3; i++)
                canvas.Path(new[]
                {
                    new Vector2(34, 40 + i * 26), new Vector2(w * 0.5f, 52 + i * 26), new Vector2(w - 34, 40 + i * 26)
                }, 1.6f, new Color(0.16f, 0.15f, 0.13f, 0.24f));
            canvas.Save(Path(name));
        }

        private static void Vessels()
        {
            Vessel(280, 360, "chapter-vessel-large", new Color(0.52f, 0.50f, 0.44f, 1f));
            Vessel(240, 300, "chapter-vessel-small", new Color(0.58f, 0.52f, 0.42f, 1f));
        }

        private static void Valve()
        {
            var canvas = new ArtCanvas(130, 130, 3);
            var centre = new Vector2(65, 65);
            canvas.SoftDisc(65, 40, 46, 12, new Color(0.1f, 0.1f, 0.1f, 0.3f));
            canvas.Ring(65, 65, 46, 8f, new Color(0.62f, 0.48f, 0.24f, 1f));
            for (var i = 0; i < 6; i++)
            {
                var angle = i * Mathf.PI / 3f;
                canvas.Line(centre, centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 42f, 5f, new Color(0.70f, 0.56f, 0.30f, 1f));
            }
            canvas.Disc(65, 65, 14, new Color(0.84f, 0.70f, 0.42f, 1f));
            canvas.Disc(65, 65, 6, new Color(0.32f, 0.24f, 0.12f, 1f));
            canvas.Save(Path("chapter-valve"));
        }

        private static void Float()
        {
            var canvas = new ArtCanvas(130, 130, 3);
            var centre = new Vector2(65, 65);
            canvas.Polygon(new[]
            {
                centre + new Vector2(-52, 0), centre + new Vector2(-20, 26), centre + new Vector2(46, 12),
                centre + new Vector2(52, -6), centre + new Vector2(-14, -26)
            }, new Color(0.56f, 0.42f, 0.24f, 1f));
            canvas.Polygon(new[]
            {
                centre + new Vector2(-44, 2), centre + new Vector2(-18, 20), centre + new Vector2(40, 8),
                centre + new Vector2(44, -2), centre + new Vector2(-12, -18)
            }, new Color(0.72f, 0.56f, 0.32f, 1f));
            canvas.Path(new[]
            {
                centre + new Vector2(-44, 2), centre + new Vector2(-18, 20), centre + new Vector2(40, 8),
                centre + new Vector2(44, -2), centre + new Vector2(-12, -18)
            }, 2.2f, new Color(0.34f, 0.24f, 0.12f, 0.85f), true);
            canvas.Disc(centre.x + 6, centre.y + 4, 6, new Color(0.92f, 0.84f, 0.62f, 1f));
            for (var i = 0; i < 3; i++)
                canvas.Line(centre + new Vector2(-30 + i * 22, -6), centre + new Vector2(-24 + i * 22, 12), 1.6f, new Color(0.34f, 0.24f, 0.12f, 0.5f));
            canvas.Save(Path("chapter-float"));
        }
    }
}
