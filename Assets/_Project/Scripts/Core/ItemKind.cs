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

        public static string Description(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BananaPeel: return "A slippery trap for any walkway. The boss falls hardest.";
                case ItemKind.WetFloorSign: return "Spills a puddle and catches up to two people.";
                case ItemKind.SaltShaker: return "Spoils the coffee machine for the first person who drinks.";
                default: return "";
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
