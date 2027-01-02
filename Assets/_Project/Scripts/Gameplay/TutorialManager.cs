using UnityEngine;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Interactive tutorial in a small room: walking, camera, picking up and selecting a banana, a trap for the
    /// boss, then an escape from the guard to the exit. Skip is always available. Hints and buttons are drawn
    /// with OnGUI, taps on them are handled by hand.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        private enum Step { Walk, Camera, PickUp, Select, Place, Wait, Sneak, Done }

        private const int StepCount = 7;

        private static Step resumeStep = Step.Walk;

        [SerializeField] private Transform player;
        [SerializeField] private GameObject ring;
        [SerializeField] private Transform exitPoint;

        private Step step;
        private float dragSum;
        private float zoomSum;
        private bool placed;
        private bool caught;
        private float caughtAt;


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            resumeStep = Step.Walk;
        }

        public void Configure(Transform playerTransform, GameObject ringObject, Transform exit)
        {
            player = playerTransform;
            ring = ringObject;
            exitPoint = exit;
        }

        private void Awake()
        {
            step = resumeStep;
            resumeStep = Step.Walk;
        }

        private void Start()
        {
            if (ring != null) ring.SetActive(step == Step.Walk);

            // After being caught, return to the guard step: wake the guard in advance.
            if (step == Step.Sneak) Invoke(nameof(WakeGuard), 0.4f);
        }

        private void WakeGuard()
        {
            GameEvents.RaisePrankScored(0f, "");
        }

        private void OnEnable()
        {
            GameInput.Tapped += OnTapped;
            GameInput.Dragged += OnDragged;
            GameInput.Zoomed += OnZoomed;
            BananaPeelTrap.Placed += OnPlaced;
            GameEvents.PrankScored += OnPrank;
            GameEvents.PlayerSpotted += OnSpotted;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            GameInput.Dragged -= OnDragged;
            GameInput.Zoomed -= OnZoomed;
            BananaPeelTrap.Placed -= OnPlaced;
            GameEvents.PrankScored -= OnPrank;
            GameEvents.PlayerSpotted -= OnSpotted;
        }

        private void OnDragged(Vector2 delta) { dragSum += delta.magnitude; }
        private void OnZoomed(float amount) { zoomSum += Mathf.Abs(amount); }
        private void OnPlaced() { placed = true; }

        private void OnPrank(float delta, string label)
        {
            if (step == Step.Wait && delta < 0f) SetStep(Step.Sneak);
        }

        private void OnSpotted(NpcController by)
        {
            if (step != Step.Sneak || caught) return;
            caught = true;
            caughtAt = Time.unscaledTime;
        }

        private void SetStep(Step next)
        {
            step = next;
            if (ring != null) ring.SetActive(step == Step.Walk);
            if (step == Step.Done)
            {
                Progress.TutorialSeen = true;
            }
        }

        private float FlatDistance(Transform a, Transform b)
        {
            Vector3 d = a.position - b.position;
            d.y = 0f;
            return d.magnitude;
        }

        private void Update()
        {
            if (caught)
            {
                if (Time.unscaledTime - caughtAt > 2.2f)
                {
                    resumeStep = Step.Sneak;
                    SceneManager.LoadScene(SceneNames.Tutorial);
                }
                return;
            }

            Inventory inv = Inventory.Instance;

            switch (step)
            {
                case Step.Walk:
                    if (player != null && ring != null && FlatDistance(player, ring.transform) < 1.1f) SetStep(Step.Camera);
                    break;
                case Step.Camera:
                    if (dragSum > 60f && zoomSum > 0.04f) SetStep(Step.PickUp);
                    break;
                case Step.PickUp:
                    if (inv != null && inv.Count > 0) SetStep(Step.Select);
                    break;
                case Step.Select:
                    if (inv != null && inv.HasSelection) SetStep(Step.Place);
                    else if (inv != null && inv.Count == 0) SetStep(Step.PickUp);
                    break;
                case Step.Place:
                    if (placed) SetStep(Step.Wait);
                    else if (inv != null && !inv.HasSelection) SetStep(inv.Count > 0 ? Step.Select : Step.PickUp);
                    break;
                case Step.Wait:
                    // If the peel is down but the boss did not step on it, the player can pick up a new one and
                    // try again.
                    break;
                case Step.Sneak:
                    if (player != null && exitPoint != null && FlatDistance(player, exitPoint) < 1.3f) SetStep(Step.Done);
                    break;
            }
        }

        // ---------- button input ----------

        private Rect SkipRect => new Rect(Screen.width - Screen.height * 0.26f, Screen.height * 0.02f, Screen.height * 0.24f, Screen.height * 0.08f);
        private Rect PlayRect => new Rect(Screen.width * 0.5f - Screen.height * 0.3f, Screen.height * 0.55f, Screen.height * 0.28f, Screen.height * 0.1f);
        private Rect ReplayRect => new Rect(Screen.width * 0.5f + Screen.height * 0.02f, Screen.height * 0.55f, Screen.height * 0.28f, Screen.height * 0.1f);

        private void OnTapped(Vector2 screenPosition)
        {
            if (PauseMenu.ConsumesTap(screenPosition)) return;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (step == Step.Done)
            {
                if (PlayRect.Contains(gui)) StartGame();
                else if (ReplayRect.Contains(gui)) SceneManager.LoadScene(SceneNames.Tutorial);
                return;
            }

            if (SkipRect.Contains(gui)) StartGame();
        }

        private void StartGame()
        {
            Progress.TutorialSeen = true;
            SceneManager.LoadScene(SceneNames.Office);
        }

        // ---------- interface ----------

        private string StepText()
        {
            switch (step)
            {
                case Step.Walk: return Loc.T("Welcome, intern! Tap the floor to walk to the glowing ring.");
                case Step.Camera: return Loc.T("Drag to look around, pinch (mouse wheel) to zoom.");
                case Step.PickUp: return Loc.T("Tap the banana peel on the desk to pick it up.");
                case Step.Select: return Loc.T("Tap the banana in your inventory to select it.");
                case Step.Place: return Loc.T("Tap the floor on the boss's path (the long rug) to place it.");
                case Step.Wait: return Loc.T("Wait for the purple boss to step on it...");
                case Step.Sneak: return Loc.T("Security woke up! Stay out of the guard's sight and reach the green exit.");
                default: return Loc.T("You are ready!");
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            float W = Screen.width;
            Color panel = new Color(0.07f, 0.08f, 0.12f, 0.9f);
            Color rim = new Color(1f, 1f, 1f, 0.16f);

            if (step == Step.Done)
            {
                var card = new Rect(W * 0.5f - H * 0.55f, H * 0.14f, H * 1.1f, H * 0.52f);
                UiKit.PanelOutlined(card, panel, new Color(0.45f, 1f, 0.55f, 0.6f), 3f, H * 0.04f);
                UiKit.Text(new Rect(card.x, card.y + card.height * 0.05f, card.width, card.height * 0.2f), Loc.T("You are ready!"),
                    Mathf.RoundToInt(H * 0.07f), new Color(0.45f, 1f, 0.55f));
                UiKit.Text(new Rect(card.x + card.width * 0.06f, card.y + card.height * 0.28f, card.width * 0.88f, card.height * 0.34f),
                    Loc.T("Drop the stock below $90, then escape.\nMore pranks wait in the office: wet floor, salty coffee, the server rack and the fire alarm."),
                    Mathf.RoundToInt(H * 0.03f), new Color(0.85f, 0.87f, 0.93f), TextAnchor.MiddleCenter, false, true);
                DrawButton(PlayRect, Loc.T("PLAY"), new Color(0.2f, 0.65f, 0.35f));
                DrawButton(ReplayRect, Loc.T("REPLAY"), new Color(0.3f, 0.4f, 0.6f));
                return;
            }

            var hint = new Rect(W * 0.08f, H * 0.02f, W * 0.64f, H * 0.17f);
            UiKit.PanelOutlined(hint, panel, rim, 2f, H * 0.035f);
            UiKit.Text(new Rect(hint.x, hint.y + H * 0.008f, hint.width, H * 0.04f),
                Loc.T("TUTORIAL") + "  " + ((int)step + 1) + "/" + StepCount, Mathf.RoundToInt(H * 0.026f), new Color(1f, 0.85f, 0.3f));
            UiKit.Text(new Rect(hint.x + hint.width * 0.04f, hint.y + H * 0.05f, hint.width * 0.92f, H * 0.115f),
                StepText(), Mathf.RoundToInt(H * 0.04f), Color.white, TextAnchor.MiddleCenter, true, true);

            DrawButton(SkipRect, Loc.T("SKIP >>"), new Color(0.35f, 0.37f, 0.45f));

            if (caught)
            {
                var c = new Rect(W * 0.5f - H * 0.45f, H * 0.4f, H * 0.9f, H * 0.2f);
                UiKit.PanelOutlined(c, new Color(0.15f, 0.05f, 0.05f, 0.92f), new Color(1f, 0.4f, 0.35f, 0.7f), 3f, H * 0.04f);
                UiKit.Text(new Rect(c.x, c.y, c.width, c.height * 0.55f), Loc.T("CAUGHT!"), Mathf.RoundToInt(H * 0.07f), new Color(1f, 0.45f, 0.4f));
                UiKit.Text(new Rect(c.x, c.y + c.height * 0.55f, c.width, c.height * 0.35f), Loc.T("Stay out of the guard's sight. Retrying..."),
                    Mathf.RoundToInt(H * 0.03f), new Color(0.9f, 0.85f, 0.85f), TextAnchor.MiddleCenter, false);
            }
        }

        private static void DrawPanel(Rect r)
        {
            UiKit.Panel(r, new Color(0.08f, 0.09f, 0.12f, 0.88f));
        }

        private void DrawButton(Rect r, string text, Color color)
        {
            UiKit.PanelOutlined(r, color, new Color(1f, 1f, 1f, 0.25f), 2f, r.height * 0.3f);
            UiKit.Text(r, text, Mathf.RoundToInt(Screen.height * 0.04f), Color.white);
        }
    }
}
