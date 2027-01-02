using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// The pause button in the bottom left corner of every level and the "Leave to menu?" dialog. The game is
    /// paused while the dialog is open. The Android Back button (Escape) opens it too. Created automatically in
    /// every scene except the main menu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private static PauseMenu active;
        private static int consumedFrame = -1;

        private bool open;

        public static bool IsOpen => active != null && active.open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Ensure(scene);
        }

        private static void Ensure(Scene scene)
        {
            if (scene.name == SceneNames.MainMenu) return;
            if (FindAnyObjectByType<PauseMenu>() != null) return;
            new GameObject("PauseMenu").AddComponent<PauseMenu>();
        }

        /// <summary>
        /// true if the tap hit the pause button or the dialog is open: the game world ignores such a tap.
        /// </summary>
        public static bool ConsumesTap(Vector2 screenPosition)
        {
            if (active == null) return false;
            if (consumedFrame == Time.frameCount || active.open) return true;
            return active.ButtonVisible && active.ButtonRect.Contains(ToGui(screenPosition));
        }

        private static Vector2 ToGui(Vector2 screen)
        {
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private void OnEnable()
        {
            active = this;
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            if (active == this) active = null;
            if (open) Time.timeScale = 1f;
        }

        // ---------- layout ----------

        private bool ButtonVisible
        {
            get
            {
                GameManager gm = GameManager.Instance;
                return gm == null || gm.IsPlaying;
            }
        }

        private Rect ButtonRect
        {
            get
            {
                float s = Screen.height * 0.075f;
                return new Rect(16f, Screen.height - s - 16f, s, s);
            }
        }

        private Rect CardRect
        {
            get
            {
                float H = Screen.height;
                return new Rect(Screen.width * 0.5f - H * 0.4f, H * 0.5f - H * 0.2f, H * 0.8f, H * 0.4f);
            }
        }

        private Rect StayRect
        {
            get
            {
                Rect c = CardRect;
                return new Rect(c.x + c.width * 0.07f, c.yMax - c.height * 0.3f, c.width * 0.39f, c.height * 0.2f);
            }
        }

        private Rect LeaveRect
        {
            get
            {
                Rect c = CardRect;
                return new Rect(c.xMax - c.width * 0.46f, c.yMax - c.height * 0.3f, c.width * 0.39f, c.height * 0.2f);
            }
        }

        // ---------- logic ----------

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !PlanViewer.BlocksPause && !StashViewer.BlocksPause && !WardrobeViewer.BlocksPause && !HackTerminal.BlocksPause)
            {
                consumedFrame = Time.frameCount;
                SetOpen(!open);
            }
        }

        private void SetOpen(bool value)
        {
            open = value;
            Time.timeScale = value ? 0f : 1f;
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (PlanViewer.IsOpen || StashViewer.IsOpen || WardrobeViewer.IsOpen || HackTerminal.IsOpen) return;
            Vector2 gui = ToGui(screenPosition);

            if (!open)
            {
                if (ButtonVisible && ButtonRect.Contains(gui))
                {
                    consumedFrame = Time.frameCount;
                    SetOpen(true);
                }
                return;
            }

            consumedFrame = Time.frameCount;

            if (LeaveRect.Contains(gui))
            {
                Time.timeScale = 1f;
                open = false;
                GameManager.ResetLives();
                SceneManager.LoadScene(SceneNames.MainMenu);
            }
            else if (StayRect.Contains(gui) || !CardRect.Contains(gui))
            {
                SetOpen(false);
            }
        }

        // ---------- drawing ----------

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            float H = Screen.height;

            if (ButtonVisible)
            {
                Rect b = ButtonRect;
                UiKit.PanelOutlined(b, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(1f, 1f, 1f, 0.18f), 2f, b.height * 0.3f);
                float bar = b.width * 0.12f;
                Color c = new Color(1f, 1f, 1f, 0.85f);
                UiKit.Panel(new Rect(b.x + b.width * 0.3f, b.y + b.height * 0.28f, bar, b.height * 0.44f), c, bar * 0.4f);
                UiKit.Panel(new Rect(b.xMax - b.width * 0.3f - bar, b.y + b.height * 0.28f, bar, b.height * 0.44f), c, bar * 0.4f);
            }

            if (!open) return;

            UiKit.Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f), 0f);

            Rect card = CardRect;
            UiKit.PanelOutlined(card, new Color(0.08f, 0.09f, 0.13f, 0.97f), new Color(1f, 1f, 1f, 0.2f), 3f, H * 0.04f);
            UiKit.Text(new Rect(card.x, card.y + card.height * 0.08f, card.width, card.height * 0.26f), Loc.T(SceneManager.GetActiveScene().name == SceneNames.Apartment ? "Back to the menu?" : "Leave the level?"),
                Mathf.RoundToInt(H * 0.06f), Color.white);
            UiKit.Text(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.34f, card.width * 0.84f, card.height * 0.26f),
                Loc.T(SceneManager.GetActiveScene().name == SceneNames.Apartment
                    ? "You will go back to the main menu."
                    : "You will go back to the main menu. Progress in this level will be lost."),
                Mathf.RoundToInt(H * 0.03f), new Color(0.78f, 0.81f, 0.88f), TextAnchor.UpperCenter, false, true, false);

            DrawButton(StayRect, Loc.T("STAY"), new Color(0.25f, 0.6f, 0.4f));
            DrawButton(LeaveRect, Loc.T("LEAVE"), new Color(0.78f, 0.3f, 0.3f));
        }

        private static void DrawButton(Rect r, string label, Color color)
        {
            UiKit.PanelOutlined(r, color, new Color(1f, 1f, 1f, 0.25f), 2f, r.height * 0.4f);
            UiKit.Text(r, label, Mathf.RoundToInt(Screen.height * 0.04f), Color.white);
        }
    }
}
