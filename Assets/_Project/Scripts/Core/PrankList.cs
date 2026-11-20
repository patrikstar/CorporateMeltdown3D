using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Кнопка «PRANKS»: открывает список пранков этого уровня с галочками у уже сделанных.
    /// Подсказка, как выполнить пранк, показывается при наведении мышью (редактор/ПК)
    /// или по тапу на строку (телефон).
    /// </summary>
    public class PrankList : MonoBehaviour
    {
        private static PrankList active;
        private static int consumedFrame = -1;

        private PrankInfo[] pranks = new PrankInfo[0];
        private bool open;
        private int pinned = -1;
        private GUIStyle rowStyle;
        private GUIStyle hintStyle;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            if (active == null || active.pranks.Length == 0) return false;
            if (consumedFrame == Time.frameCount || active.open) return true;
            return active.FieldRect.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        }

        private void OnEnable()
        {
            active = this;
            pranks = PrankCatalog.ForScene(SceneManager.GetActiveScene().name);
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            if (active == this) active = null;
        }

        // ---------- раскладка ----------

        private Rect FieldRect => new Rect(20f, Screen.height * (SceneManager.GetActiveScene().name == SceneNames.Tutorial ? 0.22f : 0.12f), Screen.height * 0.4f, Screen.height * 0.07f);

        private float RowHeight => Screen.height * 0.065f;
        private float PanelWidth => Mathf.Min(Screen.width * 0.6f, Screen.height * 1.0f);

        private Rect RowRect(int i)
        {
            Rect f = FieldRect;
            return new Rect(f.x, f.yMax + 3f + i * (RowHeight + 3f), PanelWidth, RowHeight);
        }

        private Rect HintRect
        {
            get
            {
                Rect last = RowRect(Mathf.Max(0, pranks.Length - 1));
                return new Rect(last.x, last.yMax + 6f, PanelWidth, Screen.height * 0.2f);
            }
        }

        private int HoveredRow()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return -1;

            Vector2 p = mouse.position.ReadValue();
            var gui = new Vector2(p.x, Screen.height - p.y);
            for (int i = 0; i < pranks.Length; i++)
                if (RowRect(i).Contains(gui)) return i;
            return -1;
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (pranks.Length == 0) return;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (!open)
            {
                if (FieldRect.Contains(gui))
                {
                    consumedFrame = Time.frameCount;
                    open = true;
                    pinned = -1;
                }
                return;
            }

            consumedFrame = Time.frameCount;

            for (int i = 0; i < pranks.Length; i++)
            {
                if (!RowRect(i).Contains(gui)) continue;
                pinned = pinned == i ? -1 : i;
                return;
            }

            if (HintRect.Contains(gui)) return;
            open = false;
        }

        // ---------- рисование ----------

        private void OnGUI()
        {
            if (pranks.Length == 0 || Event.current.type != EventType.Repaint) return;

            if (rowStyle == null)
            {
                rowStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            }
            rowStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
            hintStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);

            Color previous = GUI.color;
            Rect f = FieldRect;

            GUI.color = new Color(0.34f, 0.24f, 0.2f, 0.95f);
            GUI.DrawTexture(f, Texture2D.whiteTexture);
            GUI.color = Color.white;
            rowStyle.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(f.x + f.height * 0.35f, f.y, f.width - f.height * 0.5f, f.height), "PRANKS", rowStyle);
            rowStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(f.xMax - f.height * 0.55f, f.y, f.height * 0.5f, f.height), open ? "^" : "v", rowStyle);

            if (open)
            {
                int hovered = HoveredRow();
                int shown = hovered >= 0 ? hovered : pinned;

                for (int i = 0; i < pranks.Length; i++)
                {
                    Rect r = RowRect(i);
                    GUI.color = i == shown ? new Color(0.3f, 0.34f, 0.5f, 0.97f) : new Color(0.12f, 0.14f, 0.2f, 0.97f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);

                    GUI.color = Color.white;
                    rowStyle.alignment = TextAnchor.MiddleLeft;
                    GUI.Label(new Rect(r.x + r.height * 0.35f, r.y, r.width - r.height * 1.4f, r.height), pranks[i].Title, rowStyle);
                    DrawCheckBox(new Rect(r.xMax - r.height * 0.9f, r.y + r.height * 0.2f, r.height * 0.6f, r.height * 0.6f),
                        Progress.IsPrankDone(pranks[i].Id));
                }

                Rect hint = HintRect;
                GUI.color = new Color(0.08f, 0.09f, 0.12f, 0.95f);
                GUI.DrawTexture(hint, Texture2D.whiteTexture);
                GUI.color = shown >= 0 ? new Color(1f, 0.9f, 0.5f) : new Color(0.65f, 0.68f, 0.75f);
                string text = shown >= 0 ? pranks[shown].Hint : "Tap a prank (or hover it) to see how to pull it off.";
                GUI.Label(new Rect(hint.x + 12f, hint.y + 8f, hint.width - 24f, hint.height - 16f), text, hintStyle);
            }

            GUI.color = previous;
        }

        private static void DrawCheckBox(Rect b, bool done)
        {
            GUI.color = done ? new Color(0.25f, 0.75f, 0.4f) : new Color(0.5f, 0.53f, 0.6f);
            GUI.DrawTexture(b, Texture2D.whiteTexture);

            if (!done)
            {
                GUI.color = new Color(0.12f, 0.14f, 0.2f);
                float t = b.height * 0.1f;
                GUI.DrawTexture(new Rect(b.x + t, b.y + t, b.width - 2f * t, b.height - 2f * t), Texture2D.whiteTexture);
                return;
            }

            GUI.color = Color.white;
            Matrix4x4 saved = GUI.matrix;
            float thick = b.height * 0.13f;

            var p1 = new Vector2(b.x + b.width * 0.2f, b.y + b.height * 0.5f);
            GUIUtility.RotateAroundPivot(45f, p1);
            GUI.DrawTexture(new Rect(p1.x, p1.y, b.width * 0.26f, thick), Texture2D.whiteTexture);
            GUI.matrix = saved;

            var p2 = new Vector2(b.x + b.width * 0.37f, b.y + b.height * 0.7f);
            GUIUtility.RotateAroundPivot(-50f, p2);
            GUI.DrawTexture(new Rect(p2.x, p2.y, b.width * 0.55f, thick), Texture2D.whiteTexture);
            GUI.matrix = saved;
        }
    }
}
