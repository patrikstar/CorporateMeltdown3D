using UnityEngine;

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
        private GUIStyle style;

        public void Say(string line, float seconds)
        {
            text = line;
            until = Time.time + seconds;
        }

        public bool IsSpeaking => !string.IsNullOrEmpty(text) && Time.time <= until;

        public void Hide()
        {
            text = null;
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(text) || Time.time > until) return;
            if (Event.current.type != EventType.Repaint) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z <= 0f) return;

            int fontSize = Mathf.Max(9, Mathf.RoundToInt(Screen.height * 0.018f));
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Normal,
                    wordWrap = true
                };
                style.normal.textColor = Color.black;
            }
            style.fontSize = fontSize;

            var content = new GUIContent(text);
            float maxWidth = Screen.width * 0.22f;
            float width = Mathf.Min(style.CalcSize(content).x, maxWidth);
            float height = style.CalcHeight(content, width);
            float pad = fontSize * 0.4f;

            var rect = new Rect(sp.x - width * 0.5f - pad, Screen.height - sp.y - height - pad * 2f, width + pad * 2f, height + pad * 2f);

            Color previous = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.Label(new Rect(rect.x + pad, rect.y + pad, width, height), text, style);
            GUI.color = previous;
        }
    }
}
