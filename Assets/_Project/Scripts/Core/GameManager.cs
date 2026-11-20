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
        private GUIStyle livesStyle;
        private GUIStyle messageStyle;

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
            int size = Mathf.RoundToInt(Screen.height * 0.045f);

            if (livesStyle == null)
            {
                livesStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Bold };
                messageStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }
            livesStyle.fontSize = size;
            messageStyle.fontSize = Mathf.RoundToInt(size * 1.4f);

            GUI.Label(new Rect(20f, 10f, Screen.width * 0.5f, size * 2f), "Lives: " + livesLeft, livesStyle);

            string message = null;
            switch (State)
            {
                case GameState.Caught: message = "CAUGHT!\ntap to retry"; break;
                case GameState.GameOver: message = "GAME OVER\ntap to restart"; break;
                case GameState.Won: message = "YOU ESCAPED!\ntap to play again"; break;
            }

            if (message != null)
                GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), message, messageStyle);
        }
    }
}
