using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// The company's stock price. Pranks lower it, and the exit opens when it reaches the target.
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
        public float StartPrice => startPrice;
        public float TargetPrice => targetPrice;
        public string LastLabel => lastLabel;
        public float LastLabelTime => lastLabelTime;
        public float LastDelta => lastDelta;
        public float SecurityMsgUntil => securityMsgUntil;
        public bool GoalReached => price <= targetPrice;

        /// <summary>
        /// Guards catch the player only after the first prank: until then the player is an ordinary employee.
        /// </summary>
        public static bool SecurityAlerted => Instance == null || Instance.securityAnnounced;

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
    }
}
