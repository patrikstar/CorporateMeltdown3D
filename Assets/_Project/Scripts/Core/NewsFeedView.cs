using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Лента новостей компании справа: часы и фаза дня, активное событие с множителем, список новостей.
    /// Панель сворачивается кнопкой NEWS; новые новости всплывают карточкой и считаются в бейдже.
    /// Ночью есть кнопка «SKIP TO MORNING».
    /// </summary>
    public class NewsFeedView : MonoBehaviour
    {
        private const string OpenKey = "news_open";

        private static NewsFeedView active;
        private static int consumedFrame = -1;

        private bool open = true;
        private int unread;
        private NewsDirector.FeedItem toast;
        private float toastUntil;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            if (active == null) return false;
            if (consumedFrame == Time.frameCount) return true;
            return active.HitsUi(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        }

        private void OnEnable()
        {
            active = this;
            open = PlayerPrefs.GetInt(OpenKey, 1) == 1;
            GameInput.Tapped += OnTapped;
            NewsDirector.ItemAdded += OnItemAdded;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            NewsDirector.ItemAdded -= OnItemAdded;
            if (active == this) active = null;
        }

        private void OnItemAdded(NewsDirector.FeedItem item)
        {
            if (open) return;
            unread++;
            toast = item;
            toastUntil = Time.unscaledTime + 5f;
        }

        // ---------- раскладка ----------

        private const float Gap = 8f;

        // Часы и кнопка NEWS стоят столбиком слева от панели акций и вместе с ней одной высоты.
        private static Rect ClockRect
        {
            get
            {
                Rect stock = HudView.StockRect;
                float w = Screen.height * 0.34f;
                return new Rect(stock.x - Gap - w, stock.y, w, stock.height - ToggleHeight - Gap);
            }
        }

        private static float ToggleHeight => Screen.height * 0.06f;

        private static Rect ToggleRect
        {
            get
            {
                Rect c = ClockRect;
                return new Rect(c.x, c.yMax + Gap, c.width, ToggleHeight);
            }
        }

        private static Rect SkipRect
        {
            get
            {
                Rect stock = HudView.StockRect;
                return new Rect(stock.x, stock.yMax + Gap, stock.width, Screen.height * 0.06f);
            }
        }

        /// <summary>Под чем висят лента и всплывающая новость.</summary>
        private static Rect FeedAnchor => IsNight ? SkipRect : HudView.StockRect;

        private static float FeedWidth => Mathf.Min(Screen.width * 0.46f, Screen.height * 0.62f);

        private Rect PanelRect
        {
            get
            {
                float H = Screen.height;
                Rect anchor = FeedAnchor;
                float w = FeedWidth;
                float y = anchor.yMax + Gap;
                // Терминал взлома начинается на 0.56 высоты: лента не должна закрывать его кнопку CANCEL.
                float bottom = H * (HackTerminal.IsOpen ? 0.545f : 0.63f);
                return new Rect(anchor.xMax - w, y, w, bottom - y);
            }
        }

        private static bool IsNight => GameClock.Instance != null && GameClock.Instance.IsNight;

        private bool HitsUi(Vector2 gui)
        {
            if (GameClock.Instance == null) return false;
            if (ClockRect.Contains(gui) || ToggleRect.Contains(gui)) return true;
            if (IsNight && SkipRect.Contains(gui)) return true;
            return open && PanelRect.Contains(gui);
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (GameClock.Instance == null) return;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (ToggleRect.Contains(gui))
            {
                consumedFrame = Time.frameCount;
                open = !open;
                PlayerPrefs.SetInt(OpenKey, open ? 1 : 0);
                if (open)
                {
                    unread = 0;
                    toast = null;
                }
                return;
            }

            if (IsNight && SkipRect.Contains(gui))
            {
                consumedFrame = Time.frameCount;
                GameClock.Instance.SkipToMorning();
                return;
            }

            if (ClockRect.Contains(gui) || (open && PanelRect.Contains(gui))) consumedFrame = Time.frameCount;
        }

        // ---------- рисование ----------

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            GameClock clock = GameClock.Instance;
            NewsDirector director = NewsDirector.Instance;
            if (clock == null || director == null) return;

            float H = Screen.height;
            bool night = clock.IsNight;

            // Часы.
            Rect cr = ClockRect;
            Color accent = night ? new Color(0.6f, 0.7f, 1f) : new Color(1f, 0.85f, 0.4f);
            UiKit.PanelOutlined(cr, new Color(0.07f, 0.08f, 0.12f, 0.9f), new Color(accent.r, accent.g, accent.b, 0.7f), 2f, cr.height * 0.4f);
            UiKit.Text(cr, Loc.F("Day {0}", clock.Day) + "   " + GameClock.Format(clock.MinuteOfDay) + (night ? "   " + Loc.T("NIGHT") : ""), Mathf.RoundToInt(H * 0.034f), accent);

            // Кнопка NEWS с бейджем.
            Rect tr = ToggleRect;
            UiKit.PanelOutlined(tr, new Color(0.12f, 0.14f, 0.2f, 0.92f), new Color(1f, 1f, 1f, 0.25f), 2f, tr.height * 0.4f);
            UiKit.Text(tr, Loc.T("NEWS") + (open ? "  ▲" : "  ▼"), Mathf.RoundToInt(H * 0.03f), Color.white);
            if (!open && unread > 0)
            {
                float b = tr.height * 0.7f;
                var badge = new Rect(tr.x - b * 0.4f, tr.y - b * 0.3f, b, b);
                UiKit.PanelOutlined(badge, new Color(0.9f, 0.25f, 0.25f), Color.white, 2f, b * 0.5f);
                UiKit.Text(badge, unread.ToString(), Mathf.RoundToInt(H * 0.026f), Color.white);
            }

            // Перемотка ночи.
            if (night)
            {
                Rect sr = SkipRect;
                UiKit.PanelOutlined(sr, new Color(0.18f, 0.25f, 0.5f, 0.95f), new Color(0.7f, 0.8f, 1f, 0.6f), 2f, sr.height * 0.4f);
                UiKit.Text(sr, Loc.T("SKIP TO MORNING"), Mathf.RoundToInt(H * 0.026f), Color.white);
            }

            if (open) DrawPanel(director, clock);
            else DrawToast();
        }

        private void DrawToast()
        {
            if (toast == null || Time.unscaledTime > toastUntil) return;

            float H = Screen.height;
            float a = Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.6f);
            Rect anchor = FeedAnchor;
            float w = FeedWidth;
            int fs = Mathf.RoundToInt(H * 0.024f);
            float h = UiKit.MeasureHeight(toast.text, fs, w - fs * 1.2f, false) + fs * 1.2f;
            var r = new Rect(anchor.xMax - w, anchor.yMax + Gap, w, h);

            Color c = toast.color;
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.92f * a), new Color(c.r, c.g, c.b, 0.8f * a), 2f, fs * 0.6f);
            UiKit.Text(new Rect(r.x + fs * 0.6f, r.y + fs * 0.6f, r.width - fs * 1.2f, r.height - fs * 1.2f), toast.text, fs,
                new Color(c.r, c.g, c.b, a), TextAnchor.UpperLeft, false, true, false);
        }

        private void DrawPanel(NewsDirector director, GameClock clock)
        {
            float H = Screen.height;
            Rect p = PanelRect;
            UiKit.PanelOutlined(p, new Color(0.06f, 0.07f, 0.11f, 0.9f), new Color(1f, 1f, 1f, 0.18f), 2f, H * 0.02f);

            int fs = Mathf.RoundToInt(H * 0.022f);
            float pad = fs * 0.7f;
            float y = p.y + pad;
            float w = p.width - pad * 2f;

            // Активное или ближайшее событие.
            NewsEvent ev = director.ActiveEvent;
            bool live = ev != null;
            if (ev == null) ev = director.NextEvent;

            if (ev != null && !clock.IsNight)
            {
                float h = fs * 3.6f;
                var card = new Rect(p.x + pad, y, w, h);
                Color c = live ? new Color(1f, 0.7f, 0.35f) : new Color(0.7f, 0.85f, 1f);
                UiKit.PanelOutlined(card, new Color(0.12f, 0.12f, 0.18f, 0.95f), new Color(c.r, c.g, c.b, 0.7f), 2f, fs * 0.5f);

                string head = live ? Loc.F("NOW: {0}  x{1}", ev.Title, ev.multiplier.ToString("0.#")) : Loc.F("NEXT {0}: {1}", GameClock.Format(ev.start), ev.Title);
                UiKit.Text(new Rect(card.x + pad * 0.6f, card.y + fs * 0.2f, card.width - pad * 1.2f, fs * 1.5f), head, fs, c, TextAnchor.MiddleLeft);

                // Полоска: идёт событие (до конца) или обратный отсчёт до начала.
                float frac = live ? Mathf.InverseLerp(ev.start, ev.end, clock.Absolute) : 1f - Mathf.Clamp01((ev.start - clock.Absolute) / 120f);
                var bar = new Rect(card.x + pad * 0.6f, card.y + fs * 2.0f, card.width - pad * 1.2f, fs * 0.6f);
                UiKit.Panel(bar, new Color(1f, 1f, 1f, 0.12f), bar.height * 0.5f);
                UiKit.Panel(new Rect(bar.x, bar.y, bar.width * frac, bar.height), c, bar.height * 0.5f);

                string sub = live ? Loc.F("Ends {0}", GameClock.Format(ev.end))
                    : Loc.F(clock.Absolute >= ev.prepStart && ev.template.leadMinutes > 0f ? "Prep window open: x{0} for key pranks" : "Bonus x{0}", ev.multiplier.ToString("0.#"));
                UiKit.Text(new Rect(card.x + pad * 0.6f, card.y + fs * 2.6f, card.width - pad * 1.2f, fs * 1f), sub, Mathf.RoundToInt(fs * 0.85f), new Color(0.8f, 0.83f, 0.9f), TextAnchor.MiddleLeft, false);
                y += h + pad * 0.7f;
            }

            // Новости: новые сверху, сколько поместится.
            var feed = director.Feed;
            for (int i = 0; i < feed.Count; i++)
            {
                NewsDirector.FeedItem item = feed[i];
                string head = Loc.F("D{0}", item.day) + " " + GameClock.Format(item.minuteOfDay) + "  ";
                string text = head + item.text;
                float th = UiKit.MeasureHeight(text, fs, w, false);
                if (y + th > p.yMax - pad) break;

                Color c = item.color;
                if (item.important) UiKit.Panel(new Rect(p.x + pad * 0.4f, y, 3f, th), c, 1.5f);
                UiKit.Text(new Rect(p.x + pad, y, w, th), text, fs, c, TextAnchor.UpperLeft, false, true, false);
                y += th + pad * 0.6f;
            }
        }
    }
}
