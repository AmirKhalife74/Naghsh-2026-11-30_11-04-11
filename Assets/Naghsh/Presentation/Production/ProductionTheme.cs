using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Presentation
{
    // Chapter-wide palette and small UI factory. Everything is built in code so the shared
    // gameplay scene stays free of per-level UI, and aspect ratios are handled with anchors.
    public static class ProductionTheme
    {
        public static readonly Color Turquoise = new Color(0.157f, 0.490f, 0.502f);
        public static readonly Color Indigo = new Color(0.133f, 0.208f, 0.294f);
        public static readonly Color Ivory = new Color(0.910f, 0.875f, 0.796f);
        public static readonly Color Gold = new Color(0.741f, 0.596f, 0.357f);
        public static readonly Color Terracotta = new Color(0.651f, 0.373f, 0.286f);
        public static readonly Color Sage = new Color(0.471f, 0.545f, 0.439f);
        public static readonly Color Charcoal = new Color(0.157f, 0.208f, 0.200f);
        public static readonly Color Parchment = new Color(0.949f, 0.925f, 0.855f);

        private static Font font;
        private static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
        private static Sprite circle;
        public static Font Font
        {
            get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; }
        }

        // White rounded-rectangle sprite with a 9-slice border, generated once per radius.
        public static Sprite Rounded(int radius, int size = 64)
        {
            if (rounded.TryGetValue(radius, out var cached) && cached != null) return cached;
            radius = Mathf.Clamp(radius, 1, size / 2 - 1);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Naghsh Rounded " + radius };
            texture.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[size * size];
            var r = (float)radius;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
                    var dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = Mathf.Clamp01(r - distance + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            texture.SetPixels32(pixels); texture.Apply(false, false);
            var border = new Vector4(radius + 1, radius + 1, radius + 1, radius + 1);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
            sprite.name = "Naghsh Rounded " + radius; sprite.hideFlags = HideFlags.DontSave;
            rounded[radius] = sprite; return sprite;
        }

        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int size = 96;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Naghsh Circle" };
                texture.hideFlags = HideFlags.DontSave;
                var pixels = new Color32[size * size];
                var centre = (size - 1) * 0.5f; var radius = centre - 1;
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                    {
                        var distance = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre));
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - distance + 0.5f) * 255));
                    }
                texture.SetPixels32(pixels); texture.Apply(false, false);
                circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                circle.name = "Naghsh Circle"; circle.hideFlags = HideFlags.DontSave; return circle;
            }
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one;
            return rect;
        }

        public static RectTransform Anchor(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Node(name, parent); rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1); return rect;
        }

        public static Image Plate(Transform parent, string name, Color color, int radius = 14, bool raycast = true)
        {
            var rect = Node(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Rounded(radius); image.type = Image.Type.Sliced; image.color = color; image.raycastTarget = raycast;
            return image;
        }

        public static Image Art(Transform parent, string name, Sprite sprite, Color tint, bool raycast = false)
        {
            var rect = Node(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = tint; image.preserveAspect = true; image.raycastTarget = raycast;
            return image;
        }

        public static Text Label(Transform parent, string name, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool wrap = false)
        {
            var rect = Node(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Font; text.fontSize = size; text.color = color; text.text = value;
            text.alignment = alignment; text.raycastTarget = false; text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate; text.supportRichText = false;
            return text;
        }

        public static Button Button(Transform parent, string name, string caption, Color background, Color textColor, int fontSize = 26)
        {
            var plate = Plate(parent, name, background, 16);
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f); colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f); colors.fadeDuration = 0.06f;
            button.colors = colors;
            var label = Label(plate.transform, "Label", caption, fontSize, textColor, TextAnchor.MiddleCenter, true);
            var labelRect = (RectTransform)label.transform;
            labelRect.offsetMin = new Vector2(6, 2); labelRect.offsetMax = new Vector2(-6, -2);
            return button;
        }

        public static void SetRaycast(Graphic graphic, bool value) { if (graphic != null) graphic.raycastTarget = value; }

        // Illustrative roman numerals keep the level marker language-neutral and archivable.
        public static string Numeral(int index)
        {
            switch (index)
            {
                case 0: return "I"; case 1: return "II"; case 2: return "III"; case 3: return "IV"; case 4: return "V";
                case 5: return "VI"; case 6: return "VII"; case 7: return "VIII"; case 8: return "IX"; case 9: return "X";
                default: return (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
