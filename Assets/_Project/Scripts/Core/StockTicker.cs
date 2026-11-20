using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Цена акций компании: заменяет рейтинг из Neighbours from Hell.
    /// Пранки роняют цену. Выход открывается, когда цена упала до цели.
    /// </summary>
    public class StockTicker : MonoBehaviour
    {
        public static StockTicker Instance { get; private set; }

        [SerializeField] private float startPrice = 100f;
        [SerializeField] private float targetPrice = 90f;

        private float price;
        private string lastLabel;
        private float lastLabelTime = -100f;
        private float lastDelta;
        private bool securityAnnounced;
        private float securityMsgUntil;

        public float Price => price;
        public bool GoalReached => price <= targetPrice;

        private void Awake()
        {
            Instance = this;
            price = startPrice;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.PrankScored += OnPrankScored;
        }

        private void OnDisable()
        {
            GameEvents.PrankScored -= OnPrankScored;
        }

        private void OnPrankScored(float delta, string label)
        {
            price = Mathf.Max(0f, price + delta);
            lastDelta = delta;
            lastLabel = label;
            lastLabelTime = Time.unscaledTime;

            if (!securityAnnounced)
            {
                securityAnnounced = true;
                securityMsgUntil = Time.unscaledTime + 3.5f;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            float pw = H * 0.44f;
            float ph = H * 0.15f;
            float pad = ph * 0.12f;
            var panel = new Rect(Screen.width - pw - 16f, 12f, pw, ph);

            UiKit.PanelOutlined(panel, new Color(0.07f, 0.08f, 0.12f, 0.88f), new Color(1f, 1f, 1f, 0.14f), 2f, ph * 0.22f);

            UiKit.Text(new Rect(panel.x + pad, panel.y + pad * 0.5f, pw * 0.5f, ph * 0.26f), "ACME CORP",
                Mathf.RoundToInt(H * 0.022f), new Color(0.7f, 0.74f, 0.82f), TextAnchor.MiddleLeft);

            Color priceColor = GoalReached ? new Color(0.45f, 1f, 0.55f) : Color.white;
            UiKit.Text(new Rect(panel.x + pad, panel.y + ph * 0.26f, pw * 0.62f, ph * 0.42f), "$" + price.ToString("0.0"),
                Mathf.RoundToInt(H * 0.065f), priceColor, TextAnchor.MiddleLeft);

            // Тренд: стрелка вниз (красная), вверх (зелёная) или ровная линия.
            float change = price - startPrice;
            bool down = change < -0.05f;
            bool up = change > 0.05f;
            Color trend = down ? new Color(1f, 0.35f, 0.3f) : up ? new Color(0.35f, 0.9f, 0.45f) : new Color(0.6f, 0.64f, 0.72f);

            float recent = Mathf.Clamp01(1f - (Time.unscaledTime - lastLabelTime) / 1.5f);
            float asz = ph * 0.38f * (1f + 0.35f * recent);
            var center = new Vector2(panel.xMax - pad - ph * 0.45f, panel.y + ph * 0.34f);
            var arrowRect = new Rect(center.x - asz * 0.5f, center.y - asz * 0.5f, asz, asz);

            if (down || up)
            {
                UiKit.Arrow(arrowRect, up, trend);
            }
            else
            {
                float bw = ph * 0.34f;
                UiKit.Panel(new Rect(center.x - bw * 0.5f, center.y - ph * 0.03f, bw, ph * 0.06f), trend, ph * 0.03f);
            }

            UiKit.Text(new Rect(center.x - ph * 0.6f, panel.y + ph * 0.54f, ph * 1.2f, ph * 0.2f), change.ToString("+0.0;-0.0;0.0"),
                Mathf.RoundToInt(H * 0.026f), trend);

            // Полоса до цели.
            float f = Mathf.Clamp01((startPrice - price) / Mathf.Max(0.01f, startPrice - targetPrice));
            var bar = new Rect(panel.x + pad, panel.yMax - pad - ph * 0.09f, pw * 0.6f, ph * 0.09f);
            UiKit.Panel(bar, new Color(1f, 1f, 1f, 0.12f), bar.height * 0.5f);
            if (f > 0.01f)
                UiKit.Panel(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * f), bar.height),
                    Color.Lerp(new Color(1f, 0.75f, 0.2f), new Color(0.35f, 0.9f, 0.45f), f), bar.height * 0.5f);
            UiKit.Text(new Rect(bar.xMax + 6f, bar.y - ph * 0.06f, ph * 0.7f, ph * 0.2f), "$" + targetPrice.ToString("0"),
                Mathf.RoundToInt(H * 0.022f), new Color(0.7f, 0.74f, 0.82f), TextAnchor.MiddleLeft);

            // Всплывающая подпись пранка.
            float age = Time.unscaledTime - lastLabelTime;
            if (age < 2.5f && !string.IsNullOrEmpty(lastLabel))
            {
                float a = Mathf.Clamp01((2.5f - age) / 0.6f);
                float rise = Mathf.Min(age, 0.5f) * H * 0.06f;
                DrawPill(lastLabel + "   " + lastDelta.ToString("+0.0;-0.0") + "$", H * 0.27f - rise,
                    Mathf.RoundToInt(H * 0.055f), new Color(1f, 0.85f, 0.25f, a), a);
            }

            if (Time.unscaledTime < securityMsgUntil)
            {
                float a = Mathf.Clamp01((securityMsgUntil - Time.unscaledTime) / 0.6f);
                DrawPill("Security is now on patrol!", H * 0.27f + H * 0.1f,
                    Mathf.RoundToInt(H * 0.045f), new Color(1f, 0.42f, 0.38f, a), a);
            }
        }

        private static void DrawPill(string text, float y, int fontSize, Color textColor, float alpha)
        {
            Vector2 size = UiKit.Measure(text, fontSize);
            float w = size.x + fontSize * 1.4f;
            float h = fontSize * 1.7f;
            var r = new Rect((Screen.width - w) * 0.5f, y, w, h);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.82f * alpha), new Color(textColor.r, textColor.g, textColor.b, 0.5f * alpha), 2f, h * 0.45f);
            UiKit.Text(r, text, fontSize, textColor);
        }
    }
}
