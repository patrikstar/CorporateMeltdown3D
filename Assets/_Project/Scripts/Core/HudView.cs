using UnityEngine;
using UnityEngine.UIElements;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// HUD на UI Toolkit: сердечки жизней, панель акций со стрелкой и прогрессом,
    /// всплывающие подписи и экран конца раунда. Не интерактивен (не перехватывает ввод).
    /// Добавляется GameManager'ом.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        private const float PW = 475f, PH = 162f;
        private const float StockRight = 16f, StockTop = 12f;

        /// <summary>Панель акций в координатах OnGUI: по ней выравниваются часы и новости.</summary>
        public static Rect StockRect
        {
            get
            {
                float s = Screen.height / 1080f; // HUD масштабируется по высоте экрана, см. Ui
                return new Rect(Screen.width - (StockRight + PW) * s, StockTop * s, PW * s, PH * s);
            }
        }

        private VisualElement[] hearts;
        private Label price, change, goal, labelPill, securityPill;
        private VisualElement arrowUp, arrowDown, flat, barFill, labelBox, securityBox;
        private VisualElement endOverlay, endCard;
        private Label endTitle, endSubtitle;
        private int livesShown = -1;
        private GameState stateShown = (GameState)(-1);
        private Language languageShown;

        private void Start()
        {
            VisualElement root = Ui.Root;
            BuildLives(root);
            BuildStock(root);
            BuildPills(root);
            BuildEnd(root);
        }

        private void OnDestroy()
        {
            // Корень принадлежит UIDocument сцены и уничтожается вместе с ней.
        }

        // ---------- построение ----------

        private void BuildLives(VisualElement root)
        {
            int n = GameManager.Instance != null ? GameManager.Instance.StartLives : 3;
            float heart = 59f, gap = heart * 0.15f, pad = heart * 0.3f;
            float w = pad * 2f + n * heart + (n - 1) * gap, h = heart + pad * 2f;

            var bg = Ui.Box(root, 16f, 12f, w, h, new Color(0.07f, 0.08f, 0.12f, 0.85f), h * 0.4f);
            Ui.Border(bg, Ui.PanelBorder, 2f);

            hearts = new VisualElement[n];
            Texture2D tex = UiKit.HeartTexture;
            for (int i = 0; i < n; i++)
                hearts[i] = Ui.Image(bg, tex, pad + i * (heart + gap) - 2f, pad - 2f, heart, Color.white);
        }

        private void BuildStock(VisualElement root)
        {
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.position = Position.Absolute;
            panel.style.right = StockRight;
            panel.style.top = StockTop;
            panel.style.width = PW;
            panel.style.height = PH;
            panel.style.backgroundColor = Ui.PanelBg;
            Ui.Radius(panel, PH * 0.22f);
            Ui.Border(panel, Ui.PanelBorder, 2f);
            root.Add(panel);

            float pad = PH * 0.12f;
            Ui.Text(panel, pad, pad * 0.5f, PW * 0.5f, PH * 0.26f, 24, Ui.Muted, TextAnchor.MiddleLeft).text = "ACME CORP";
            price = Ui.Text(panel, pad, PH * 0.26f, PW * 0.62f, PH * 0.42f, 70, Color.white, TextAnchor.MiddleLeft);

            float cx = PW - pad - PH * 0.45f, cy = PH * 0.34f;
            float asz = PH * 0.38f;
            arrowUp = Ui.Image(panel, UiKit.ArrowTexture(true), cx - asz * 0.5f, cy - asz * 0.5f, asz, Color.white);
            arrowDown = Ui.Image(panel, UiKit.ArrowTexture(false), cx - asz * 0.5f, cy - asz * 0.5f, asz, Color.white);
            float bw = PH * 0.34f;
            flat = Ui.Box(panel, cx - bw * 0.5f, cy - PH * 0.03f, bw, PH * 0.06f, Color.white, PH * 0.03f);
            change = Ui.Text(panel, cx - PH * 0.6f, PH * 0.54f, PH * 1.2f, PH * 0.2f, 28, Color.white);

            float bh = PH * 0.09f, by = PH - pad - bh, bwid = PW * 0.6f;
            var track = Ui.Box(panel, pad, by, bwid, bh, new Color(1f, 1f, 1f, 0.12f), bh * 0.5f);
            barFill = Ui.Box(track, 0f, 0f, bh, bh, Color.white, bh * 0.5f);
            barFill.userData = bwid;
            goal = Ui.Text(panel, pad + bwid + 6f, by - PH * 0.06f, PH * 0.7f, PH * 0.2f, 24, Ui.Muted, TextAnchor.MiddleLeft);
        }

        private VisualElement MakePill(VisualElement root, out Label label)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.position = Position.Absolute;
            box.style.left = 0f;
            box.style.right = 0f;
            box.style.alignItems = Align.Center;
            box.style.display = DisplayStyle.None;
            root.Add(box);

            var pill = new VisualElement { pickingMode = PickingMode.Ignore };
            pill.style.backgroundColor = new Color(0.07f, 0.08f, 0.12f, 0.82f);
            pill.style.paddingLeft = 30f;
            pill.style.paddingRight = 30f;
            pill.style.paddingTop = 8f;
            pill.style.paddingBottom = 8f;
            Ui.Radius(pill, 40f);
            Ui.Border(pill, Color.white, 2f);
            box.Add(pill);

            label = Ui.Text(null, 0, 0, 0, 0, 50, Color.white);
            label.style.position = Position.Relative;
            label.style.width = StyleKeyword.Auto;
            label.style.height = StyleKeyword.Auto;
            label.style.left = StyleKeyword.Auto;
            label.style.top = StyleKeyword.Auto;
            pill.Add(label);
            box.userData = pill;
            return box;
        }

        private void BuildPills(VisualElement root)
        {
            labelBox = MakePill(root, out labelPill);
            securityBox = MakePill(root, out securityPill);
            securityPill.style.fontSize = 42;
        }

        private void BuildEnd(VisualElement root)
        {
            endOverlay = Ui.Box(root, 0f, 0f, 0f, 0f, new Color(0f, 0f, 0f, 0.5f));
            endOverlay.style.right = 0f;
            endOverlay.style.bottom = 0f;
            endOverlay.style.width = StyleKeyword.Auto;
            endOverlay.style.height = StyleKeyword.Auto;
            endOverlay.style.alignItems = Align.Center;
            endOverlay.style.justifyContent = Justify.Center;
            endOverlay.style.display = DisplayStyle.None;

            endCard = new VisualElement { pickingMode = PickingMode.Ignore };
            endCard.style.width = 864f;
            endCard.style.height = 367f;
            endCard.style.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 0.95f);
            endCard.style.alignItems = Align.Center;
            endCard.style.justifyContent = Justify.Center;
            Ui.Radius(endCard, 43f);
            endOverlay.Add(endCard);

            endTitle = Ui.Text(null, 0, 0, 0, 0, 92, Color.white);
            endSubtitle = Ui.Text(null, 0, 0, 0, 0, 38, new Color(0.8f, 0.83f, 0.9f), TextAnchor.MiddleCenter, false);
            foreach (var l in new[] { endTitle, endSubtitle })
            {
                l.style.position = Position.Relative;
                l.style.width = StyleKeyword.Auto;
                l.style.height = StyleKeyword.Auto;
                l.style.left = StyleKeyword.Auto;
                l.style.top = StyleKeyword.Auto;
                endCard.Add(l);
            }
            endSubtitle.style.marginTop = 14f;
        }

        // ---------- обновление ----------

        private void Update()
        {
            if (hearts == null) return;
            UpdateLives();
            UpdateStock();
            UpdateEnd();
        }

        private void UpdateLives()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Lives == livesShown) return;
            livesShown = gm.Lives;
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].style.unityBackgroundImageTintColor =
                    i < livesShown ? new Color(1f, 0.28f, 0.35f) : new Color(0.3f, 0.32f, 0.4f, 0.8f);
        }

        private void UpdateStock()
        {
            var s = StockTicker.Instance;
            if (s == null) return;

            price.text = "$" + s.Price.ToString("0.0");
            price.style.color = s.GoalReached ? new Color(0.45f, 1f, 0.55f) : Color.white;

            float diff = s.Price - s.StartPrice;
            bool down = diff < -0.05f, up = diff > 0.05f;
            Color trend = down ? new Color(1f, 0.35f, 0.3f) : up ? new Color(0.35f, 0.9f, 0.45f) : new Color(0.6f, 0.64f, 0.72f);

            float recent = Mathf.Clamp01(1f - (Time.unscaledTime - s.LastLabelTime) / 1.5f);
            float scale = 1f + 0.35f * recent;

            arrowUp.style.display = up ? DisplayStyle.Flex : DisplayStyle.None;
            arrowDown.style.display = down ? DisplayStyle.Flex : DisplayStyle.None;
            flat.style.display = (up || down) ? DisplayStyle.None : DisplayStyle.Flex;
            VisualElement arrow = up ? arrowUp : arrowDown;
            arrow.style.unityBackgroundImageTintColor = trend;
            arrow.style.scale = new Scale(new Vector2(scale, scale));
            flat.style.backgroundColor = trend;

            change.text = diff.ToString("+0.0;-0.0;0.0");
            change.style.color = trend;

            float f = Mathf.Clamp01((s.StartPrice - s.Price) / Mathf.Max(0.01f, s.StartPrice - s.TargetPrice));
            float full = (float)barFill.userData;
            barFill.style.display = f > 0.01f ? DisplayStyle.Flex : DisplayStyle.None;
            barFill.style.width = Mathf.Max(PH * 0.09f, full * f);
            barFill.style.backgroundColor = Color.Lerp(new Color(1f, 0.75f, 0.2f), new Color(0.35f, 0.9f, 0.45f), f);
            goal.text = "$" + s.TargetPrice.ToString("0");

            // Подпись пранка.
            float age = Time.unscaledTime - s.LastLabelTime;
            if (age < 2.5f && !string.IsNullOrEmpty(s.LastLabel))
            {
                float a = Mathf.Clamp01((2.5f - age) / 0.6f);
                float rise = Mathf.Min(age, 0.5f) * 65f;
                ShowPill(labelBox, labelPill, s.LastLabel + "   " + s.LastDelta.ToString("+0.0;-0.0") + "$",
                    292f - rise, new Color(1f, 0.85f, 0.25f), a);
            }
            else labelBox.style.display = DisplayStyle.None;

            if (Time.unscaledTime < s.SecurityMsgUntil)
            {
                float a = Mathf.Clamp01((s.SecurityMsgUntil - Time.unscaledTime) / 0.6f);
                ShowPill(securityBox, securityPill, Loc.T("Security is now on patrol!"), 400f, new Color(1f, 0.42f, 0.38f), a);
            }
            else securityBox.style.display = DisplayStyle.None;
        }

        private static void ShowPill(VisualElement box, Label label, string text, float y, Color color, float alpha)
        {
            box.style.display = DisplayStyle.Flex;
            box.style.top = y;
            box.style.opacity = alpha;
            label.text = text;
            label.style.color = color;
            var pill = (VisualElement)box.userData;
            Ui.Border(pill, Ui.WithAlpha(color, 0.5f), 2f);
        }

        private void UpdateEnd()
        {
            var gm = GameManager.Instance;
            if (gm == null || (gm.State == stateShown && Loc.Current == languageShown)) return;
            stateShown = gm.State;
            languageShown = Loc.Current;

            string title = null, subtitle = null;
            Color color = Color.white;
            switch (stateShown)
            {
                case GameState.Caught: title = "CAUGHT!"; subtitle = "tap to retry"; color = new Color(1f, 0.45f, 0.4f); break;
                case GameState.GameOver: title = "GAME OVER"; subtitle = "tap to restart"; color = new Color(1f, 0.4f, 0.4f); break;
                case GameState.Won:
                    title = "YOU ESCAPED!";
                    subtitle = GameSession.Current != null && ApartmentFlow.CanLoadApartment ? "tap to go home" : "tap to play again"; color = new Color(0.45f, 1f, 0.55f); break;
            }

            endOverlay.style.display = title == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (title == null) return;
            endTitle.text = Loc.T(title);
            endTitle.style.color = color;
            endSubtitle.text = Loc.T(subtitle);
            Ui.Border(endCard, Ui.WithAlpha(color, 0.6f), 3f);
        }
    }
}
