using System.Collections.Generic;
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

        [SerializeField] private PrankDatabase database;

        private IReadOnlyList<PrankDefinition> pranks = System.Array.Empty<PrankDefinition>();
        private bool open;
        private int pinned = -1;

        public void Configure(PrankDatabase db)
        {
            database = db;
        }

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            if (PlanViewer.ConsumesTap(screenPosition) || StashViewer.ConsumesTap(screenPosition) || WardrobeViewer.ConsumesTap(screenPosition) || HackTerminal.ConsumesTap(screenPosition) || NewsFeedView.ConsumesTap(screenPosition)) return true;
            if (PauseMenu.ConsumesTap(screenPosition)) return true;
            if (active == null || active.pranks.Count == 0) return false;
            if (consumedFrame == Time.frameCount || active.open) return true;
            return active.FieldRect.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        }

        private void OnEnable()
        {
            active = this;
            pranks = database != null ? database.ForScene(SceneManager.GetActiveScene().name) : System.Array.Empty<PrankDefinition>();
            GameInput.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            if (active == this) active = null;
        }

        // ---------- раскладка ----------

        private Rect FieldRect => new Rect(16f, Screen.height * (SceneManager.GetActiveScene().name == SceneNames.Tutorial ? 0.22f : 0.13f), Screen.height * 0.26f, Screen.height * 0.05f);

        // Длинный список сжимается, чтобы не доходить до кнопки паузы, а подсказка встаёт справа от него.
        private const int MaxRowsWithHintBelow = 8;
        private float RowHeight => Mathf.Min(Screen.height * 0.05f, Screen.height * 0.7f / Mathf.Max(1, pranks.Count) - 3f);
        private float PanelWidth => Mathf.Min(Screen.width * 0.5f, Screen.height * 0.62f);

        private Rect RowRect(int i)
        {
            Rect f = FieldRect;
            return new Rect(f.x, f.yMax + 4f + i * (RowHeight + 3f), PanelWidth, RowHeight);
        }

        private Rect HintRect
        {
            get
            {
                if (pranks.Count > MaxRowsWithHintBelow)
                {
                    Rect first = RowRect(0);
                    float w = Mathf.Min(PanelWidth, Screen.height * 0.46f);
                    return new Rect(first.xMax + 8f, first.y, w, Screen.height * 0.24f);
                }

                Rect last = RowRect(Mathf.Max(0, pranks.Count - 1));
                return new Rect(last.x, last.yMax + 6f, PanelWidth, Screen.height * 0.17f);
            }
        }

        private int HoveredRow()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return -1;

            Vector2 p = mouse.position.ReadValue();
            var gui = new Vector2(p.x, Screen.height - p.y);
            for (int i = 0; i < pranks.Count; i++)
                if (RowRect(i).Contains(gui)) return i;
            return -1;
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (pranks.Count == 0) return;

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

            for (int i = 0; i < pranks.Count; i++)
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
            if (pranks.Count == 0 || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            Rect f = FieldRect;
            int fontSize = Mathf.RoundToInt(H * 0.026f);

            UiKit.PanelOutlined(f, new Color(0.34f, 0.2f, 0.16f, 0.92f), new Color(1f, 1f, 1f, 0.18f), 2f, f.height * 0.4f);
            UiKit.Text(new Rect(f.x + f.height * 0.45f, f.y, f.width - f.height, f.height), Loc.T("PRANKS"), fontSize, Color.white, TextAnchor.MiddleLeft);
            UiKit.Arrow(new Rect(f.xMax - f.height * 0.85f, f.y + f.height * 0.25f, f.height * 0.5f, f.height * 0.5f), !open, new Color(1f, 1f, 1f, 0.8f));

            if (!open) return;

            int hovered = HoveredRow();
            int shown = hovered >= 0 ? hovered : pinned;

            for (int i = 0; i < pranks.Count; i++)
            {
                Rect r = RowRect(i);
                Color accent = pranks[i].accent;
                bool isShown = i == shown;

                UiKit.PanelOutlined(r, isShown ? new Color(0.2f, 0.22f, 0.32f, 0.96f) : new Color(0.09f, 0.1f, 0.15f, 0.93f),
                    isShown ? new Color(accent.r, accent.g, accent.b, 0.8f) : new Color(1f, 1f, 1f, 0.1f), 2f, r.height * 0.35f);
                UiKit.Panel(new Rect(r.x + r.height * 0.28f, r.y + r.height * 0.25f, r.height * 0.12f, r.height * 0.5f), accent, r.height * 0.06f);
                UiKit.Text(new Rect(r.x + r.height * 0.6f, r.y, r.width - r.height * 1.8f, r.height), Loc.T(pranks[i].title),
                    fontSize, Color.white, TextAnchor.MiddleLeft);
                DrawCheckBox(new Rect(r.xMax - r.height * 0.85f, r.y + r.height * 0.22f, r.height * 0.56f, r.height * 0.56f),
                    Progress.IsPrankDone(pranks[i].id));
            }

            Rect hint = HintRect;
            UiKit.PanelOutlined(hint, new Color(0.07f, 0.08f, 0.12f, 0.95f), new Color(1f, 1f, 1f, 0.12f), 2f, H * 0.02f);
            string text = Loc.T(shown >= 0 ? pranks[shown].hint : "Tap a prank (or hover it) to see how to pull it off.");
            Color tc = shown >= 0 ? new Color(1f, 0.92f, 0.6f) : new Color(0.65f, 0.68f, 0.75f);
            UiKit.Text(new Rect(hint.x + 12f, hint.y + 8f, hint.width - 24f, hint.height - 16f), text,
                Mathf.RoundToInt(H * 0.0235f), tc, TextAnchor.UpperLeft, false, true, false);
        }

        private static void DrawCheckBox(Rect b, bool done)
        {
            if (!done)
            {
                UiKit.PanelOutlined(new Rect(b.x + 2f, b.y + 2f, b.width - 4f, b.height - 4f), new Color(0.09f, 0.1f, 0.15f),
                    new Color(0.5f, 0.53f, 0.6f), 2f, b.height * 0.25f);
                return;
            }

            UiKit.Panel(b, new Color(0.25f, 0.75f, 0.4f), b.height * 0.28f);

            Color previous = GUI.color;
            GUI.color = Color.white;
            Matrix4x4 saved = GUI.matrix;
            float thick = b.height * 0.14f;

            var p1 = new Vector2(b.x + b.width * 0.2f, b.y + b.height * 0.5f);
            GUIUtility.RotateAroundPivot(45f, p1);
            GUI.DrawTexture(new Rect(p1.x, p1.y, b.width * 0.26f, thick), Texture2D.whiteTexture);
            GUI.matrix = saved;

            var p2 = new Vector2(b.x + b.width * 0.37f, b.y + b.height * 0.7f);
            GUIUtility.RotateAroundPivot(-50f, p2);
            GUI.DrawTexture(new Rect(p2.x, p2.y, b.width * 0.55f, thick), Texture2D.whiteTexture);
            GUI.matrix = saved;
            GUI.color = previous;
        }
    }
}
