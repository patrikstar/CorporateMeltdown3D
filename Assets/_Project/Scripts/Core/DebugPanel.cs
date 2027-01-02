#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Debug panel: a floating button above the whole interface in every scene. A tap opens the panel, a drag
    /// moves the button, and its place is remembered. The class is not compiled into release builds. To add an
    /// item, add one Toggle or Action line in Awake.
    /// </summary>
    public class DebugPanel : MonoBehaviour, IInputOverlay
    {
        private class Row
        {
            public string label;
            public Func<bool> get;        // null for one-time actions
            public Action<bool> set;
            public Action run;
            public Func<string> value;    // what an action button shows instead of RUN
            public Func<bool> available;  // null: always available
            public bool Available => available == null || available();
        }

        private const string PosXKey = "debug_button_x";
        private const string PosYKey = "debug_button_y";

        /// <summary>Hides the button, for example while README screenshots are taken.</summary>
        public static bool Hidden { get; set; }

        private readonly List<Row> rows = new List<Row>();

        private bool open;
        private bool dragging;
        private Vector2 pressStart;
        private Vector2 grabOffset;
        private Vector2 place; // button centre as a fraction of the free area, OnGUI coordinates

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Hidden = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("DebugPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<DebugPanel>();
        }

        private void Awake()
        {
            useGUILayout = false;
            place = new Vector2(PlayerPrefs.GetFloat(PosXKey, 0f), PlayerPrefs.GetFloat(PosYKey, 0.5f));

            Toggle("Unlock all levels", () => DebugOptions.UnlockLevels, v => DebugOptions.UnlockLevels = v);
            Toggle("Guards can't catch me", () => DebugOptions.NoCatching, v => DebugOptions.NoCatching = v);
            Action("Drop stock to the goal", DropStock, () => StockTicker.Instance != null && !StockTicker.Instance.GoalReached
                && (GameManager.Instance == null || GameManager.Instance.IsPlaying));
            Action("Language", NextLanguage, null, () => Loc.CodeOf(Loc.Current).ToUpperInvariant());
        }

        private void OnEnable()
        {
            GameInput.Overlay = this;
        }

        private void OnDisable()
        {
            if (ReferenceEquals(GameInput.Overlay, this)) GameInput.Overlay = null;
        }

        private void Toggle(string label, Func<bool> get, Action<bool> set)
        {
            rows.Add(new Row { label = label, get = get, set = set });
        }

        private void Action(string label, Action run, Func<bool> available = null, Func<string> value = null)
        {
            rows.Add(new Row { label = label, run = run, available = available, value = value });
        }

        private static void NextLanguage()
        {
            Loc.Current = Loc.All[((int)Loc.Current + 1) % Loc.All.Length];
        }

        private static void DropStock()
        {
            StockTicker s = StockTicker.Instance;
            GameEvents.RaisePrankScored(s.TargetPrice - s.Price, "DEBUG");
        }

        // ---------- layout ----------

        private static float Unit => Mathf.Min(Screen.width, Screen.height);
        private static float ButtonSize => Unit * 0.1f;

        /// <summary>Where the button centre may be: the screen without cutouts and margins.</summary>
        private static Rect Travel
        {
            get
            {
                Rect safe = Screen.safeArea;
                float m = ButtonSize * 0.5f + 8f;
                return new Rect(safe.x + m, Screen.height - safe.yMax + m, Mathf.Max(1f, safe.width - 2f * m), Mathf.Max(1f, safe.height - 2f * m));
            }
        }

        private Vector2 ButtonCenter
        {
            get
            {
                Rect t = Travel;
                return new Vector2(t.x + t.width * place.x, t.y + t.height * place.y);
            }
            set
            {
                Rect t = Travel;
                place = new Vector2(Mathf.Clamp01((value.x - t.x) / t.width), Mathf.Clamp01((value.y - t.y) / t.height));
            }
        }

        private Rect ButtonRect
        {
            get
            {
                float s = ButtonSize;
                Vector2 c = ButtonCenter;
                return new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s);
            }
        }

        private Rect CardRect
        {
            get
            {
                float u = Unit;
                float w = u * 0.86f;
                float h = u * (0.19f + 0.13f * rows.Count);
                return new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            }
        }

        private Rect CloseRect
        {
            get
            {
                float s = Unit * 0.09f;
                Rect c = CardRect;
                return new Rect(c.xMax - s - Unit * 0.03f, c.y + Unit * 0.03f, s, s);
            }
        }

        private Rect RowRect(int i)
        {
            float u = Unit;
            Rect c = CardRect;
            return new Rect(c.x + u * 0.04f, c.y + u * (0.15f + 0.13f * i), c.width - u * 0.08f, u * 0.11f);
        }

        // ---------- input ----------

        private static Vector2 ToGui(Vector2 screen)
        {
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        /// <summary>
        /// An open panel takes the whole screen: a tap outside closes it and does not reach the game.
        /// </summary>
        public bool Hit(Vector2 screenPosition)
        {
            return !Hidden && (open || ButtonRect.Contains(ToGui(screenPosition)));
        }

        public void Press(Vector2 screenPosition)
        {
            dragging = false;
            pressStart = ToGui(screenPosition);
            grabOffset = ButtonCenter - pressStart;
        }

        public void Move(Vector2 screenPosition)
        {
            Vector2 p = ToGui(screenPosition);
            if (!dragging && (p - pressStart).magnitude > Mathf.Max(14f, Unit * 0.02f)) dragging = true;
            if (dragging && !open) ButtonCenter = p + grabOffset;
        }

        public void Release(Vector2 screenPosition)
        {
            if (dragging)
            {
                Cancel();
                return;
            }

            if (open) Tap(ToGui(screenPosition));
            else open = true;
        }

        public void Cancel()
        {
            if (dragging && !open)
            {
                PlayerPrefs.SetFloat(PosXKey, place.x);
                PlayerPrefs.SetFloat(PosYKey, place.y);
                PlayerPrefs.Save();
            }
            dragging = false;
        }

        private void Tap(Vector2 gui)
        {
            if (CloseRect.Contains(gui) || !CardRect.Contains(gui))
            {
                open = false;
                return;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                if (!RowRect(i).Contains(gui)) continue;
                Row r = rows[i];
                if (!r.Available) return;
                if (r.get != null) r.set(!r.get());
                else r.run();
                return;
            }
        }

        // ---------- drawing ----------

        private void OnGUI()
        {
            GUI.depth = -1000; // above every other OnGUI
            if (Hidden || Event.current.type != EventType.Repaint) return;

            if (open) DrawCard();
            else DrawFloatingButton();
        }

        private void DrawFloatingButton()
        {
            Rect b = ButtonRect;
            bool active = DebugOptions.UnlockLevels || DebugOptions.NoCatching;
            Color fill = active ? new Color(0.85f, 0.35f, 0.2f, 0.8f) : new Color(0.35f, 0.25f, 0.6f, 0.8f);
            UiKit.PanelOutlined(b, fill, new Color(1f, 1f, 1f, 0.35f), 2f, b.width * 0.5f);
            UiKit.Text(b, "DBG", Mathf.RoundToInt(b.height * 0.32f), Color.white);
        }

        private void DrawCard()
        {
            float u = Unit;
            UiKit.Panel(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.5f), 0f);

            Rect card = CardRect;
            UiKit.PanelOutlined(card, new Color(0.08f, 0.09f, 0.13f, 0.98f), new Color(1f, 1f, 1f, 0.2f), 3f, u * 0.035f);
            UiKit.Text(new Rect(card.x + u * 0.05f, card.y + u * 0.03f, card.width * 0.6f, u * 0.09f), "DEBUG",
                Mathf.RoundToInt(u * 0.05f), new Color(0.97f, 0.82f, 0.25f), TextAnchor.MiddleLeft);

            Rect close = CloseRect;
            UiKit.Panel(close, new Color(0.3f, 0.34f, 0.45f));
            UiKit.Text(close, "X", Mathf.RoundToInt(u * 0.04f), Color.white);

            for (int i = 0; i < rows.Count; i++) DrawRow(RowRect(i), rows[i]);
        }

        private static void DrawRow(Rect r, Row row)
        {
            float u = Unit;
            float alpha = row.Available ? 1f : 0.35f;
            UiKit.Panel(r, new Color(1f, 1f, 1f, 0.07f), u * 0.02f);
            UiKit.Text(new Rect(r.x + u * 0.03f, r.y, r.width * 0.7f, r.height), row.label,
                Mathf.RoundToInt(u * 0.036f), new Color(1f, 1f, 1f, alpha), TextAnchor.MiddleLeft, false);

            var button = new Rect(r.xMax - u * 0.17f, r.y + r.height * 0.17f, u * 0.15f, r.height * 0.66f);
            bool isToggle = row.get != null;
            bool on = isToggle && row.get();
            Color fill = !isToggle ? new Color(0.3f, 0.45f, 0.6f, alpha) : on ? new Color(0.2f, 0.65f, 0.35f) : new Color(0.3f, 0.32f, 0.38f);
            UiKit.Panel(button, fill, button.height * 0.5f);
            UiKit.Text(button, row.value != null ? row.value() : !isToggle ? "RUN" : on ? "ON" : "OFF", Mathf.RoundToInt(u * 0.032f), new Color(1f, 1f, 1f, alpha));
        }
    }
}
#endif
