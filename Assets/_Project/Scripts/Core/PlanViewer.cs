using UnityEngine;
using UnityEngine.InputSystem;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Окно «план офиса» для квартиры: вид сверху с комнатами, выходом, предметами, целями пранков и маршрутами охраны.
    /// Справа список объектов: тап по строке или по значку на плане показывает заметку.
    /// </summary>
    public class PlanViewer : MonoBehaviour
    {
        private static PlanViewer active;
        private static int consumedFrame = -1;
        private static int closedFrame = -1;

        private bool open;
        private OfficePlan plan;
        private string title;
        private int selected = -1;

        public static bool IsOpen => active != null && active.open;
        public static bool BlocksPause => IsOpen || closedFrame == Time.frameCount;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            return active != null && (active.open || consumedFrame == Time.frameCount);
        }

        private void OnEnable()
        {
            active = this;
            GameInput.Tapped += OnTapped;
            ApartmentFlow.PlanRequested += Open;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            ApartmentFlow.PlanRequested -= Open;
            if (active == this) active = null;
        }

        private void Open()
        {
            CompanyDefinition c = ApartmentFlow.Target;
            if (c == null || c.plan == null)
            {
                ApartmentHud.Toast("No plan available for this office yet");
                return;
            }

            plan = c.plan;
            title = c.displayName;
            selected = -1;
            open = true;
            consumedFrame = Time.frameCount;
        }

        private void Close()
        {
            open = false;
            closedFrame = Time.frameCount;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (open && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        // ---------- раскладка ----------

        private static Rect Card => new Rect(Screen.width * 0.04f, Screen.height * 0.05f, Screen.width * 0.92f, Screen.height * 0.9f);
        private static Rect CloseRect => new Rect(Card.xMax - Screen.height * 0.17f, Card.y + Screen.height * 0.02f, Screen.height * 0.15f, Screen.height * 0.065f);

        private static Rect MapArea
        {
            get
            {
                Rect c = Card;
                float top = Screen.height * 0.11f;
                float pad = Screen.height * 0.025f;
                return new Rect(c.x + pad, c.y + top, c.width * 0.64f, c.height - top - pad);
            }
        }

        private static Rect SidePanel
        {
            get
            {
                Rect c = Card;
                float top = Screen.height * 0.11f;
                float pad = Screen.height * 0.025f;
                return new Rect(c.x + c.width * 0.69f, c.y + top, c.width * 0.29f, c.height - top - pad);
            }
        }

        // На большом плане строки сжимаются: под списком должны поместиться заметка и маршруты.
        private float RowHeight => Mathf.Min(Screen.height * 0.055f, SidePanel.height * 0.66f / Mathf.Max(1, Rows) - 4f);

        private const int MaxSingleColumn = 12;
        private int Columns => plan.markers.Count > MaxSingleColumn ? 2 : 1;
        private int Rows => (plan.markers.Count + Columns - 1) / Columns;

        private Rect RowRect(int i)
        {
            Rect s = SidePanel;
            float w = (s.width - 6f * (Columns - 1)) / Columns;
            return new Rect(s.x + i % Columns * (w + 6f), s.y + i / Columns * (RowHeight + 4f), w, RowHeight);
        }

        private struct MapTransform
        {
            public Vector2 origin;
            public float scale;
            public OfficePlan plan;

            public Vector2 ToScreen(Vector2 world)
            {
                return new Vector2(origin.x + (world.x - plan.boundsMin.x) * scale, origin.y + (plan.boundsMax.y - world.y) * scale);
            }
        }

        private MapTransform GetMap()
        {
            Rect a = MapArea;
            float ww = plan.boundsMax.x - plan.boundsMin.x;
            float wh = plan.boundsMax.y - plan.boundsMin.y;
            float scale = Mathf.Min(a.width / ww, a.height / wh);
            var origin = new Vector2(a.x + (a.width - ww * scale) * 0.5f, a.y + (a.height - wh * scale) * 0.5f);
            return new MapTransform { origin = origin, scale = scale, plan = plan };
        }

        private static Color KindColor(PlanMarkerKind k)
        {
            switch (k)
            {
                case PlanMarkerKind.Exit: return new Color(0.4f, 0.95f, 0.5f);
                case PlanMarkerKind.Item: return new Color(1f, 0.85f, 0.3f);
                case PlanMarkerKind.Target: return new Color(1f, 0.55f, 0.3f);
                default: return new Color(1f, 0.4f, 0.4f);
            }
        }

        private static string KindLetter(PlanMarkerKind k)
        {
            switch (k)
            {
                case PlanMarkerKind.Exit: return "E";
                case PlanMarkerKind.Item: return "I";
                case PlanMarkerKind.Target: return "T";
                default: return "!";
            }
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (!open) return;
            consumedFrame = Time.frameCount;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (CloseRect.Contains(gui) || !Card.Contains(gui))
            {
                Close();
                return;
            }

            for (int i = 0; i < plan.markers.Count; i++)
            {
                if (RowRect(i).Contains(gui))
                {
                    selected = selected == i ? -1 : i;
                    return;
                }
            }

            MapTransform t = GetMap();
            float hit = Screen.height * 0.035f;
            for (int i = 0; i < plan.markers.Count; i++)
            {
                if (Vector2.Distance(t.ToScreen(plan.markers[i].position), gui) <= hit)
                {
                    selected = selected == i ? -1 : i;
                    return;
                }
            }
        }

        // ---------- рисование ----------

        private void OnGUI()
        {
            if (!open || plan == null || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            UiKit.Panel(new Rect(0f, 0f, Screen.width, H), new Color(0f, 0f, 0f, 0.6f), 0f);

            Rect card = Card;
            UiKit.PanelOutlined(card, new Color(0.08f, 0.1f, 0.14f, 0.98f), new Color(0.5f, 0.8f, 1f, 0.5f), 3f, H * 0.03f);
            UiKit.Text(new Rect(card.x + H * 0.03f, card.y + H * 0.015f, card.width * 0.7f, H * 0.08f), Loc.F("OFFICE PLAN: {0}", Loc.T(title).ToUpperInvariant()),
                Mathf.RoundToInt(H * 0.045f), new Color(0.6f, 0.85f, 1f), TextAnchor.MiddleLeft);

            Rect close = CloseRect;
            UiKit.PanelOutlined(close, new Color(0.3f, 0.34f, 0.45f), new Color(1f, 1f, 1f, 0.25f), 2f, close.height * 0.3f);
            UiKit.Text(close, Loc.T("CLOSE"), Mathf.RoundToInt(H * 0.03f), Color.white);

            DrawMap();
            DrawSide();
        }

        private void DrawMap()
        {
            float H = Screen.height;
            MapTransform t = GetMap();
            Rect area = MapArea;
            UiKit.Panel(area, new Color(0.05f, 0.06f, 0.09f, 1f), H * 0.015f);

            // Комнаты.
            foreach (PlanRoom r in plan.rooms)
            {
                Vector2 a = t.ToScreen(new Vector2(r.center.x - r.size.x * 0.5f, r.center.y + r.size.y * 0.5f));
                Vector2 b = t.ToScreen(new Vector2(r.center.x + r.size.x * 0.5f, r.center.y - r.size.y * 0.5f));
                var rect = new Rect(a.x, a.y, b.x - a.x, b.y - a.y);
                UiKit.PanelOutlined(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), r.color,
                    new Color(1f, 1f, 1f, 0.35f), 2f, 6f);
            }

            // Маршруты.
            foreach (PlanRoute route in plan.routes)
            {
                int n = route.points.Count;
                for (int i = 0; i + 1 < n; i++)
                    UiKit.Line(t.ToScreen(route.points[i]), t.ToScreen(route.points[i + 1]), 3f, route.color);
                if (route.closed && n > 2)
                    UiKit.Line(t.ToScreen(route.points[n - 1]), t.ToScreen(route.points[0]), 3f, route.color);
                foreach (Vector2 p in route.points)
                {
                    Vector2 sp = t.ToScreen(p);
                    UiKit.Panel(new Rect(sp.x - 4f, sp.y - 4f, 8f, 8f), route.color, 4f);
                }
            }

            float size = H * 0.05f;

            // Названия комнат: поверх маршрутов. Если вверху комнаты стоит значок, название уходит вниз.
            foreach (PlanRoom r in plan.rooms)
            {
                Vector2 a = t.ToScreen(new Vector2(r.center.x - r.size.x * 0.5f, r.center.y + r.size.y * 0.5f));
                Vector2 b = t.ToScreen(new Vector2(r.center.x + r.size.x * 0.5f, r.center.y - r.size.y * 0.5f));
                int fs = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min((b.x - a.x) * 0.11f, H * 0.026f)), 12, 40);
                string name = Loc.T(r.name);
                float w = UiKit.Measure(name, fs).x;
                var label = new Rect((a.x + b.x - w) * 0.5f, a.y + 4f, w, fs * 1.6f);
                if (CoveredByMarker(label, t, size)) label.y = b.y - label.height - 4f;
                UiKit.Text(label, name, fs, new Color(1f, 1f, 1f, 0.85f));
            }

            // Значки.
            for (int i = 0; i < plan.markers.Count; i++)
            {
                PlanMarker m = plan.markers[i];
                Vector2 sp = t.ToScreen(m.position);
                var r = new Rect(sp.x - size * 0.5f, sp.y - size * 0.5f, size, size);
                Color c = KindColor(m.kind);
                bool isSel = i == selected;
                UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.95f), isSel ? Color.white : c, isSel ? 4f : 2f, size * 0.3f);
                UiKit.Text(r, KindLetter(m.kind), Mathf.RoundToInt(size * 0.55f), c);
            }
        }

        private bool CoveredByMarker(Rect label, MapTransform t, float size)
        {
            foreach (PlanMarker m in plan.markers)
            {
                Vector2 p = t.ToScreen(m.position);
                if (label.Overlaps(new Rect(p.x - size * 0.5f, p.y - size * 0.5f, size, size))) return true;
            }
            return false;
        }

        private void DrawSide()
        {
            float H = Screen.height;
            int fs = Mathf.RoundToInt(Mathf.Min(H * (Columns > 1 ? 0.02f : 0.026f), RowHeight * 0.62f));

            for (int i = 0; i < plan.markers.Count; i++)
            {
                PlanMarker m = plan.markers[i];
                Rect r = RowRect(i);
                Color c = KindColor(m.kind);
                bool isSel = i == selected;
                UiKit.PanelOutlined(r, isSel ? new Color(0.2f, 0.22f, 0.32f, 0.96f) : new Color(0.09f, 0.1f, 0.15f, 0.93f),
                    isSel ? c : new Color(1f, 1f, 1f, 0.1f), 2f, r.height * 0.3f);
                UiKit.PanelOutlined(new Rect(r.x + r.height * 0.12f, r.y + r.height * 0.12f, r.height * 0.76f, r.height * 0.76f),
                    new Color(0.07f, 0.08f, 0.12f), c, 2f, r.height * 0.2f);
                UiKit.Text(new Rect(r.x + r.height * 0.12f, r.y, r.height * 0.76f, r.height), KindLetter(m.kind), Mathf.RoundToInt(fs * 0.9f), c);

                // Длинная подпись в узкой колонке печатается мельче, чтобы не залезть на соседнюю.
                float room = r.width - r.height * 1.1f;
                string label = Loc.T(m.label);
                float width = UiKit.Measure(label, fs).x;
                int labelSize = width > room ? Mathf.FloorToInt(fs * room / width) : fs;
                UiKit.Text(new Rect(r.x + r.height * 1.05f, r.y, room, r.height), label, labelSize, Color.white, TextAnchor.MiddleLeft);
            }

            float y = RowRect(Mathf.Max(0, plan.markers.Count - 1)).yMax + H * 0.015f;

            // Заметка выбранного объекта: занимает место, которое остаётся до легенды у нижнего края карточки.
            Rect side = SidePanel;
            float legendGap = H * 0.015f;
            float legendRow = H * 0.04f;
            float noteSpace = side.yMax - plan.routes.Count * legendRow - legendGap - y;
            var note = new Rect(side.x, y, side.width, Mathf.Min(H * 0.2f, noteSpace));
            UiKit.PanelOutlined(note, new Color(0.07f, 0.08f, 0.12f, 0.95f), new Color(1f, 1f, 1f, 0.12f), 2f, H * 0.02f);
            string text = Loc.T(selected >= 0 ? plan.markers[selected].note : "Tap an item on the plan or in the list to read about it.");
            Color tc = selected >= 0 ? new Color(1f, 0.92f, 0.6f) : new Color(0.65f, 0.68f, 0.75f);
            UiKit.Text(new Rect(note.x + 12f, note.y + 8f, note.width - 24f, note.height - 16f), text, Mathf.RoundToInt(H * 0.0235f),
                tc, TextAnchor.UpperLeft, false, true, false);

            // Легенда маршрутов.
            float ly = note.yMax + legendGap;
            foreach (PlanRoute route in plan.routes)
            {
                UiKit.Panel(new Rect(side.x, ly + H * 0.012f, H * 0.05f, 4f), route.color, 2f);
                UiKit.Text(new Rect(side.x + H * 0.065f, ly - H * 0.005f, side.width - H * 0.065f, H * 0.04f), Loc.T(route.label),
                    Mathf.RoundToInt(H * 0.022f), new Color(0.82f, 0.85f, 0.92f), TextAnchor.MiddleLeft, false);
                ly += legendRow;
            }
        }
    }
}
