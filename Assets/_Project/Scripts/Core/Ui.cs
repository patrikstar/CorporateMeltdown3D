using UnityEngine;
using UnityEngine.UIElements;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// UI Toolkit helpers: one UIDocument per scene (created lazily, PanelSettings from code) and element
    /// factories with a shared style. The reference resolution is 1920x1080 scaled by height, so 1 px here is
    /// 1/1080 of the screen height.
    /// </summary>
    public static class Ui
    {
        public static readonly Color PanelBg = new Color(0.07f, 0.08f, 0.12f, 0.88f);
        public static readonly Color PanelBorder = new Color(1f, 1f, 1f, 0.14f);
        public static readonly Color Muted = new Color(0.7f, 0.74f, 0.82f);

        private static UIDocument doc;
        private static PanelSettings panelSettings;

        /// <summary>Root element of the screen. It does not take input itself.</summary>
        public static VisualElement Root
        {
            get
            {
                if (doc == null) Create();
                return doc.rootVisualElement;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            doc = null;
            panelSettings = null;
        }

        private static void Create()
        {
            if (panelSettings == null) panelSettings = Resources.Load<PanelSettings>("HudPanelSettings");

            if (panelSettings == null)
            {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();
                panelSettings.hideFlags = HideFlags.HideAndDontSave;
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(1920, 1080);
                panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panelSettings.match = 1f;
                panelSettings.sortingOrder = 50f;
            }

            var go = new GameObject("UI (UI Toolkit)");
            go.SetActive(false);
            doc = go.AddComponent<UIDocument>();
            doc.panelSettings = panelSettings;
            go.SetActive(true);

            VisualElement root = doc.rootVisualElement;
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;
        }

        // ---------- elements ----------

        public static VisualElement Box(VisualElement parent, float x, float y, float w, float h, Color fill, float radius = 0f)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Place(e, x, y, w, h);
            e.style.backgroundColor = fill;
            Radius(e, radius);
            parent?.Add(e);
            return e;
        }

        public static Label Text(VisualElement parent, float x, float y, float w, float h, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = true)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            Place(l, x, y, w, h);
            l.style.unityFontDefinition = FontDefinition.FromFont(UiKit.GameFont);
            l.style.fontSize = size;
            l.style.color = color;
            l.style.unityTextAlign = anchor;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.overflow = Overflow.Visible;
            l.style.textShadow = new TextShadow { offset = new Vector2(1.5f, 1.5f), blurRadius = 2f, color = new Color(0f, 0f, 0f, 0.7f) };
            parent?.Add(l);
            return l;
        }

        public static VisualElement Image(VisualElement parent, Texture2D tex, float x, float y, float size, Color tint)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Place(e, x, y, size, size);
            e.style.backgroundImage = Background.FromTexture2D(tex);
            e.style.unityBackgroundImageTintColor = tint;
            parent?.Add(e);
            return e;
        }

        public static void Place(VisualElement e, float x, float y, float w, float h)
        {
            e.style.position = Position.Absolute;
            e.style.left = x;
            e.style.top = y;
            e.style.width = w;
            e.style.height = h;
        }

        public static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r;
            e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r;
            e.style.borderBottomRightRadius = r;
        }

        public static void Border(VisualElement e, Color c, float w)
        {
            e.style.borderTopColor = c;
            e.style.borderBottomColor = c;
            e.style.borderLeftColor = c;
            e.style.borderRightColor = c;
            e.style.borderTopWidth = w;
            e.style.borderBottomWidth = w;
            e.style.borderLeftWidth = w;
            e.style.borderRightWidth = w;
        }

        public static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, a);
        }
    }
}
