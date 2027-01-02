using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Apartment interface: the "tomorrow's job" card with the company name, labels above the interaction
    /// points (door, plan, gear closet) and pop-up messages.
    /// </summary>
    public class ApartmentHud : MonoBehaviour
    {
        private static ApartmentHud instance;

        private string toast;
        private float toastUntil;
        private Camera cam;
        private readonly List<Rect> occupied = new List<Rect>();

        public static void Toast(string text)
        {
            if (instance == null) return;
            instance.toast = text;
            instance.toastUntil = Time.unscaledTime + 2.6f;
        }

        private void OnEnable()
        {
            instance = this;
            if (GetComponent<PlanViewer>() == null) gameObject.AddComponent<PlanViewer>();
            if (GetComponent<StashViewer>() == null) gameObject.AddComponent<StashViewer>();
            if (GetComponent<WardrobeViewer>() == null) gameObject.AddComponent<WardrobeViewer>();
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            // While a window (plan, closets) is open, skip the labels and the banner so they do not show
            // through it.
            bool fullscreenOpen = PlanViewer.IsOpen || StashViewer.IsOpen;
            if (!fullscreenOpen) DrawJobBanner(H);
            if (fullscreenOpen || WardrobeViewer.IsOpen || HackTerminal.IsOpen) return;

            DrawHotspotLabels(H);

            if (Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(toast))
            {
                float a = Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.5f);
                DrawPill(Loc.T(toast), H * 0.82f, Mathf.RoundToInt(H * 0.038f), new Color(1f, 0.88f, 0.45f, a), a);
            }
            else
            {
                DrawPill(Loc.T("Tap the door when you are ready to go"), H * 0.9f, Mathf.RoundToInt(H * 0.03f), new Color(0.8f, 0.83f, 0.9f, 0.9f), 0.9f);
            }
        }

        // On the left: closet labels hang over the middle of the room.
        private static Rect BannerRect(float H)
        {
            return new Rect(16f, 14f, H * 0.62f, H * 0.165f);
        }

        private static void DrawJobBanner(float H)
        {
            CompanyDefinition c = ApartmentFlow.Target;
            Rect r = BannerRect(H);
            Color accent = c != null ? c.accent : Color.white;

            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.88f), new Color(accent.r, accent.g, accent.b, 0.6f), 2f, H * 0.039f);
            UiKit.Text(new Rect(r.x, r.y + H * 0.008f, r.width, H * 0.036f), Loc.T("TOMORROW'S JOB"),
                Mathf.RoundToInt(H * 0.024f), new Color(0.7f, 0.74f, 0.82f));
            UiKit.Text(new Rect(r.x, r.y + H * 0.039f, r.width, H * 0.055f),
                Loc.T(c != null ? c.displayName : "No job selected"), Mathf.RoundToInt(H * 0.05f), accent);
            if (c != null)
                UiKit.Text(new Rect(r.x, r.y + H * 0.091f, r.width, H * 0.034f), Loc.T(c.tagline),
                    Mathf.RoundToInt(H * 0.025f), new Color(0.82f, 0.85f, 0.92f), TextAnchor.MiddleCenter, false);

            int outfit = Costumes.ForCompany(c);
            if (outfit < 0) return;
            bool wearing = Costumes.Selected == outfit;
            UiKit.Text(new Rect(r.x, r.y + H * 0.124f, r.width, H * 0.034f),
                Loc.F(wearing ? "Dressed for it: {0}" : "Outfit in the wardrobe: {0}", Loc.T(Costumes.All[outfit].title)), Mathf.RoundToInt(H * 0.025f),
                wearing ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.85f, 0.45f));
        }

        private void DrawHotspotLabels(float H)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            occupied.Clear();
            occupied.Add(BannerRect(H));

            for (int i = 0; i < Gameplay.ApartmentHotspot.All.Count; i++)
            {
                Gameplay.ApartmentHotspot h = Gameplay.ApartmentHotspot.All[i];
                Vector3 sp = cam.WorldToScreenPoint(h.LabelWorldPosition);
                if (sp.z <= 0f) continue;

                int fs = Mathf.RoundToInt(H * 0.03f);
                string label = Loc.T(h.Label);
                if (h.Kind == Gameplay.HotspotKind.Wardrobe && WardrobeViewer.HasNew) label = Loc.F("{0}: new outfit!", label);
                Vector2 size = UiKit.Measure(label, fs);
                float w = size.x + fs * 1.2f;
                float ph = fs * 1.7f;
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - ph * 0.5f, w, ph);
                r = PushBelowOccupied(r, H * 0.008f);
                occupied.Add(r);
                Color c = h.Accent;
                UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.88f), new Color(c.r, c.g, c.b, 0.8f), 2f, ph * 0.45f);
                UiKit.Text(r, label, fs, c);
            }
        }

        /// <summary>
        /// The camera follows the player, so labels can overlap the card and each other. Move them down to the
        /// first free spot.
        /// </summary>
        private Rect PushBelowOccupied(Rect r, float gap)
        {
            for (int i = 0; i < occupied.Count; i++)
            {
                if (!occupied[i].Overlaps(r)) continue;
                r.y = occupied[i].yMax + gap;
                i = -1; // check everything again in the new spot; r.y only grows, so the loop ends
            }
            return r;
        }

        private static void DrawPill(string text, float y, int fontSize, Color textColor, float alpha)
        {
            Vector2 size = UiKit.Measure(text, fontSize);
            float w = size.x + fontSize * 1.4f;
            float h = fontSize * 1.7f;
            var r = new Rect((Screen.width - w) * 0.5f, y, w, h);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.8f * alpha), new Color(textColor.r, textColor.g, textColor.b, 0.4f * alpha), 2f, h * 0.45f);
            UiKit.Text(r, text, fontSize, textColor);
        }
    }
}
