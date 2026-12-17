using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Naghsh.Editor
{
    // Small software rasteriser for original, dependency-free chapter art. Shapes are sampled on a
    // supersampled grid and box-filtered down, so every asset is antialiased without external tools
    // or third-party packages. Coordinates are pixels from the bottom-left, y up.
    internal sealed class ArtCanvas
    {
        private readonly int width, height, scale, sw, sh;
        private readonly float[] pixels;

        public int Width => width;
        public int Height => height;

        public ArtCanvas(int width, int height, int supersample = 3)
        {
            this.width = Mathf.Max(1, width); this.height = Mathf.Max(1, height);
            scale = Mathf.Clamp(supersample, 1, 4);
            sw = this.width * scale; sh = this.height * scale;
            pixels = new float[sw * sh * 4];
        }

        public void Fill(Color c)
        {
            for (var i = 0; i < pixels.Length; i += 4)
            { pixels[i] = c.r; pixels[i + 1] = c.g; pixels[i + 2] = c.b; pixels[i + 3] = c.a; }
        }

        private void Blend(int index, Color c)
        {
            var sa = c.a; if (sa <= 0f) return;
            var da = pixels[index + 3];
            var outA = sa + da * (1f - sa);
            if (outA <= 0.0001f) { pixels[index] = pixels[index + 1] = pixels[index + 2] = pixels[index + 3] = 0f; return; }
            var keep = da * (1f - sa);
            pixels[index] = (c.r * sa + pixels[index] * keep) / outA;
            pixels[index + 1] = (c.g * sa + pixels[index + 1] * keep) / outA;
            pixels[index + 2] = (c.b * sa + pixels[index + 2] * keep) / outA;
            pixels[index + 3] = outA;
        }

        private void Paint(float x0, float y0, float x1, float y1, Func<float, float, float> coverage, Color c)
        {
            if (c.a <= 0f) return;
            var sx0 = Mathf.Clamp(Mathf.FloorToInt(x0 * scale), 0, sw - 1);
            var sx1 = Mathf.Clamp(Mathf.CeilToInt(x1 * scale), 0, sw - 1);
            var sy0 = Mathf.Clamp(Mathf.FloorToInt(y0 * scale), 0, sh - 1);
            var sy1 = Mathf.Clamp(Mathf.CeilToInt(y1 * scale), 0, sh - 1);
            for (var sy = sy0; sy <= sy1; sy++)
            {
                var fy = (sy + .5f) / scale;
                for (var sx = sx0; sx <= sx1; sx++)
                {
                    var fx = (sx + .5f) / scale;
                    var k = coverage(fx, fy); if (k <= 0f) continue;
                    Blend((sy * sw + sx) * 4, new Color(c.r, c.g, c.b, c.a * Mathf.Min(1f, k)));
                }
            }
        }

        public void Box(float x0, float y0, float x1, float y1, Color c)
        {
            Paint(x0, y0, x1, y1, (x, y) => x >= x0 && x <= x1 && y >= y0 && y <= y1 ? 1f : 0f, c);
        }

        public void Disc(float cx, float cy, float radius, Color c)
        {
            Paint(cx - radius - 1, cy - radius - 1, cx + radius + 1, cy + radius + 1,
                (x, y) => { var d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); return d <= radius ? 1f : 0f; }, c);
        }

        public void SoftDisc(float cx, float cy, float radius, float feather, Color c)
        {
            Paint(cx - radius - feather, cy - radius - feather, cx + radius + feather, cy + radius + feather,
                (x, y) =>
                {
                    var d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    return Mathf.Clamp01((radius + feather - d) / Mathf.Max(0.0001f, feather));
                }, c);
        }

        public void Ring(float cx, float cy, float radius, float thickness, Color c)
        {
            var outer = radius + thickness / 2f;
            Paint(cx - outer - 1, cy - outer - 1, cx + outer + 1, cy + outer + 1,
                (x, y) => { var d = Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius); return d <= thickness / 2f ? 1f : 0f; }, c);
        }

        public void Line(Vector2 a, Vector2 b, float thickness, Color c)
        {
            var minX = Mathf.Min(a.x, b.x) - thickness; var maxX = Mathf.Max(a.x, b.x) + thickness;
            var minY = Mathf.Min(a.y, b.y) - thickness; var maxY = Mathf.Max(a.y, b.y) + thickness;
            var edge = b - a; var length = edge.sqrMagnitude;
            Paint(minX, minY, maxX, maxY, (x, y) =>
            {
                var p = new Vector2(x, y);
                var t = length < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, edge) / length);
                var projection = a + edge * t;
                return (p - projection).magnitude <= thickness / 2f ? 1f : 0f;
            }, c);
        }

        public void Path(Vector2[] points, float thickness, Color c, bool closed = false)
        {
            for (var i = 0; i < points.Length - (closed ? 0 : 1); i++)
                Line(points[i], points[(i + 1) % points.Length], thickness, c);
        }

        private static bool Inside(Vector2[] polygon, float x, float y)
        {
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if ((polygon[i].y > y) == (polygon[j].y > y)) continue;
                if (x < (polygon[j].x - polygon[i].x) * (y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x) inside = !inside;
            }
            return inside;
        }

        public void Polygon(Vector2[] points, Color c)
        {
            if (points == null || points.Length < 3) return;
            var minX = points[0].x; var maxX = points[0].x; var minY = points[0].y; var maxY = points[0].y;
            for (var i = 1; i < points.Length; i++)
            {
                minX = Mathf.Min(minX, points[i].x); maxX = Mathf.Max(maxX, points[i].x);
                minY = Mathf.Min(minY, points[i].y); maxY = Mathf.Max(maxY, points[i].y);
            }
            Paint(minX, minY, maxX, maxY, (x, y) => Inside(points, x, y) ? 1f : 0f, c);
        }

        // Vertical wash from the bottom color to the top color across a rectangle.
        public void Wash(float x0, float y0, float x1, float y1, Color bottom, Color top)
        {
            var sy0 = Mathf.Clamp(Mathf.FloorToInt(y0 * scale), 0, sh - 1);
            var sy1 = Mathf.Clamp(Mathf.CeilToInt(y1 * scale), 0, sh - 1);
            var sx0 = Mathf.Clamp(Mathf.FloorToInt(x0 * scale), 0, sw - 1);
            var sx1 = Mathf.Clamp(Mathf.CeilToInt(x1 * scale), 0, sw - 1);
            for (var sy = sy0; sy <= sy1; sy++)
            {
                var fy = (sy + .5f) / scale;
                var t = Mathf.Clamp01((fy - y0) / Mathf.Max(0.0001f, y1 - y0));
                var c = Color.Lerp(bottom, top, t);
                for (var sx = sx0; sx <= sx1; sx++)
                {
                    var fx = (sx + .5f) / scale;
                    if (fx < x0 || fx > x1) continue;
                    Blend((sy * sw + sx) * 4, c);
                }
            }
        }

        public void Grain(float amount, int seed)
        {
            var random = new System.Random(seed);
            for (var y = 0; y < sh; y++)
                for (var x = 0; x < sw; x++)
                {
                    var index = (y * sw + x) * 4;
                    if (pixels[index + 3] <= 0.01f) continue;
                    var n = (float)(random.NextDouble() - 0.5) * amount;
                    pixels[index] = Mathf.Clamp01(pixels[index] + n);
                    pixels[index + 1] = Mathf.Clamp01(pixels[index + 1] + n);
                    pixels[index + 2] = Mathf.Clamp01(pixels[index + 2] + n);
                }
        }

        public void Vignette(float strength)
        {
            var cx = sw * 0.5f; var cy = sh * 0.5f; var max = Mathf.Sqrt(cx * cx + cy * cy);
            for (var y = 0; y < sh; y++)
                for (var x = 0; x < sw; x++)
                {
                    var index = (y * sw + x) * 4;
                    if (pixels[index + 3] <= 0.01f) continue;
                    var d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / max;
                    var k = 1f - strength * d * d;
                    pixels[index] *= k; pixels[index + 1] *= k; pixels[index + 2] *= k;
                }
        }

        // Copies a final-space region as a new canvas, keeping supersampled detail.
        public ArtCanvas Extract(int x, int y, int w, int h)
        {
            var copy = new ArtCanvas(w, h, scale);
            for (var sy = 0; sy < copy.sh; sy++)
                for (var sx = 0; sx < copy.sw; sx++)
                {
                    var sourceX = x * scale + sx; var sourceY = y * scale + sy;
                    if (sourceX < 0 || sourceX >= sw || sourceY < 0 || sourceY >= sh) continue;
                    var from = (sourceY * sw + sourceX) * 4; var to = (sy * copy.sw + sx) * 4;
                    for (var c = 0; c < 4; c++) copy.pixels[to + c] = pixels[from + c];
                }
            return copy;
        }

        public Color32[] Bake()
        {
            var result = new Color32[width * height];
            var samples = scale * scale;
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var ar = 0f; var ag = 0f; var ab = 0f; var aa = 0f;
                    for (var sy = 0; sy < scale; sy++)
                        for (var sx = 0; sx < scale; sx++)
                        {
                            var index = ((y * scale + sy) * sw + (x * scale + sx)) * 4;
                            var a = pixels[index + 3]; if (a <= 0f) continue;
                            ar += pixels[index] * a; ag += pixels[index + 1] * a; ab += pixels[index + 2] * a; aa += a;
                        }
                    if (aa <= 1e-5f) { result[y * width + x] = new Color32(0, 0, 0, 0); continue; }
                    result[y * width + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(ar / aa * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(ag / aa * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(ab / aa * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(aa / samples * 255f), 0, 255));
                }
            return result;
        }

        public void Save(string path, int maxSize = 2048)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(Bake());
            texture.Apply(false, false);
            var directory = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture importer for " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
