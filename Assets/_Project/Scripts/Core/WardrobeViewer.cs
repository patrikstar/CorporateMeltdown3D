using UnityEngine;
using UnityEngine.InputSystem;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Costume picker in the apartment. The panel is at the bottom so that the character stays visible: the
    /// costume is applied at once. Locked costumes show what unlocks them.
    /// </summary>
    public class WardrobeViewer : MonoBehaviour
    {
        private static WardrobeViewer active;
        private static int consumedFrame = -1;
        private static int closedFrame = -1;

        private bool open;
        private readonly bool[] isNew = new bool[Costumes.All.Length];

        /// <summary>The wardrobe has a costume the player has not seen yet.</summary>
        public static bool HasNew => active != null && System.Array.IndexOf(active.isNew, true) >= 0;

        public static bool IsOpen => active != null && active.open;
        public static bool BlocksPause => IsOpen || closedFrame == Time.frameCount;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            return active != null && (active.open || consumedFrame == Time.frameCount);
        }

        private void OnEnable()
        {
            active = this;
            RefreshNew();
            GameInput.Tapped += OnTapped;
            ApartmentFlow.WardrobeRequested += Open;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            ApartmentFlow.WardrobeRequested -= Open;
            if (active == this) active = null;
        }

        private void Open()
        {
            open = true;
            consumedFrame = Time.frameCount;
        }

        private void Close()
        {
            open = false;
            closedFrame = Time.frameCount;
            Costumes.MarkAllSeen();
            RefreshNew();
        }

        private void RefreshNew()
        {
            for (int i = 0; i < isNew.Length; i++) isNew[i] = Costumes.IsNew(i);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (open && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private static Rect Panel
        {
            get
            {
                float H = Screen.height;
                float w = Mathf.Min(Screen.width * 0.96f, H * 1.7f);
                return new Rect((Screen.width - w) * 0.5f, H * 0.62f, w, H * 0.36f);
            }
        }

        private static Rect CostumeCard(int i)
        {
            float H = Screen.height;
            Rect p = Panel;
            int n = Costumes.All.Length;
            float gap = H * 0.012f;
            float w = (p.width - H * 0.04f - gap * (n - 1)) / n;
            return new Rect(p.x + H * 0.02f + i * (w + gap), p.y + H * 0.075f, w, H * 0.2f);
        }

        private static Rect DoneRect
        {
            get
            {
                float H = Screen.height;
                Rect p = Panel;
                return new Rect(p.xMax - H * 0.22f, p.y + H * 0.012f, H * 0.2f, H * 0.055f);
            }
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (!open) return;
            consumedFrame = Time.frameCount;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            if (DoneRect.Contains(gui)) { Close(); return; }

            for (int i = 0; i < Costumes.All.Length; i++)
            {
                if (CostumeCard(i).Contains(gui))
                {
                    Costumes.Select(i);
                    return;
                }
            }
        }

        private void OnGUI()
        {
            if (!open || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            Rect p = Panel;
            Color accent = new Color(0.9f, 0.6f, 1f);
            UiKit.PanelOutlined(p, new Color(0.08f, 0.09f, 0.13f, 0.96f), new Color(accent.r, accent.g, accent.b, 0.55f), 3f, H * 0.025f);
            UiKit.Text(new Rect(p.x + H * 0.03f, p.y + H * 0.012f, H * 0.25f, H * 0.055f), Loc.T("WARDROBE"), Mathf.RoundToInt(H * 0.04f), accent, TextAnchor.MiddleLeft);

            Rect done = DoneRect;
            UiKit.PanelOutlined(done, new Color(0.2f, 0.65f, 0.35f), new Color(1f, 1f, 1f, 0.25f), 2f, done.height * 0.35f);
            UiKit.Text(done, Loc.T("DONE"), Mathf.RoundToInt(H * 0.03f), Color.white);

            int selected = Costumes.Selected;
            CompanyDefinition job = ApartmentFlow.Target;
            int fits = Costumes.ForCompany(job);

            // What the selected costume gives in tomorrow's job.
            float infoX = p.x + H * 0.29f;
            UiKit.Text(new Rect(infoX, p.y + H * 0.012f, done.x - H * 0.02f - infoX, H * 0.055f), Disguise.Describe(Costumes.All[selected], job),
                Mathf.RoundToInt(H * 0.023f), selected == fits ? FitColor : new Color(0.82f, 0.85f, 0.92f), TextAnchor.MiddleLeft, false, true);

            for (int i = 0; i < Costumes.All.Length; i++)
            {
                Rect card = CostumeCard(i);
                DrawCard(card, i, i == selected);
                if (i == fits) DrawBadge(card, Loc.T("FOR THIS JOB"), FitColor);
                else if (isNew[i]) DrawBadge(card, Loc.T("NEW"), new Color(1f, 0.85f, 0.3f));
            }
        }

        private static readonly Color FitColor = new Color(0.45f, 1f, 0.55f);

        /// <summary>A badge on the top edge of a card.</summary>
        private static void DrawBadge(Rect card, string text, Color color)
        {
            float H = Screen.height;
            int fs = Mathf.RoundToInt(H * 0.016f);
            float w = UiKit.Measure(text, fs).x + fs * 1.4f;
            var r = new Rect(card.center.x - w * 0.5f, card.y - H * 0.013f, w, H * 0.026f);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 1f), color, 2f, r.height * 0.45f);
            UiKit.Text(r, text, fs, color);
        }

        private static void DrawCard(Rect r, int i, bool selected)
        {
            float H = Screen.height;
            CostumeDef d = Costumes.All[i];
            bool unlocked = Costumes.IsUnlocked(i);

            Color outline = selected ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.15f);
            UiKit.PanelOutlined(r, selected ? new Color(0.13f, 0.2f, 0.17f, 0.98f) : new Color(0.1f, 0.11f, 0.16f, 0.98f), outline, 3f, H * 0.02f);

            // Swatch: colours of the shirt, trousers and accessory.
            float sw = r.width * 0.22f;
            float sy = r.y + r.height * 0.08f;
            float a = unlocked ? 1f : 0.25f;
            UiKit.Panel(new Rect(r.x + r.width * 0.12f, sy, sw, sw), new Color(d.shirt.r, d.shirt.g, d.shirt.b, a), sw * 0.3f);
            UiKit.Panel(new Rect(r.x + r.width * 0.12f + sw * 1.15f, sy, sw, sw), new Color(d.pants.r, d.pants.g, d.pants.b, a), sw * 0.3f);
            UiKit.Panel(new Rect(r.x + r.width * 0.12f + sw * 2.3f, sy, sw, sw), new Color(d.accent.r, d.accent.g, d.accent.b, a), sw * 0.3f);

            UiKit.Text(new Rect(r.x, r.y + r.height * 0.36f, r.width, r.height * 0.18f), Loc.T(d.title), Mathf.RoundToInt(H * 0.028f),
                unlocked ? Color.white : new Color(1f, 1f, 1f, 0.45f));

            var status = new Rect(r.x + r.width * 0.08f, r.yMax - r.height * 0.34f, r.width * 0.84f, r.height * 0.26f);
            if (unlocked)
            {
                UiKit.PanelOutlined(status, selected ? new Color(0.2f, 0.6f, 0.35f) : new Color(0.2f, 0.22f, 0.3f), new Color(1f, 1f, 1f, 0.2f), 2f, status.height * 0.4f);
                UiKit.Text(status, Loc.T(selected ? "WEARING" : "WEAR"), Mathf.RoundToInt(H * 0.022f), Color.white);
                UiKit.Text(new Rect(r.x + r.width * 0.05f, r.y + r.height * 0.5f, r.width * 0.9f, r.height * 0.18f), Loc.T(d.hint),
                    Mathf.RoundToInt(H * 0.016f), new Color(0.78f, 0.81f, 0.88f), TextAnchor.UpperCenter, false, true, false);
            }
            else
            {
                UiKit.Text(new Rect(r.x + r.width * 0.05f, r.y + r.height * 0.5f, r.width * 0.9f, r.height * 0.18f), Loc.T("LOCKED"),
                    Mathf.RoundToInt(H * 0.02f), new Color(1f, 0.6f, 0.45f));
                UiKit.Text(status, Costumes.UnlockText(i), Mathf.RoundToInt(H * 0.0175f), new Color(0.8f, 0.83f, 0.9f), TextAnchor.MiddleCenter, false, true, false);
            }
        }
    }
}
