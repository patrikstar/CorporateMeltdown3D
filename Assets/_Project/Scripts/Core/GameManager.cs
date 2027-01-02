using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Game state: lives, win (reached the exit), loss, restart on tap. HudView draws the interface with UI
    /// Toolkit.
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

        /// <summary>Where the staff go at the end of the day (the office exit).</summary>
        public Vector3 ExitPosition => exitPoint != null ? exitPoint.position : (player != null ? player.position : Vector3.zero);

        /// <summary>Resets lives: the next level starts with a full set.</summary>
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

            // The day clock, events and the news feed are only for company levels, not for the tutorial.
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

            // A pause, so that the last tap in the level does not restart it at once.
            if (Time.unscaledTime - stateChangedAt < 0.4f) return;

            // A win in a company level: back to the apartment.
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
