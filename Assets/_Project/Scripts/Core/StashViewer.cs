using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Окно шкафа со снаряжением в квартире: выбор предметов, которые игрок возьмёт на уровень.
    /// В сумке ограниченное число слотов (Loadout.Slots). Тап по карточке кладёт предмет в сумку или достаёт.
    /// </summary>
    public class StashViewer : MonoBehaviour
    {
        private static StashViewer active;
        private static int consumedFrame = -1;
        private static int closedFrame = -1;

        [SerializeField] private List<Inventory.ItemIconEntry> icons = new List<Inventory.ItemIconEntry>();

        private bool open;
        private string message;
        private float messageUntil;

        public static bool IsOpen => active != null && active.open;
        public static bool BlocksPause => IsOpen || closedFrame == Time.frameCount;

        public static bool ConsumesTap(Vector2 screenPosition)
        {
            return active != null && (active.open || consumedFrame == Time.frameCount);
        }

        public void SetIcons(List<Inventory.ItemIconEntry> entries)
        {
            icons = entries;
        }

        private void OnEnable()
        {
            active = this;
            GameInput.Tapped += OnTapped;
            ApartmentFlow.StashRequested += Open;
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            ApartmentFlow.StashRequested -= Open;
            if (active == this) active = null;
        }

        private void Open()
        {
            open = true;
            message = null;
            consumedFrame = Time.frameCount;
        }

        private void Close()
        {
            open = false;
            closedFrame = Time.frameCount;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (open && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        private Texture2D IconFor(ItemKind kind)
        {
            foreach (Inventory.ItemIconEntry e in icons)
                if (e.kind == kind) return e.icon;
            return null;
        }

        // ---------- раскладка ----------

        private static Rect Card
        {
            get
            {
                float H = Screen.height;
                return new Rect(Screen.width * 0.5f - H * 0.62f, H * 0.07f, H * 1.24f, H * 0.86f);
            }
        }

        private static Rect ItemCard(int i, int count)
        {
            float H = Screen.height;
            Rect c = Card;
            float gap = H * 0.03f;
            float w = (c.width - H * 0.08f - gap * (count - 1)) / count;
            return new Rect(c.x + H * 0.04f + i * (w + gap), c.y + H * 0.2f, w, H * 0.42f);
        }

        private static Rect DoneRect
        {
            get
            {
                float H = Screen.height;
                Rect c = Card;
                return new Rect(c.center.x - H * 0.17f, c.yMax - H * 0.115f, H * 0.34f, H * 0.075f);
            }
        }

        // ---------- ввод ----------

        private void OnTapped(Vector2 screenPosition)
        {
            if (!open) return;
            consumedFrame = Time.frameCount;

            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            if (DoneRect.Contains(gui) || !Card.Contains(gui))
            {
                Close();
                return;
            }

            for (int i = 0; i < Loadout.Available.Length; i++)
            {
                if (!ItemCard(i, Loadout.Available.Length).Contains(gui)) continue;

                if (!Loadout.Toggle(Loadout.Available[i]))
                {
                    message = "Your bag is full. Remove an item first.";
                    messageUntil = Time.unscaledTime + 2.2f;
                }
                return;
            }
        }

        // ---------- рисование ----------

        private void OnGUI()
        {
            if (!open || Event.current.type != EventType.Repaint) return;

            float H = Screen.height;
            UiKit.Panel(new Rect(0f, 0f, Screen.width, H), new Color(0f, 0f, 0f, 0.6f), 0f);

            Rect card = Card;
            Color accent = new Color(1f, 0.7f, 0.4f);
            UiKit.PanelOutlined(card, new Color(0.08f, 0.09f, 0.13f, 0.98f), new Color(accent.r, accent.g, accent.b, 0.55f), 3f, H * 0.03f);

            UiKit.Text(new Rect(card.x, card.y + H * 0.02f, card.width, H * 0.08f), Loc.T("GEAR CLOSET"), Mathf.RoundToInt(H * 0.055f), accent);
            UiKit.Text(new Rect(card.x, card.y + H * 0.1f, card.width, H * 0.06f),
                Loc.F("Pick what to take to work: {0} / {1} slots used", Loadout.Items.Count, Loadout.Slots),
                Mathf.RoundToInt(H * 0.03f), new Color(0.8f, 0.83f, 0.9f), TextAnchor.MiddleCenter, false);

            int n = Loadout.Available.Length;
            for (int i = 0; i < n; i++) DrawItemCard(ItemCard(i, n), Loadout.Available[i]);

            // Сообщение, например «сумка полна».
            if (!string.IsNullOrEmpty(message) && Time.unscaledTime < messageUntil)
            {
                UiKit.Text(new Rect(card.x, card.y + H * 0.64f, card.width, H * 0.06f), Loc.T(message),
                    Mathf.RoundToInt(H * 0.03f), new Color(1f, 0.6f, 0.45f));
            }

            Rect done = DoneRect;
            UiKit.PanelOutlined(done, new Color(0.2f, 0.65f, 0.35f), new Color(1f, 1f, 1f, 0.25f), 2f, done.height * 0.35f);
            UiKit.Text(done, Loc.T("DONE"), Mathf.RoundToInt(H * 0.04f), Color.white);
        }

        private void DrawItemCard(Rect r, ItemKind kind)
        {
            float H = Screen.height;
            bool packed = Loadout.Contains(kind);
            Color accent = packed ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.15f);

            UiKit.PanelOutlined(r, packed ? new Color(0.13f, 0.2f, 0.17f, 0.98f) : new Color(0.1f, 0.11f, 0.16f, 0.98f),
                accent, 3f, H * 0.025f);

            float iconSize = r.width * 0.55f;
            var iconRect = new Rect(r.center.x - iconSize * 0.5f, r.y + r.height * 0.05f, iconSize, iconSize);
            Texture2D icon = IconFor(kind);
            if (icon != null) GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
            else UiKit.Text(iconRect, kind.ToString().Substring(0, 1), Mathf.RoundToInt(iconSize * 0.6f), Color.white);

            UiKit.Text(new Rect(r.x, r.y + r.height * 0.45f, r.width, r.height * 0.1f),
                ItemInfo.DisplayName(kind).Replace("\n", " ") + (kind == ItemKind.FlashDrive ? " x" + Progress.FlashDrives : ""),
                Mathf.RoundToInt(H * 0.03f), Color.white);
            UiKit.Text(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.55f, r.width * 0.84f, r.height * 0.27f), ItemInfo.Description(kind),
                Mathf.RoundToInt(H * 0.0225f), new Color(0.78f, 0.81f, 0.88f), TextAnchor.UpperCenter, false, true, false);

            var status = new Rect(r.x + r.width * 0.12f, r.yMax - r.height * 0.14f, r.width * 0.76f, r.height * 0.1f);
            UiKit.PanelOutlined(status, packed ? new Color(0.2f, 0.6f, 0.35f) : new Color(0.2f, 0.22f, 0.3f),
                new Color(1f, 1f, 1f, 0.2f), 2f, status.height * 0.4f);
            UiKit.Text(status, Loc.T(packed ? "IN BAG" : "TAKE"), Mathf.RoundToInt(H * 0.026f), Color.white);
        }
    }
}
