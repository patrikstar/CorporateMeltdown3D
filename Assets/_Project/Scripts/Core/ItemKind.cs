namespace CorporateMeltdown.Core
{
    public enum ItemKind
    {
        BananaPeel,
        WetFloorSign,
        SaltShaker
    }

    public static class ItemInfo
    {
        public static string DisplayName(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BananaPeel: return "Banana\npeel";
                case ItemKind.WetFloorSign: return "Wet floor\nsign";
                case ItemKind.SaltShaker: return "Salt";
                default: return kind.ToString();
            }
        }

        /// <summary>Подсказка, что делать с выбранным предметом.</summary>
        public static string UseHint(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.SaltShaker: return "Tap the coffee machine";
                default: return "Tap the floor to place it";
            }
        }
    }
}
