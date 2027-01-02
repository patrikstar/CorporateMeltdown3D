using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Label above a character: name and job title. Drawn with OnGUI with a black outline. It appears only when
    /// the player is closer than showRadius and fades smoothly at the edge of the radius.
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        [SerializeField] private string label;
        [SerializeField] private float headHeight = 2.1f;
        [SerializeField] private Transform player;
        [SerializeField] private float showRadius = 7f;

        private Camera cam;

        public void Configure(string text, Transform playerTransform, float radius = 7f)
        {
            label = text;
            player = playerTransform;
            showRadius = radius;
        }

        private void OnEnable()
        {
            WorldLabelLayer.Ensure();
            WorldLabelLayer.Tags.Add(this);
        }

        private void OnDisable()
        {
            WorldLabelLayer.Tags.Remove(this);
        }

        /// <summary>Called by WorldLabelLayer in the Repaint event.</summary>
        internal void DrawLabel()
        {
            if (string.IsNullOrEmpty(label)) return;

            if (cam == null) cam = Camera.main;
            if (cam == null || player == null) return;

            // Opacity: fully visible at 70% of the radius and closer, then it fades.
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            float alpha = Mathf.Clamp01((showRadius - distance) / (showRadius * 0.3f));
            if (alpha <= 0f) return;

            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z <= 0f) return;

            int fontSize = Mathf.Max(8, Mathf.RoundToInt(Screen.height * 0.0125f));
            string text = Loc.T(label);
            Vector2 size = UiKit.Measure(text, fontSize, false);
            float w = size.x + fontSize * 1.1f;
            float h = fontSize * 1.6f;
            var rect = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h, w, h);

            UiKit.Panel(rect, new Color(0.06f, 0.07f, 0.1f, 0.6f * alpha), h * 0.5f);
            UiKit.Text(rect, text, fontSize, new Color(1f, 1f, 1f, alpha), TextAnchor.MiddleCenter, false, false, false);
        }
    }
}
