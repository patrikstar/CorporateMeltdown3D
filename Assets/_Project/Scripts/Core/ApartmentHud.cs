using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Интерфейс квартиры: плашка «завтрашняя работа» с названием компании, подписи над точками
    /// взаимодействия (дверь, план, шкаф со снаряжением) и всплывающие сообщения.
    /// </summary>
    public class ApartmentHud : MonoBehaviour
    {
        private static ApartmentHud instance;

        private string toast;
        private float toastUntil;
        private Camera cam;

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
            // Пока открыто окно (план, шкафы), подписи точек и баннер не рисуем, чтобы они не лезли поверх.
            bool fullscreenOpen = PlanViewer.IsOpen || StashViewer.IsOpen;
            if (!fullscreenOpen) DrawJobBanner(H);
            if (!fullscreenOpen && !WardrobeViewer.IsOpen) DrawHotspotLabels(H);

            if (fullscreenOpen || WardrobeViewer.IsOpen) return;

            if (Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(toast))
            {
                float a = Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.5f);
                DrawPill(toast, H * 0.82f, Mathf.RoundToInt(H * 0.038f), new Color(1f, 0.88f, 0.45f, a), a);
            }
            else
            {
                DrawPill("Tap the door when you are ready to go", H * 0.9f, Mathf.RoundToInt(H * 0.03f), new Color(0.8f, 0.83f, 0.9f, 0.9f), 0.9f);
            }
        }

        private static void DrawJobBanner(float H)
        {
            CompanyDefinition c = ApartmentFlow.Target;
            float w = H * 0.8f;
            var r = new Rect((Screen.width - w) * 0.5f, 14f, w, H * 0.13f);
            Color accent = c != null ? c.accent : Color.white;

            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.88f), new Color(accent.r, accent.g, accent.b, 0.6f), 2f, r.height * 0.3f);
            UiKit.Text(new Rect(r.x, r.y + r.height * 0.06f, r.width, r.height * 0.28f), "TOMORROW'S JOB",
                Mathf.RoundToInt(H * 0.024f), new Color(0.7f, 0.74f, 0.82f));
            UiKit.Text(new Rect(r.x, r.y + r.height * 0.3f, r.width, r.height * 0.42f),
                c != null ? c.displayName : "No job selected", Mathf.RoundToInt(H * 0.05f), accent);
            if (c != null)
                UiKit.Text(new Rect(r.x, r.y + r.height * 0.7f, r.width, r.height * 0.26f), c.tagline,
                    Mathf.RoundToInt(H * 0.025f), new Color(0.82f, 0.85f, 0.92f), TextAnchor.MiddleCenter, false);
        }

        private void DrawHotspotLabels(float H)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < Gameplay.ApartmentHotspot.All.Count; i++)
            {
                Gameplay.ApartmentHotspot h = Gameplay.ApartmentHotspot.All[i];
                Vector3 sp = cam.WorldToScreenPoint(h.LabelWorldPosition);
                if (sp.z <= 0f) continue;

                int fs = Mathf.RoundToInt(H * 0.03f);
                Vector2 size = UiKit.Measure(h.Label, fs);
                float w = size.x + fs * 1.2f;
                float ph = fs * 1.7f;
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - ph * 0.5f, w, ph);
                Color c = h.Accent;
                UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.88f), new Color(c.r, c.g, c.b, 0.8f), 2f, ph * 0.45f);
                UiKit.Text(r, h.Label, fs, c);
            }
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
