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
        private GUIStyle titleStyle;
        private GUIStyle subStyle;
        private GUIStyle buttonStyle;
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

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                subStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                buttonStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            }

            titleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.11f);
            subStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
            buttonStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.06f);

            Color previous = GUI.color;

            GUI.color = new Color(0.12f, 0.13f, 0.16f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

            GUI.color = new Color(0.95f, 0.8f, 0.2f);
            GUI.Label(new Rect(0f, Screen.height * 0.08f, Screen.width, Screen.height * 0.3f), "CORPORATE\nMELTDOWN", titleStyle);

            GUI.color = new Color(0.8f, 0.82f, 0.88f);
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.4f, Screen.width * 0.8f, Screen.height * 0.08f),
                "Prank the office. Crash the stock. Don't get caught.", subStyle);

            DrawButton(playRect, "PLAY", new Color(0.2f, 0.65f, 0.35f));
            DrawButton(tutorialRect, "TUTORIAL", new Color(0.3f, 0.4f, 0.6f));

            if (!Progress.TutorialSeen)
            {
                GUI.color = new Color(0.7f, 0.72f, 0.8f);
                GUI.Label(new Rect(0f, tutorialRect.yMax + 8f, Screen.width, Screen.height * 0.06f),
                    "First time? Play starts with a short tutorial.", subStyle);
            }

            GUI.color = previous;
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
