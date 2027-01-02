using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Главное меню: Play (следующая непройденная компания), Companies (карточки компаний) и Tutorial.
    /// Если туториал ещё не проходили, Play сначала ведёт в него. Рисуется через OnGUI, тапы ловит GameInput.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        private enum Screen_ { Main, Companies }

        private Screen_ screen = Screen_.Main;

        private const float MinCardWidth = 0.39f; // доля высоты экрана: уже описание не читается

        private float scroll;          // сдвиг ряда карточек в пикселях, если он шире экрана
        private bool scrollPlaced;

        private Rect playRect, companiesRect, tutorialRect, backRect;

        private void OnEnable()
        {
            GameInput.Tapped += OnTapped;
            GameInput.Dragged += OnDragged;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            GameInput.Dragged -= OnDragged;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && screen == Screen_.Companies) screen = Screen_.Main;
        }

        // ---------- раскладка ----------

        private void Layout()
        {
            float H = Screen.height;
            float w = Mathf.Max(Screen.width * 0.34f, H * 0.7f);
            float h = H * 0.11f;
            float x = (Screen.width - w) * 0.5f;
            playRect = new Rect(x, H * 0.5f, w, h);
            companiesRect = new Rect(x, playRect.yMax + h * 0.25f, w, h * 0.85f);
            tutorialRect = new Rect(x, companiesRect.yMax + h * 0.25f, w, h * 0.85f);
            backRect = new Rect(16f, 16f, H * 0.2f, H * 0.07f);
        }

        /// <summary>Кнопки языков столбиком в правом верхнем углу, сбоку от названия игры.</summary>
        private static Rect LanguageRect(int i)
        {
            float H = Screen.height;
            float w = H * 0.2f;
            float h = H * 0.06f;
            return new Rect(Screen.safeArea.xMax - w - 16f, 16f + i * (h + H * 0.012f), w, h);
        }

        private Rect CardRect(int i, int count)
        {
            float H = Screen.height;
            float gap = H * 0.03f;
            float w = Mathf.Clamp((Screen.width * 0.94f - gap * (count - 1)) / count, H * MinCardWidth, H * 0.62f);
            float total = w * count + gap * (count - 1);
            float x0 = MaxScroll(count) > 0f ? Screen.width * 0.03f - scroll : (Screen.width - total) * 0.5f;
            return new Rect(x0 + i * (w + gap), H * 0.2f, w, H * 0.72f);
        }

        /// <summary>На сколько ряд карточек шире экрана.</summary>
        private static float MaxScroll(int count)
        {
            float H = Screen.height;
            return Mathf.Max(0f, H * MinCardWidth * count + H * 0.03f * (count - 1) - Screen.width * 0.94f);
        }

        /// <summary>При открытии списка показываем следующую компанию, а не всегда первую.</summary>
        private void PlaceScroll(int count)
        {
            float max = MaxScroll(count);
            if (!scrollPlaced)
            {
                scrollPlaced = true;
                CompanyDatabase db = CompanyDatabase.Instance;
                CompanyDefinition next = db != null ? db.NextToPlay() : null;
                int i = next != null ? db.IndexOf(next) : 0;
                scroll = i * Screen.height * (MinCardWidth + 0.03f) - Screen.width * 0.3f;
            }
            scroll = Mathf.Clamp(scroll, 0f, max);
        }

        private void OnDragged(Vector2 delta)
        {
            if (screen == Screen_.Companies) scroll -= delta.x;
        }

        private static Rect CardButton(Rect card)
        {
            return new Rect(card.x + card.width * 0.08f, card.yMax - card.height * 0.15f, card.width * 0.84f, card.height * 0.11f);
        }

        private static IReadOnlyList<CompanyDefinition> Companies()
        {
            CompanyDatabase db = CompanyDatabase.Instance;
            return db != null ? db.companies : (IReadOnlyList<CompanyDefinition>)System.Array.Empty<CompanyDefinition>();
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            Layout();
            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (screen == Screen_.Main)
            {
                if (playRect.Contains(gui)) Play();
                else if (companiesRect.Contains(gui)) screen = Screen_.Companies;
                else if (tutorialRect.Contains(gui)) SceneManager.LoadScene(SceneNames.Tutorial);
                else
                {
                    for (int i = 0; i < Loc.All.Length; i++)
                        if (LanguageRect(i).Contains(gui)) Loc.Current = Loc.All[i];
                }
                return;
            }

            if (backRect.Contains(gui))
            {
                screen = Screen_.Main;
                return;
            }

            IReadOnlyList<CompanyDefinition> list = Companies();
            PlaceScroll(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                if (!CardButton(CardRect(i, list.Count)).Contains(gui)) continue;
                if (CompanyDatabase.Instance.IsUnlocked(list[i])) StartCompany(list[i]);
                return;
            }
        }

        private void Play()
        {
            if (!Progress.TutorialSeen)
            {
                SceneManager.LoadScene(SceneNames.Tutorial);
                return;
            }

            CompanyDatabase db = CompanyDatabase.Instance;
            CompanyDefinition next = db != null ? db.NextToPlay() : null;
            if (next != null) StartCompany(next);
            else screen = Screen_.Companies;
        }

        private static void StartCompany(CompanyDefinition company)
        {
            ApartmentFlow.OpenFor(company);
        }

        // ---------- рисование ----------

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Layout();

            UiKit.Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.1f, 0.11f, 0.15f, 1f), 0f);

            if (screen == Screen_.Main) DrawMain();
            else DrawCompanies();
        }

        private void DrawMain()
        {
            float H = Screen.height;

            UiKit.Text(new Rect(0f, H * 0.06f, Screen.width, H * 0.16f), "CORPORATE", Mathf.RoundToInt(H * 0.11f),
                new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleCenter, true, false, true);
            UiKit.Text(new Rect(0f, H * 0.18f, Screen.width, H * 0.16f), "MELTDOWN", Mathf.RoundToInt(H * 0.11f),
                new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleCenter, true, false, true);

            UiKit.Text(new Rect(Screen.width * 0.1f, H * 0.36f, Screen.width * 0.8f, H * 0.08f),
                Loc.T("Prank the office. Crash the stock. Don't get caught."), Mathf.RoundToInt(H * 0.035f),
                new Color(0.8f, 0.82f, 0.88f), TextAnchor.MiddleCenter, false, true);

            DrawButton(playRect, Loc.T("PLAY"), new Color(0.2f, 0.65f, 0.35f), 0.055f);
            DrawButton(companiesRect, Loc.T("COMPANIES"), new Color(0.8f, 0.5f, 0.25f), 0.045f);
            DrawButton(tutorialRect, Loc.T("TUTORIAL"), new Color(0.3f, 0.4f, 0.6f), 0.045f);

            DrawLanguages();

            if (!Progress.TutorialSeen)
            {
                UiKit.Text(new Rect(0f, tutorialRect.yMax + 8f, Screen.width, H * 0.06f),
                    Loc.T("First time? Play starts with a short tutorial."), Mathf.RoundToInt(H * 0.03f),
                    new Color(0.7f, 0.72f, 0.8f), TextAnchor.MiddleCenter, false);
            }
        }

        private static void DrawLanguages()
        {
            for (int i = 0; i < Loc.All.Length; i++)
            {
                Language language = Loc.All[i];
                bool on = language == Loc.Current;
                DrawButtonRect(LanguageRect(i), Loc.NameOf(language), on ? new Color(0.2f, 0.65f, 0.35f) : new Color(0.2f, 0.22f, 0.3f), 0.026f);
            }
        }

        private void DrawCompanies()
        {
            float H = Screen.height;

            DrawButton(backRect, Loc.T("< BACK"), new Color(0.3f, 0.34f, 0.45f), 0.032f);
            UiKit.Text(new Rect(0f, H * 0.04f, Screen.width, H * 0.12f), Loc.T("COMPANIES"), Mathf.RoundToInt(H * 0.075f),
                new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleCenter, true, false, true);

            IReadOnlyList<CompanyDefinition> list = Companies();
            if (list.Count == 0)
            {
                UiKit.Text(new Rect(0f, H * 0.4f, Screen.width, H * 0.1f),
                    "No companies yet. Run CorporateMeltdown > Build ALL Scenes.", Mathf.RoundToInt(H * 0.035f),
                    new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleCenter, false);
                return;
            }

            CompanyDatabase db = CompanyDatabase.Instance;
            PlaceScroll(list.Count);
            for (int i = 0; i < list.Count; i++)
                DrawCard(CardRect(i, list.Count), list[i], db.IsUnlocked(list[i]), i > 0 ? list[i - 1] : null);
        }

        private static void DrawCard(Rect card, CompanyDefinition c, bool unlocked, CompanyDefinition previous)
        {
            float H = Screen.height;
            bool done = Progress.IsCompanyDone(c.id);
            float dim = unlocked ? 1f : 0.55f;
            Color accent = c.accent;

            UiKit.PanelOutlined(card, new Color(0.08f, 0.09f, 0.13f, 0.97f),
                new Color(accent.r, accent.g, accent.b, unlocked ? 0.75f : 0.25f), 3f, H * 0.035f);
            UiKit.Panel(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.05f, card.width * 0.84f, card.height * 0.012f),
                new Color(accent.r, accent.g, accent.b, dim), card.height * 0.006f);

            // Статус.
            string status = Loc.T(!unlocked ? "LOCKED" : done ? "DONE" : "NEW");
            Color statusColor = !unlocked ? new Color(0.6f, 0.63f, 0.7f) : done ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.85f, 0.3f);
            UiKit.Text(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.075f, card.width * 0.84f, card.height * 0.06f),
                status, Mathf.RoundToInt(H * 0.026f), statusColor, TextAnchor.MiddleRight);

            // Название и слоган.
            string displayName = Loc.T(c.displayName);
            string tagline = Loc.T(c.tagline);
            UiKit.Text(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.1f, card.width * 0.84f, card.height * 0.11f),
                displayName, FitSize(displayName, H * 0.048f, card.width * 0.84f, true), new Color(1f, 1f, 1f, dim), TextAnchor.MiddleLeft);
            UiKit.Text(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.205f, card.width * 0.84f, card.height * 0.06f),
                tagline, FitSize(tagline, H * 0.028f, card.width * 0.84f, false), new Color(accent.r, accent.g, accent.b, dim), TextAnchor.MiddleLeft, false);

            // Сложность: пять делений.
            float py = card.y + card.height * 0.29f;
            UiKit.Text(new Rect(card.x + card.width * 0.08f, py, card.width * 0.4f, card.height * 0.05f), Loc.T("DIFFICULTY"),
                Mathf.RoundToInt(H * 0.021f), new Color(0.7f, 0.74f, 0.82f, dim), TextAnchor.MiddleLeft);
            float pip = card.height * 0.035f;
            for (int i = 0; i < 5; i++)
            {
                Color pc = i < c.difficulty ? new Color(accent.r, accent.g, accent.b, dim) : new Color(1f, 1f, 1f, 0.12f);
                UiKit.Panel(new Rect(card.x + card.width * 0.08f + i * (pip * 1.3f), py + card.height * 0.055f, pip, pip), pc, pip * 0.3f);
            }

            // Описание.
            UiKit.Text(new Rect(card.x + card.width * 0.08f, card.y + card.height * 0.42f, card.width * 0.84f, card.height * 0.36f),
                Loc.T(c.description), Mathf.RoundToInt(H * 0.0265f * Mathf.Min(1f, card.width / (H * 0.5f))), new Color(0.82f, 0.85f, 0.92f, dim), TextAnchor.UpperLeft, false, true, false);

            // Кнопка.
            Rect b = CardButton(card);
            if (unlocked)
            {
                DrawButtonRect(b, Loc.T(done ? "PLAY AGAIN" : "PLAY"), done ? new Color(0.3f, 0.45f, 0.6f) : new Color(0.2f, 0.65f, 0.35f), 0.038f);
            }
            else
            {
                DrawButtonRect(b, Loc.T("LOCKED"), new Color(0.25f, 0.27f, 0.33f), 0.034f);
                if (previous != null)
                {
                    string condition = Loc.F("Complete {0} first", Loc.T(previous.displayName));
                    UiKit.Text(new Rect(card.x + card.width * 0.06f, b.y - card.height * 0.075f, card.width * 0.88f, card.height * 0.06f),
                        condition, FitSize(condition, H * 0.0235f, card.width * 0.88f, false),
                        new Color(0.9f, 0.7f, 0.4f), TextAnchor.MiddleCenter, false);
                }
            }
        }

        /// <summary>Размер шрифта, при котором строка помещается в ширину: на узких карточках длинным названиям тесно.</summary>
        private static int FitSize(string text, float size, float width, bool bold)
        {
            int full = Mathf.RoundToInt(size);
            float measured = UiKit.Measure(text, full, bold).x;
            return measured <= width ? full : Mathf.Max(8, Mathf.FloorToInt(full * width / measured));
        }

        private void DrawButton(Rect r, string text, Color color, float fontFraction)
        {
            DrawButtonRect(r, text, color, fontFraction);
        }

        private static void DrawButtonRect(Rect r, string text, Color color, float fontFraction)
        {
            UiKit.PanelOutlined(r, color, new Color(1f, 1f, 1f, 0.25f), 2f, r.height * 0.3f);
            UiKit.Text(r, text, Mathf.RoundToInt(Screen.height * fontFraction), Color.white);
        }
    }
}
