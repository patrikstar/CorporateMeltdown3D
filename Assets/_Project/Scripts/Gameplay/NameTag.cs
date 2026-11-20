using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Подпись над персонажем: имя и должность. Рисуется через OnGUI с чёрной обводкой.
    /// Появляется, только когда игрок ближе showRadius, и плавно гаснет у границы радиуса.
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        [SerializeField] private string label;
        [SerializeField] private float headHeight = 2.1f;
        [SerializeField] private Transform player;
        [SerializeField] private float showRadius = 7f;

        private Camera cam;
        private GUIStyle style;

        public void Configure(string text, Transform playerTransform, float radius = 7f)
        {
            label = text;
            player = playerTransform;
            showRadius = radius;
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(label) || Event.current.type != EventType.Repaint) return;

            if (cam == null) cam = Camera.main;
            if (cam == null || player == null) return;

            // Прозрачность: полностью видна на 70% радиуса и ближе, дальше плавно гаснет.
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            float alpha = Mathf.Clamp01((showRadius - distance) / (showRadius * 0.3f));
            if (alpha <= 0f) return;

            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z <= 0f) return;

            int fontSize = Mathf.Max(8, Mathf.RoundToInt(Screen.height * 0.0125f));
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Normal, wordWrap = false, clipping = TextClipping.Overflow };
            }
            style.fontSize = fontSize;

            var rect = new Rect(sp.x - 150f, Screen.height - sp.y - fontSize, 300f, fontSize * 1.6f);

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            style.normal.textColor = Color.black;
            for (int dx = -1; dx <= 1; dx += 2)
            {
                for (int dy = -1; dy <= 1; dy += 2)
                    GUI.Label(new Rect(rect.x + dx * 1f, rect.y + dy * 1f, rect.width, rect.height), label, style);
            }

            style.normal.textColor = Color.white;
            GUI.Label(rect, label, style);

            GUI.color = previous;
        }
    }
}
