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

        [SerializeField] private int maxSlots = 4;

        private readonly List<ItemKind> items = new List<ItemKind>();
        private int selected = -1;
        private GUIStyle style;

        public bool HasSelection => selected >= 0 && selected < items.Count;
        public ItemKind Selected => items[selected];

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            style.fontSize = Mathf.RoundToInt(SlotSize * 0.2f);

            Color previous = GUI.color;

            for (int i = 0; i < maxSlots; i++)
            {
                Rect r = SlotRect(i);
                bool filled = i < items.Count;
                bool isSelected = i == selected;

                if (isSelected)
                {
                    GUI.color = new Color(1f, 0.85f, 0.2f);
                    float b = SlotSize * 0.06f;
                    GUI.DrawTexture(new Rect(r.x - b, r.y - b, r.width + 2f * b, r.height + 2f * b), Texture2D.whiteTexture);
                }

                GUI.color = filled ? new Color(0.15f, 0.17f, 0.22f, 0.95f) : new Color(0.1f, 0.1f, 0.12f, 0.6f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);

                if (filled)
                {
                    GUI.color = Color.white;
                    GUI.Label(r, ItemInfo.DisplayName(items[i]), style);
                }
            }

            if (HasSelection)
            {
                GUI.color = Color.white;
                style.fontSize = Mathf.RoundToInt(SlotSize * 0.22f);
                GUI.Label(new Rect(0f, Screen.height - SlotSize * 1.9f, Screen.width, SlotSize * 0.4f),
                    "Tap the floor to place it", style);
            }

            GUI.color = previous;
        }
    }
}
