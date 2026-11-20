using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Состояние игры: жизни, победа (дошли до выхода), поражение, рестарт по тапу.
    /// Для серого прототипа интерфейс рисуется через OnGUI.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private int startLives = 3;
        [SerializeField] private Transform player;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private float exitRadius = 1.2f;

        private static int livesLeft = -1;

        private float stateChangedAt;

        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;
        public int Lives => livesLeft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            livesLeft = -1;
            Instance = null;
        }

        public void Configure(Transform playerTransform, Transform exit)
        {
            player = playerTransform;
            exitPoint = exit;
        }

        private void Awake()
        {
            Instance = this;
            if (livesLeft < 0) livesLeft = startLives;
        }

        private void OnEnable()
        {
            GameEvents.PlayerSpotted += OnPlayerSpotted;
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameEvents.PlayerSpotted -= OnPlayerSpotted;
            GameInput.Tapped -= OnTapped;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnPlayerSpotted(Gameplay.NpcController by)
        {
            if (State != GameState.Playing) return;

            livesLeft--;
            State = livesLeft > 0 ? GameState.Caught : GameState.GameOver;
            stateChangedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (State != GameState.Playing) return;
            if (player == null || exitPoint == null) return;

            Vector3 toExit = player.position - exitPoint.position;
            toExit.y = 0f;
            if (toExit.magnitude <= exitRadius && (StockTicker.Instance == null || StockTicker.Instance.GoalReached))
            {
                State = GameState.Won;
                stateChangedAt = Time.unscaledTime;
            }
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (State == GameState.Playing) return;
            if (PrankList.ConsumesTap(screenPosition)) return;

            // Пауза, чтобы последний тап по уровню не перезапустил его мгновенно.
            if (Time.unscaledTime - stateChangedAt < 0.4f) return;

            if (State == GameState.GameOver || State == GameState.Won) livesLeft = -1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float H = Screen.height;

            // Жизни: сердечки в плашке слева сверху.
            float heart = H * 0.055f;
            float gap = heart * 0.15f;
            float pad = heart * 0.3f;
            var bg = new Rect(16f, 12f, pad * 2f + startLives * heart + (startLives - 1) * gap, heart + pad * 2f);
            UiKit.PanelOutlined(bg, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(1f, 1f, 1f, 0.14f), 2f, bg.height * 0.4f);
            for (int i = 0; i < startLives; i++)
            {
                bool alive = i < livesLeft;
                UiKit.Heart(new Rect(bg.x + pad + i * (heart + gap), bg.y + pad, heart, heart),
                    alive ? new Color(1f, 0.28f, 0.35f) : new Color(0.3f, 0.32f, 0.4f, 0.8f));
            }

            string title = null;
            string subtitle = null;
            Color color = Color.white;
            switch (State)
            {
                case GameState.Caught: title = "CAUGHT!"; subtitle = "tap to retry"; color = new Color(1f, 0.45f, 0.4f); break;
                case GameState.GameOver: title = "GAME OVER"; subtitle = "tap to restart"; color = new Color(1f, 0.4f, 0.4f); break;
                case GameState.Won: title = "YOU ESCAPED!"; subtitle = "tap to play again"; color = new Color(0.45f, 1f, 0.55f); break;
            }

            if (title == null) return;

            UiKit.Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.5f), 0f);
            var card = new Rect(Screen.width * 0.5f - H * 0.4f, H * 0.5f - H * 0.17f, H * 0.8f, H * 0.34f);
            UiKit.PanelOutlined(card, new Color(0.08f, 0.09f, 0.13f, 0.95f), new Color(color.r, color.g, color.b, 0.6f), 3f, H * 0.04f);
            UiKit.Text(new Rect(card.x, card.y + card.height * 0.12f, card.width, card.height * 0.48f), title, Mathf.RoundToInt(H * 0.085f), color);
            UiKit.Text(new Rect(card.x, card.y + card.height * 0.62f, card.width, card.height * 0.22f), subtitle,
                Mathf.RoundToInt(H * 0.035f), new Color(0.8f, 0.83f, 0.9f), TextAnchor.MiddleCenter, false);
        }
    }
}
