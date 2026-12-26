using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Инвентарь: слоты внизу экрана. Тап по слоту выбирает предмет, повторный тап снимает выбор.
    /// Слоты рисуются через OnGUI, тапы по ним ловятся вручную в TryHandleTap.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        public static Inventory Instance { get; private set; }

        [System.Serializable]
        public class ItemIconEntry
        {
            public ItemKind kind;
            public Texture2D icon;
        }

        [SerializeField] private int maxSlots = 4;
        [SerializeField] private List<ItemIconEntry> icons = new List<ItemIconEntry>();

        private readonly List<ItemKind> items = new List<ItemKind>();
        private int selected = -1;

        public int Count => items.Count;
        public bool HasSelection => selected >= 0 && selected < items.Count;
        public ItemKind Selected => items[selected];

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            // На уровне компании инвентарь стартует с предметами, взятыми из квартиры.
            if (GameSession.Current == null) return;
            foreach (ItemKind kind in Loadout.Items) Add(kind);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetIcons(List<ItemIconEntry> entries)
        {
            icons = entries;
        }

        private Texture2D GetIcon(ItemKind kind)
        {
            foreach (ItemIconEntry e in icons)
                if (e.kind == kind) return e.icon;
            return null;
        }

        public bool Add(ItemKind kind)
        {
            if (items.Count >= maxSlots) return false;
            items.Add(kind);
            return true;
        }

        public void ConsumeSelected()
        {
            if (!HasSelection) return;
            items.RemoveAt(selected);
            selected = -1;
        }

        /// <summary>Убирает из сумки один предмет указанного вида (например, использованную флешку).</summary>
        public bool Consume(ItemKind kind)
        {
            int index = items.IndexOf(kind);
            if (index < 0) return false;

            items.RemoveAt(index);
            if (selected == index) selected = -1;
            else if (selected > index) selected--;
            return true;
        }

        public void ClearSelection()
        {
            selected = -1;
        }

        private float SlotSize => Screen.height * 0.13f;

        private Rect SlotRect(int i)
        {
            float size = SlotSize;
            float gap = size * 0.12f;
            float total = maxSlots * size + (maxSlots - 1) * gap;
            float x = (Screen.width - total) * 0.5f + i * (size + gap);
            float y = Screen.height - size - gap * 1.5f;
            return new Rect(x, y, size, size);
        }

        /// <summary>true, если тап пришёлся на слот инвентаря (тогда игра не должна двигать игрока).</summary>
        public bool TryHandleTap(Vector2 screenPosition)
        {
            Vector2 gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            for (int i = 0; i < maxSlots; i++)
            {
                if (!SlotRect(i).Contains(gui)) continue;

                if (i < items.Count) selected = selected == i ? -1 : i;
                return true;
            }
            return false;
        }

        private void OnGUI()
        {
            // Терминал взлома занимает низ экрана, слоты легли бы поверх его кнопок.
            if (Event.current.type != EventType.Repaint || HackTerminal.IsOpen) return;

            for (int i = 0; i < maxSlots; i++)
            {
                Rect r = SlotRect(i);
                bool filled = i < items.Count;
                bool isSelected = i == selected;
                float radius = SlotSize * 0.18f;

                if (isSelected)
                    UiKit.PanelOutlined(r, new Color(0.2f, 0.22f, 0.3f, 0.97f), new Color(1f, 0.85f, 0.25f), SlotSize * 0.05f, radius);
                else if (filled)
                    UiKit.PanelOutlined(r, new Color(0.14f, 0.16f, 0.22f, 0.93f), new Color(1f, 1f, 1f, 0.18f), 2f, radius);
                else
                    UiKit.PanelOutlined(r, new Color(0.08f, 0.09f, 0.12f, 0.5f), new Color(1f, 1f, 1f, 0.08f), 2f, radius);

                if (!filled) continue;

                Texture2D icon = GetIcon(items[i]);
                if (icon != null)
                {
                    float pad = r.width * 0.12f;
                    Color previous = GUI.color;
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, r.width - 2f * pad, r.height - 2f * pad),
                        icon, ScaleMode.ScaleToFit, true);
                    GUI.color = previous;
                }
                else
                {
                    UiKit.Text(r, ItemInfo.DisplayName(items[i]), Mathf.RoundToInt(SlotSize * 0.2f), Color.white, TextAnchor.MiddleCenter, true, true);
                }
            }

            if (HasSelection)
            {
                int size = Mathf.RoundToInt(SlotSize * 0.22f);
                string hint = ItemInfo.UseHint(Selected);
                Vector2 m = UiKit.Measure(hint, size);
                float w = m.x + size * 1.4f;
                float h = size * 1.7f;
                var pill = new Rect((Screen.width - w) * 0.5f, Screen.height - SlotSize * 1.55f - h * 0.5f, w, h);
                UiKit.PanelOutlined(pill, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(1f, 0.85f, 0.25f, 0.6f), 2f, h * 0.45f);
                UiKit.Text(pill, hint, size, new Color(1f, 0.92f, 0.6f));
            }
        }
    }
}
