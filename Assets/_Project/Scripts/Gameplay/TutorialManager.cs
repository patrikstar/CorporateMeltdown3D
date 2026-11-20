using UnityEngine;
using UnityEngine.SceneManagement;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Интерактивный туториал в маленькой комнате: ходьба, камера, подбор и выбор банана,
    /// ловушка для босса, потом побег от охранника к выходу. Skip всегда доступен.
    /// Подсказки и кнопки рисуются через OnGUI, тапы по ним ловятся вручную.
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

        private GUIStyle cardStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;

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

            // После поимки возвращаемся к этапу с охранником: будим его заранее.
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
                    // Если кожура положена, а босс не наступил, игрок может подобрать новую и повторить.
                    break;
                case Step.Sneak:
                    if (player != null && exitPoint != null && FlatDistance(player, exitPoint) < 1.3f) SetStep(Step.Done);
                    break;
            }
        }

        // ---------- ввод по кнопкам ----------

        private Rect SkipRect => new Rect(Screen.width - Screen.height * 0.26f, Screen.height * 0.02f, Screen.height * 0.24f, Screen.height * 0.08f);
        private Rect PlayRect => new Rect(Screen.width * 0.5f - Screen.height * 0.3f, Screen.height * 0.55f, Screen.height * 0.28f, Screen.height * 0.1f);
        private Rect ReplayRect => new Rect(Screen.width * 0.5f + Screen.height * 0.02f, Screen.height * 0.55f, Screen.height * 0.28f, Screen.height * 0.1f);

        private void OnTapped(Vector2 screenPosition)
        {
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

        // ---------- интерфейс ----------

        private string StepText()
        {
            switch (step)
            {
                case Step.Walk: return "Welcome, intern! Tap the floor to walk to the glowing ring.";
                case Step.Camera: return "Drag to look around, pinch (mouse wheel) to zoom.";
                case Step.PickUp: return "Tap the banana peel on the desk to pick it up.";
                case Step.Select: return "Tap the banana in your inventory to select it.";
                case Step.Place: return "Tap the floor on the boss's path (the long rug) to place it.";
                case Step.Wait: return "Wait for the purple boss to step on it...";
                case Step.Sneak: return "Security woke up! Avoid the red vision cone and reach the green exit.";
                default: return "You are ready!";
            }
        }

        private void OnGUI()
        {
            if (cardStyle == null)
            {
                cardStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
                smallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                buttonStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }

            if (Event.current.type != EventType.Repaint) return;

            cardStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.04f);
            smallStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);
            buttonStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.04f);

            Color previous = GUI.color;

            if (step == Step.Done)
            {
                DrawPanel(new Rect(Screen.width * 0.12f, Screen.height * 0.14f, Screen.width * 0.76f, Screen.height * 0.36f));
                GUI.color = Color.white;
                GUI.Label(new Rect(Screen.width * 0.14f, Screen.height * 0.15f, Screen.width * 0.72f, Screen.height * 0.08f),
                    "You are ready!", cardStyle);
                GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.24f, Screen.width * 0.7f, Screen.height * 0.25f),
                    "Drop the stock below $90, then escape.\nMore pranks wait in the office: wet floor, salty coffee, the server rack and the fire alarm.",
                    smallStyle);
                DrawButton(PlayRect, "PLAY", new Color(0.2f, 0.65f, 0.35f));
                DrawButton(ReplayRect, "REPLAY", new Color(0.3f, 0.4f, 0.6f));
                GUI.color = previous;
                return;
            }

            // Карточка с подсказкой.
            DrawPanel(new Rect(Screen.width * 0.08f, Screen.height * 0.02f, Screen.width * 0.64f, Screen.height * 0.17f));
            GUI.color = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(Screen.width * 0.09f, Screen.height * 0.025f, Screen.width * 0.62f, Screen.height * 0.04f),
                "TUTORIAL  " + ((int)step + 1) + "/" + StepCount, smallStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width * 0.09f, Screen.height * 0.065f, Screen.width * 0.62f, Screen.height * 0.12f),
                StepText(), cardStyle);

            DrawButton(SkipRect, "SKIP >>", new Color(0.35f, 0.37f, 0.45f));

            if (caught)
            {
                DrawPanel(new Rect(Screen.width * 0.25f, Screen.height * 0.4f, Screen.width * 0.5f, Screen.height * 0.18f));
                GUI.color = new Color(1f, 0.45f, 0.4f);
                GUI.Label(new Rect(Screen.width * 0.25f, Screen.height * 0.4f, Screen.width * 0.5f, Screen.height * 0.18f),
                    "CAUGHT!\nStay out of the red cone. Retrying...", cardStyle);
            }

            GUI.color = previous;
        }

        private static void DrawPanel(Rect r)
        {
            GUI.color = new Color(0.08f, 0.09f, 0.12f, 0.88f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        private void DrawButton(Rect r, string text, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(r, text, buttonStyle);
        }
    }
}
