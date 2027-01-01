using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Состояние игры: жизни, победа (дошли до выхода), поражение, рестарт по тапу.
    /// Интерфейс (HUD) рисует HudView на UI Toolkit.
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
        public int StartLives => startLives;

        /// <summary>Куда уходят сотрудники в конце дня (выход из офиса).</summary>
        public Vector3 ExitPosition => exitPoint != null ? exitPoint.position : (player != null ? player.position : Vector3.zero);

        /// <summary>Сбрасывает жизни: следующий уровень начнётся с полным запасом.</summary>
        public static void ResetLives()
        {
            livesLeft = -1;
        }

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
            if (GetComponent<HudView>() == null) gameObject.AddComponent<HudView>();

            // Часы дня, события и лента новостей: только в уровнях компаний (не в обучении).
            string scene = SceneManager.GetActiveScene().name;
            if (scene == SceneNames.Warmup || scene == SceneNames.Office || scene == SceneNames.Warehouse || scene == SceneNames.TvStudio
                || scene == SceneNames.Airport)
            {
                if (GetComponent<GameClock>() == null) gameObject.AddComponent<GameClock>();
                if (GetComponent<NewsDirector>() == null) gameObject.AddComponent<NewsDirector>();
                if (GetComponent<NewsFeedView>() == null) gameObject.AddComponent<NewsFeedView>();
                if (GetComponent<Gameplay.NpcReactions>() == null) gameObject.AddComponent<Gameplay.NpcReactions>();
                if (GetComponent<Gameplay.FakeEmail>() == null) gameObject.AddComponent<Gameplay.FakeEmail>();
            }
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
                GameSession.ReportLevelWon();
            }
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (State == GameState.Playing) return;
            if (PrankList.ConsumesTap(screenPosition)) return;

            // Пауза, чтобы последний тап по уровню не перезапустил его мгновенно.
            if (Time.unscaledTime - stateChangedAt < 0.4f) return;

            // Победа в уровне компании: возвращаемся в квартиру.
            if (State == GameState.Won && GameSession.Current != null && ApartmentFlow.CanLoadApartment)
            {
                GameSession.AdvanceAfterWin();
                livesLeft = -1;
                SceneManager.LoadScene(SceneNames.Apartment);
                return;
            }

            if (State == GameState.GameOver || State == GameState.Won) livesLeft = -1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }
    }
}
