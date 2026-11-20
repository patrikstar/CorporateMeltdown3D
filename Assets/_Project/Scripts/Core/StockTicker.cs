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
        private GUIStyle style;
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
            int size = Mathf.RoundToInt(Screen.height * 0.04f);
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
            style.fontSize = size;

            Color previous = GUI.color;

            GUI.color = GoalReached ? new Color(0.4f, 1f, 0.5f) : Color.white;
            string arrow = price < startPrice ? "  v" : "";
            GUI.Label(new Rect(Screen.width * 0.4f, 10f, Screen.width * 0.6f - 20f, size * 1.6f),
                "ACME  $" + price.ToString("0.0") + arrow, style);

            GUI.color = Color.white;
            string goal = GoalReached ? "Goal reached: get to the exit!" : "Prank the boss: stock below $" + targetPrice.ToString("0");
            style.fontSize = Mathf.RoundToInt(size * 0.6f);
            GUI.Label(new Rect(Screen.width * 0.3f, 10f + size * 1.3f, Screen.width * 0.7f - 20f, size), goal, style);

            if (Time.unscaledTime - lastLabelTime < 2.5f)
            {
                GUI.color = new Color(1f, 0.85f, 0.2f);
                style.alignment = TextAnchor.MiddleCenter;
                style.fontSize = Mathf.RoundToInt(size * 1.4f);
                GUI.Label(new Rect(0f, Screen.height * 0.25f, Screen.width, size * 2f),
                    lastLabel + "  " + lastDelta.ToString("+0.0;-0.0") + "$", style);
                style.alignment = TextAnchor.UpperRight;
            }

            if (Time.unscaledTime < securityMsgUntil)
            {
                GUI.color = new Color(1f, 0.4f, 0.35f);
                style.alignment = TextAnchor.MiddleCenter;
                style.fontSize = Mathf.RoundToInt(size * 0.9f);
                GUI.Label(new Rect(0f, Screen.height * 0.25f + size * 2.1f, Screen.width, size * 1.5f),
                    "Security is now on patrol!", style);
                style.alignment = TextAnchor.UpperRight;
            }

            GUI.color = previous;
        }
    }
}
