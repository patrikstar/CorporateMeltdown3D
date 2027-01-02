using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Облачко с репликой над головой персонажа. Рисуется через OnGUI в экранных координатах.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [SerializeField] private float headHeight = 2.6f;

        private string text;
        private float until;
        private Camera cam;

        public void Say(string line, float seconds)
        {
            text = Loc.T(line);
            until = Time.time + seconds;
        }

        public bool IsSpeaking => !string.IsNullOrEmpty(text) && Time.time <= until;

        public void Hide()
        {
            text = null;
        }

        private void OnEnable()
        {
            WorldLabelLayer.Ensure();
            WorldLabelLayer.Bubbles.Add(this);
        }

        private void OnDisable()
        {
            WorldLabelLayer.Bubbles.Remove(this);
        }

        /// <summary>Вызывается WorldLabelLayer в событии Repaint.</summary>
        internal void DrawBubble()
        {
            if (string.IsNullOrEmpty(text) || Time.time > until) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z <= 0f) return;

            int fontSize = Mathf.Max(9, Mathf.RoundToInt(Screen.height * 0.018f));
            float pad = fontSize * 0.7f;
            float maxWidth = Screen.width * 0.22f;
            float width = Mathf.Min(UiKit.Measure(text, fontSize).x, maxWidth);
            float height = UiKit.MeasureHeight(text, fontSize, width, true);

            float tail = fontSize * 0.7f;
            var rect = new Rect(sp.x - width * 0.5f - pad, Screen.height - sp.y - height - pad * 2f - tail, width + pad * 2f, height + pad * 2f);

            Color ink = new Color(0.1f, 0.1f, 0.14f);
            UiKit.PanelOutlined(rect, Color.white, ink, 2f, fontSize * 0.9f);

            // Хвостик облачка.
            var tailBig = new Rect(sp.x - tail * 0.6f, rect.yMax - 1f, tail * 1.2f, tail * 1.2f);
            UiKit.Arrow(tailBig, false, ink);
            var tailSmall = new Rect(sp.x - tail * 0.45f, rect.yMax - 3f, tail * 0.9f, tail * 0.9f);
            UiKit.Arrow(tailSmall, false, Color.white);

            UiKit.Text(new Rect(rect.x + pad, rect.y + pad, width, height), text, fontSize, ink, TextAnchor.UpperCenter, true, true, false);
        }
    }
}
