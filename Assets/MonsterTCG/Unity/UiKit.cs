using System;
using System.Collections;
using System.Collections.Generic;
using MonsterTCG.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTCG.UnityUI
{
    // Central colour palette. Tweak here to restyle the whole battle screen.
    public static class Palette
    {
        public static readonly Color Background = Hex("15110E");
        public static readonly Color TableFrame = Hex("5C4330");
        public static readonly Color TableFelt = Hex("2E4A3C");
        public static readonly Color TableFeltEnemy = Hex("2A4036");
        public static readonly Color Ink = Hex("1A1512");
        public static readonly Color Parchment = Hex("EFE3C8");
        public static readonly Color TextLight = Hex("F7F1E3");
        public static readonly Color TextDark = Hex("2A211A");
        public static readonly Color Mana = Hex("2F7BEA");
        public static readonly Color ManaEmpty = Hex("1C2C45");
        public static readonly Color AttackBadge = Hex("E3A72F");
        public static readonly Color HealthBadge = Hex("CC3A33");
        public static readonly Color DurabilityBadge = Hex("8C9AA8");
        public static readonly Color Buffed = Hex("6BF07D");
        public static readonly Color Damaged = Hex("FF6B5E");
        public static readonly Color Playable = Hex("4DFF73");
        public static readonly Color Targetable = Hex("FFD54A");
        public static readonly Color Hostile = Hex("FF4A3D");
        public static readonly Color Gold = Hex("D9B45A");
        public static readonly Color Spell = Hex("4656B5");
        public static readonly Color Equipment = Hex("8A7558");
        public static readonly Color Weapon = Hex("B5573C");
        public static readonly Color Armor = Hex("6F8597");
        public static readonly Color Trinket = Hex("8C5BB3");
        public static readonly Color CardBack = Hex("3A2A55");
        public static readonly Color Ward = new Color(1f, 0.86f, 0.35f, 0.45f);
        public static readonly Color Frozen = new Color(0.55f, 0.85f, 1f, 0.55f);
        public static readonly Color StealthTint = new Color(0.05f, 0.05f, 0.12f, 0.55f);

        public static Color Tribe(Tribe t)
        {
            switch (t)
            {
                case Core.Tribe.Beast: return Hex("8E5A32");
                case Core.Tribe.Dragon: return Hex("A8332E");
                case Core.Tribe.Elemental: return Hex("D2732A");
                case Core.Tribe.Construct: return Hex("6A7A86");
                case Core.Tribe.Undead: return Hex("5B6C5A");
                case Core.Tribe.Plant: return Hex("4F8A3A");
                case Core.Tribe.Fae: return Hex("B05FA6");
                case Core.Tribe.Aquatic: return Hex("2E7F9E");
                default: return Hex("7D6E5C");
            }
        }

        public static Color Slot(EquipSlot s) =>
            s == EquipSlot.Weapon ? Weapon : s == EquipSlot.Armor ? Armor : Trinket;

        public static Color For(CardDef d) =>
            d.IsMonster ? Tribe(d.Tribe) : d.IsSpell ? Spell : Slot(d.Slot);

        public static Color Rarity(Rarity r)
        {
            switch (r)
            {
                case Core.Rarity.Rare: return Hex("3D8BFF");
                case Core.Rarity.Epic: return Hex("B653FF");
                case Core.Rarity.Legendary: return Hex("FF9A1F");
                default: return Hex("E8E8E8");
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }

        public static Color Mul(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    // Generates simple anti-aliased shapes at runtime so the UI needs no image assets.
    public static class SpriteFactory
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Rounded => RoundedRect(64, 18);
        public static Sprite RoundedSmall => RoundedRect(48, 10);
        public static Sprite Circle => Shape("circle", 128, (x, y) => x * x + y * y <= 1f);
        public static Sprite Diamond => Shape("diamond", 64, (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 1f);

        public static Sprite Shield => Shape("shield", 96, (x, y) =>
        {
            // Rounded top corners, pointed bottom.
            if (y > 0.62f)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x) - 0.62f), dy = y - 0.62f;
                return dx * dx + dy * dy <= 0.38f * 0.38f;
            }
            float half = Mathf.Sqrt(Mathf.Clamp01((y + 1f) / 1.62f));
            return Mathf.Abs(x) <= half;
        });

        public static Sprite Burst => Shape("burst", 128, (x, y) =>
        {
            float a = Mathf.Atan2(y, x);
            float r = Mathf.Sqrt(x * x + y * y);
            return r <= 0.72f + 0.26f * Mathf.Abs(Mathf.Cos(a * 6f));
        });

        // Points up.
        public static Sprite Triangle => Shape("triangle", 64, (x, y) => Mathf.Abs(x) <= (1f - y) * 0.5f);

        public static Sprite SoftGlow
        {
            get
            {
                if (cache.TryGetValue("glow", out Sprite s))
                    return s;
                const int size = 128, border = 48;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(border - x, x - (size - 1 - border)));
                        float dy = Mathf.Max(0, Mathf.Max(border - y, y - (size - 1 - border)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / border;
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a;
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(border, border, border, border));
                cache["glow"] = s;
                return s;
            }
        }

        // A vertical white gradient (opaque at the top) used for shading overlays.
        public static Sprite VerticalGradient
        {
            get
            {
                if (cache.TryGetValue("vgrad", out Sprite s))
                    return s;
                var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 4; x++)
                        tex.SetPixel(x, y, new Color(1, 1, 1, y / 63f));
                tex.Apply();
                s = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f));
                cache["vgrad"] = s;
                return s;
            }
        }

        public static Sprite RoundedRect(int size, int radius)
        {
            string key = $"rr{size}_{radius}";
            if (cache.TryGetValue(key, out Sprite s))
                return s;
            float r = radius;
            Texture2D tex = Rasterize(size, (px, py) =>
            {
                float cx = Mathf.Clamp(px, r, size - r), cy = Mathf.Clamp(py, r, size - r);
                float dx = px - cx, dy = py - cy;
                return dx * dx + dy * dy <= r * r;
            });
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            cache[key] = s;
            return s;
        }

        // Shape defined in normalised coordinates (-1..1, y up).
        private static Sprite Shape(string key, int size, Func<float, float, bool> inside)
        {
            if (cache.TryGetValue(key, out Sprite s))
                return s;
            Texture2D tex = Rasterize(size, (px, py) => inside(px / size * 2f - 1f, py / size * 2f - 1f));
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            cache[key] = s;
            return s;
        }

        // 4x4 supersampled coverage.
        private static Texture2D Rasterize(int size, Func<float, float, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (inside(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f))
                                hits++;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 16));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // Card frame pieces: Resources/MonsterTCG/CardFrame/<name> (CardFrame, StatAttack, StatHealth,
        // StatMana, StatDurability). Null if missing.
        public static Sprite CardPart(string name)
        {
            string k = "part:" + name;
            if (cache.TryGetValue(k, out Sprite s))
                return s;
            s = Resources.Load<Sprite>("MonsterTCG/CardFrame/" + name);
            cache[k] = s;
            return s;
        }

        // Optional card art: Resources/MonsterTCG/Art/<ArtKey or Id>.
        public static Sprite Art(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            string k = "art:" + key;
            if (cache.TryGetValue(k, out Sprite s))
                return s;
            s = Resources.Load<Sprite>("MonsterTCG/Art/" + key);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>("MonsterTCG/Art/" + key);
                if (tex != null)
                    s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            cache[k] = s;
            return s;
        }
    }

    // Small helpers to build uGUI hierarchies in code.
    public static class UiKit
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rt = Rect(name, parent, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Img(string name, Transform parent, Vector2 size, Vector2 pos, Sprite sprite, Color color,
            bool raycast = false)
        {
            RectTransform rt = Rect(name, parent, size, pos);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Fill(string name, Transform parent, Sprite sprite, Color color, float inset = 0f,
            bool raycast = false)
        {
            RectTransform rt = Stretch(name, parent);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
                img.type = Image.Type.Sliced;
            return img;
        }

        public static TextMeshProUGUI Txt(string name, Transform parent, Vector2 size, Vector2 pos, string text,
            float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool outline = false)
        {
            RectTransform rt = Rect(name, parent, size, pos);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.enableWordWrapping = true;
            t.overflowMode = TextOverflowModes.Overflow;
            if (outline)
            {
                t.outlineWidth = 0.22f;
                t.outlineColor = new Color32(20, 14, 10, 255);
            }
            return t;
        }

        public static TextMeshProUGUI AutoTxt(string name, Transform parent, Vector2 size, Vector2 pos, string text,
            float min, float max, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool outline = false)
        {
            TextMeshProUGUI t = Txt(name, parent, size, pos, text, max, color, align, outline);
            t.enableAutoSizing = true;
            t.fontSizeMin = min;
            t.fontSizeMax = max;
            return t;
        }

        // A round stat badge (cost gem, attack, health...).
        public static TextMeshProUGUI Badge(string name, Transform parent, float diameter, Vector2 pos, Sprite shape,
            Color color, string text, float fontSize)
        {
            Image ring = Img(name, parent, new Vector2(diameter, diameter), pos, shape, Palette.Ink);
            Image fill = Img("Fill", ring.transform, new Vector2(diameter - 6, diameter - 6), Vector2.zero, shape, color);
            Img("Shine", fill.transform, new Vector2(diameter - 14, (diameter - 14) * 0.5f),
                new Vector2(0, diameter * 0.17f), shape, new Color(1, 1, 1, 0.18f));
            return Txt("Value", ring.transform, new Vector2(diameter, diameter), new Vector2(0, 1), text, fontSize,
                Palette.TextLight, TextAlignmentOptions.Center, true);
        }

        public static Button Button(string name, Transform parent, Vector2 size, Vector2 pos, string label, Color color,
            Action onClick, float fontSize = 26)
        {
            Image bg = Img(name, parent, size, pos, SpriteFactory.Rounded, Palette.Ink, true);
            Image face = Img("Face", bg.transform, size - new Vector2(6, 6), Vector2.zero, SpriteFactory.Rounded, color);
            Img("Shine", face.transform, new Vector2(size.x - 16, size.y * 0.42f), new Vector2(0, size.y * 0.2f),
                SpriteFactory.Rounded, new Color(1, 1, 1, 0.14f));
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.9f);
            b.colors = colors;
            b.onClick.AddListener(() => onClick?.Invoke());
            Txt("Label", bg.transform, size - new Vector2(10, 4), Vector2.zero, label, fontSize, Palette.TextLight,
                TextAlignmentOptions.Center, true);
            return b;
        }

        public static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "?";
            string[] parts = name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
                return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }
    }

    public static class Ease
    {
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }

    // Coroutine tweens. All take an optional easing function.
    public static class Tween
    {
        public static IEnumerator Run(float duration, Action<float> step, Func<float, float> ease = null)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                step(ease != null ? ease(k) : k);
                yield return null;
            }
            step(1f);
        }

        public static IEnumerator Move(RectTransform rt, Vector2 to, float duration, Func<float, float> ease = null)
        {
            if (rt == null)
                yield break;
            Vector2 from = rt.anchoredPosition;
            yield return Run(duration, k =>
            {
                if (rt != null)
                    rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
            }, ease);
        }

        public static IEnumerator Scale(Transform tr, float to, float duration, Func<float, float> ease = null)
        {
            if (tr == null)
                yield break;
            Vector3 from = tr.localScale;
            yield return Run(duration, k =>
            {
                if (tr != null)
                    tr.localScale = Vector3.LerpUnclamped(from, Vector3.one * to, k);
            }, ease);
        }

        public static IEnumerator Fade(CanvasGroup g, float to, float duration)
        {
            if (g == null)
                yield break;
            float from = g.alpha;
            yield return Run(duration, k =>
            {
                if (g != null)
                    g.alpha = Mathf.Lerp(from, to, k);
            });
        }

        public static IEnumerator Punch(Transform tr, float amount = 0.18f, float duration = 0.25f)
        {
            if (tr == null)
                yield break;
            Vector3 baseScale = tr.localScale;
            yield return Run(duration, k =>
            {
                if (tr != null)
                    tr.localScale = baseScale * (1f + Mathf.Sin(k * Mathf.PI) * amount);
            });
        }

        public static IEnumerator Shake(RectTransform rt, float strength = 10f, float duration = 0.3f)
        {
            if (rt == null)
                yield break;
            Vector2 origin = rt.anchoredPosition;
            float t = 0f;
            while (t < duration && rt != null)
            {
                t += Time.deltaTime;
                float falloff = 1f - t / duration;
                rt.anchoredPosition = origin + UnityEngine.Random.insideUnitCircle * strength * falloff;
                yield return null;
            }
            if (rt != null)
                rt.anchoredPosition = origin;
        }
    }
}
