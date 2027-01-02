using System;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// A small kit for a good-looking OnGUI: rounded panels, text with a shadow, hearts and arrows. Call every
    /// method from OnGUI (Repaint).
    /// </summary>
    public static class UiKit
    {
        private static Texture2D heartTex;
        private static Texture2D upTex;
        private static Texture2D downTex;
        private static GUIStyle textStyle;
        private static Font gameFont;

        /// <summary>
        /// The font of the whole interface. It is part of the project so that Cyrillic and Polish letters exist
        /// on any phone.
        /// </summary>
        public static Font GameFont
        {
            get { if (gameFont == null) gameFont = Resources.Load<Font>("LiberationSans-Regular"); return gameFont; }
        }

        /// <summary>A line between two screen points (OnGUI coordinates).</summary>
        public static void Line(Vector2 a, Vector2 b, float thickness, Color color)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;

            Matrix4x4 saved = GUI.matrix;
            Color previous = GUI.color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GUI.color = color;
            GUI.DrawTexture(new Rect(a.x, a.y - thickness * 0.5f, len, thickness), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.matrix = saved;
        }

        public static Texture2D HeartTexture
        {
            get { if (heartTex == null) heartTex = MakeTexture(64, HeartShape); return heartTex; }
        }

        public static Texture2D ArrowTexture(bool up)
        {
            if (upTex == null)
            {
                upTex = MakeTexture(64, TriangleUp);
                downTex = MakeTexture(64, (u, v) => TriangleUp(u, 1f - v));
            }
            return up ? upTex : downTex;
        }

        /// <summary>Rounded panel. radius &lt; 0 gives the default radius (22% of the shorter side).</summary>
        public static void Panel(Rect r, Color fill, float radius = -1f)
        {
            float maxR = Mathf.Min(r.width, r.height) * 0.5f;
            radius = radius < 0f ? Mathf.Min(r.width, r.height) * 0.22f : Mathf.Min(radius, maxR);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill,
                Vector4.zero, new Vector4(radius, radius, radius, radius));
        }

        public static void PanelOutlined(Rect r, Color fill, Color outline, float width, float radius = -1f)
        {
            float rad = radius < 0f ? Mathf.Min(r.width, r.height) * 0.22f : radius;
            Panel(new Rect(r.x - width, r.y - width, r.width + 2f * width, r.height + 2f * width), outline, rad + width);
            Panel(r, fill, rad);
        }

        private static GUIStyle Style(int fontSize, TextAnchor anchor, bool bold, bool wrap)
        {
            if (textStyle == null) textStyle = new GUIStyle(GUI.skin.label);
            textStyle.font = GameFont;
            textStyle.fontSize = fontSize;
            textStyle.alignment = anchor;
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            textStyle.wordWrap = wrap;
            textStyle.clipping = TextClipping.Overflow;
            textStyle.normal.textColor = Color.white;
            return textStyle;
        }

        // Measurement cache: labels and bubbles are measured every frame, but their text rarely changes.
        private static readonly System.Collections.Generic.Dictionary<(string, int, bool), Vector2> measureCache =
            new System.Collections.Generic.Dictionary<(string, int, bool), Vector2>();
        private static readonly System.Collections.Generic.Dictionary<(string, int, bool, int), float> heightCache =
            new System.Collections.Generic.Dictionary<(string, int, bool, int), float>();

        public static Vector2 Measure(string text, int fontSize, bool bold = true)
        {
            var key = (text, fontSize, bold);
            if (measureCache.TryGetValue(key, out Vector2 cached)) return cached;

            if (measureCache.Count > 512) measureCache.Clear();
            Vector2 size = Style(fontSize, TextAnchor.MiddleCenter, bold, false).CalcSize(new GUIContent(text));
            measureCache[key] = size;
            return size;
        }

        public static float MeasureHeight(string text, int fontSize, float width, bool bold = false)
        {
            var key = (text, fontSize, bold, Mathf.RoundToInt(width));
            if (heightCache.TryGetValue(key, out float cached)) return cached;

            if (heightCache.Count > 512) heightCache.Clear();
            float h = Style(fontSize, TextAnchor.UpperLeft, bold, true).CalcHeight(new GUIContent(text), width);
            heightCache[key] = h;
            return h;
        }

        private const float MinFit = 0.6f; // text is never printed smaller than this fraction of its original size

        private static readonly System.Collections.Generic.Dictionary<(string, int, bool, bool, int, int), int> fitCache =
            new System.Collections.Generic.Dictionary<(string, int, bool, bool, int, int), int>();

        /// <summary>
        /// The font size at which a translation fits its box. The layout is tuned for English, so English text
        /// is not touched, and longer translations are printed smaller.
        /// </summary>
        private static int FitTranslation(string text, int fontSize, Rect r, bool bold, bool wrap)
        {
            if (Loc.Current == Language.English || string.IsNullOrEmpty(text)) return fontSize;

            var key = (text, fontSize, bold, wrap, Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height));
            if (fitCache.TryGetValue(key, out int cached)) return cached;

            int min = Mathf.Max(8, Mathf.CeilToInt(fontSize * MinFit));
            int size = fontSize;
            while (size > min && !Fits(text, size, r, bold, wrap)) size--;

            if (fitCache.Count > 512) fitCache.Clear();
            fitCache[key] = size;
            return size;
        }

        private static bool Fits(string text, int size, Rect r, bool bold, bool wrap)
        {
            return wrap ? MeasureHeight(text, size, r.width, bold) <= r.height + 1f : Measure(text, size, bold).x <= r.width + 1f;
        }

        /// <summary>Text with a soft shadow. color sets the colour and the opacity.</summary>
        public static void Text(Rect r, string text, int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleCenter,
            bool bold = true, bool wrap = false, bool shadow = true)
        {
            fontSize = FitTranslation(text, fontSize, r, bold, wrap);
            GUIStyle st = Style(fontSize, anchor, bold, wrap);
            Color previous = GUI.color;

            if (shadow)
            {
                float s = Mathf.Max(1f, fontSize * 0.07f);
                GUI.color = new Color(0f, 0f, 0f, 0.65f * color.a);
                GUI.Label(new Rect(r.x + s, r.y + s, r.width, r.height), text, st);
            }

            GUI.color = color;
            GUI.Label(r, text, st);
            GUI.color = previous;
        }

        public static void Heart(Rect r, Color tint)
        {
            if (heartTex == null) heartTex = MakeTexture(64, HeartShape);
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, heartTex, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        public static void Arrow(Rect r, bool up, Color tint)
        {
            if (upTex == null)
            {
                upTex = MakeTexture(64, TriangleUp);
                downTex = MakeTexture(64, (u, v) => TriangleUp(u, 1f - v));
            }
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, up ? upTex : downTex, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        // ---------- procedural textures ----------

        private static bool HeartShape(float u, float v)
        {
            float x = u * 2.6f - 1.3f;
            float y = v * 2.6f - 1.25f;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        private static bool TriangleUp(float u, float v)
        {
            if (v < 0.12f || v > 0.88f) return false;
            float half = (0.88f - v) / 0.76f * 0.42f;
            return Mathf.Abs(u - 0.5f) <= half;
        }

        private static Texture2D MakeTexture(int size, Func<float, float, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            const int ss = 3;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (inside((x + (sx + 0.5f) / ss) / size, (y + (sy + 0.5f) / ss) / size)) hits++;

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, hits / (float)(ss * ss)));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
