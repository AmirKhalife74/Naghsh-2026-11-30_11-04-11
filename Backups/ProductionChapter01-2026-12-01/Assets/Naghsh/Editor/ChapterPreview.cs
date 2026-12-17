using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using UnityEditor;
using UnityEngine;

namespace Naghsh.Editor
{
    // Composites the authored chapter assets into one portrait preview per production level so the
    // chapter can be reviewed without a running device. This is an asset composite of the same
    // positions, sizes and rotations the runtime uses; it is not a rendered gameplay capture.
    public static class ChapterPreview
    {
        private const string OutputRoot = "Docs/Preview/";
        private const int Width = 720, Height = 1280;

        [MenuItem("Naghsh/Export Chapter Previews")]
        public static void Export()
        {
            Directory.CreateDirectory(OutputRoot);
            var ids = new[] { "chapter-01-shadow", "chapter-02-tile", "chapter-03-wind", "chapter-04-orosi", "chapter-05-cistern" };
            for (var i = 0; i < ids.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>("Assets/Naghsh/Content/Levels/" + ids[i] + ".asset");
                if (asset == null) { Debug.Log("NAGHSH preview: missing " + ids[i]); continue; }
                var definition = asset.CreateDefinition();
                var bindings = asset.CreateBindings();
                var canvas = new Color[Width * Height];
                // Page background wash.
                for (var y = 0; y < Height; y++)
                    for (var x = 0; x < Width; x++)
                    {
                        var t = y / (float)(Height - 1);
                        canvas[y * Width + x] = Color.Lerp(new Color(.949f, .925f, .855f), new Color(.886f, .855f, .788f), t);
                    }
                var viewportHeight = Height * 0.59f;
                var unitsToPixels = viewportHeight / 800f;
                foreach (var entity in definition.Entities)
                {
                    if (!entity.InitiallyVisible) continue;
                    if (!bindings.TryGetValue(entity.AssetId, out var prefab) || prefab == null) continue;
                    var image = prefab.GetComponent<UnityEngine.UI.Image>();
                    if (image == null || image.sprite == null) continue;
                    var pixels = Load(image.sprite.texture);
                    if (pixels == null) continue;
                    var w = image.sprite.texture.width; var h = image.sprite.texture.height;
                    var targetW = entity.Width * unitsToPixels; var targetH = entity.Height * unitsToPixels;
                    var cx = (int)Math.Round(Width * 0.5f + entity.X * unitsToPixels);
                    var cy = (int)Math.Round(Height * 0.5f + (viewportHeight / unitsToPixels * 0.5f - 400f) * unitsToPixels + entity.Y * unitsToPixels - (Height - viewportHeight) * 0.35f);
                    Paint(canvas, pixels, w, h, cx, cy, targetW, targetH, entity.Rotation, image.color);
                }
                Write(canvas, OutputRoot + ids[i] + ".png");
                Debug.Log("NAGHSH preview written for " + ids[i]);
            }
            AssetDatabase.Refresh();
        }

        private static Color[] Load(Texture texture)
        {
            var path = AssetDatabase.GetAssetPath(texture);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var png = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!png.LoadImage(File.ReadAllBytes(path))) return null;
            var pixels = png.GetPixels();
            UnityEngine.Object.DestroyImmediate(png);
            return pixels;
        }

        private static void Paint(Color[] canvas, Color[] sprite, int sw, int sh, int cx, int cy, float width, float height, float angle, Color tint)
        {
            var radians = angle * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians); var sin = Mathf.Sin(radians);
            var halfW = width / 2f; var halfH = height / 2f;
            var reach = Mathf.CeilToInt(Mathf.Max(halfW, halfH) * 2f + 2f);
            for (var y = cy - reach; y <= cy + reach; y++)
            {
                if (y < 0 || y >= Height) continue;
                for (var x = cx - reach; x <= cx + reach; x++)
                {
                    if (x < 0 || x >= Width) continue;
                    var dx = x + .5f - cx; var dy = y + .5f - cy;
                    var lx = dx * cos + dy * sin + halfW;
                    var ly = -dx * sin + dy * cos + halfH;
                    if (lx < 0 || ly < 0 || lx >= width || ly >= height) continue;
                    var u = lx / width; var v = ly / height;
                    var sx = Mathf.Clamp(Mathf.FloorToInt(u * sw), 0, sw - 1);
                    var sy = Mathf.Clamp(Mathf.FloorToInt(v * sh), 0, sh - 1);
                    var source = sprite[sy * sw + sx];
                    var alpha = source.a * tint.a;
                    if (alpha <= 0.002f) continue;
                    var index = y * Width + x;
                    canvas[index] = Color.Lerp(canvas[index], new Color(source.r * tint.r, source.g * tint.g, source.b * tint.b), alpha);
                }
            }
        }

        private static void Write(Color[] canvas, string path)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(canvas); texture.Apply(false, false);
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
