using UnityEngine;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Главное меню: Play и Tutorial. Если туториал ещё не проходили, Play сначала ведёт в него.
    /// Кнопки рисуются через OnGUI, тапы ловятся вручную через GameInput.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        private Rect playRect;
        private Rect tutorialRect;

        private void OnEnable()
        {
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
        }

        private void Layout()
        {
            float w = Mathf.Max(Screen.width * 0.34f, Screen.height * 0.7f);
            float h = Screen.height * 0.12f;
            float x = (Screen.width - w) * 0.5f;
            playRect = new Rect(x, Screen.height * 0.54f, w, h);
            tutorialRect = new Rect(x, playRect.yMax + h * 0.3f, w, h * 0.8f);
        }

        private void OnTapped(Vector2 screenPosition)
        {
            Layout();
            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (playRect.Contains(gui))
                SceneManager.LoadScene(Progress.TutorialSeen ? SceneNames.Office : SceneNames.Tutorial);
            else if (tutorialRect.Contains(gui))
                SceneManager.LoadScene(SceneNames.Tutorial);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Layout();

            float H = Screen.height;

            UiKit.Panel(new Rect(0f, 0f, Screen.width, H), new Color(0.1f, 0.11f, 0.15f, 1f), 0f);

            UiKit.Text(new Rect(0f, H * 0.08f, Screen.width, H * 0.16f), "CORPORATE", Mathf.RoundToInt(H * 0.11f),
                new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleCenter, true, false, true);
            UiKit.Text(new Rect(0f, H * 0.2f, Screen.width, H * 0.16f), "MELTDOWN", Mathf.RoundToInt(H * 0.11f),
                new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleCenter, true, false, true);

            UiKit.Text(new Rect(Screen.width * 0.1f, H * 0.4f, Screen.width * 0.8f, H * 0.08f),
                "Prank the office. Crash the stock. Don't get caught.", Mathf.RoundToInt(H * 0.035f),
                new Color(0.8f, 0.82f, 0.88f), TextAnchor.MiddleCenter, false, true);

            DrawButton(playRect, "PLAY", new Color(0.2f, 0.65f, 0.35f));
            DrawButton(tutorialRect, "TUTORIAL", new Color(0.3f, 0.4f, 0.6f));

            if (!Progress.TutorialSeen)
            {
                UiKit.Text(new Rect(0f, tutorialRect.yMax + 8f, Screen.width, H * 0.06f),
                    "First time? Play starts with a short tutorial.", Mathf.RoundToInt(H * 0.03f),
                    new Color(0.7f, 0.72f, 0.8f), TextAnchor.MiddleCenter, false);
            }
        }

        private void DrawButton(Rect r, string text, Color color)
        {
            UiKit.PanelOutlined(r, color, new Color(1f, 1f, 1f, 0.25f), 2f, r.height * 0.3f);
            UiKit.Text(r, text, Mathf.RoundToInt(Screen.height * 0.055f), Color.white);
        }
    }
}
