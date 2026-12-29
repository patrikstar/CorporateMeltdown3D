namespace CorporateMeltdown.Core
{
    public enum ItemKind
    {
        BananaPeel,
        WetFloorSign,
        SaltShaker,
        BlankDrive,
        FlashDrive,
        MemeDrive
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
                case ItemKind.BlankDrive: return "Blank\ndrive";
                case ItemKind.FlashDrive: return "Virus\ndrive";
                case ItemKind.MemeDrive: return "Meme\ndrive";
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
                case ItemKind.BlankDrive: return "Sit at an empty desk and copy the files. Stealing company data drops the stock.";
                case ItemKind.FlashDrive: return "Build it at your home computer. Plug it into an empty office PC to hack it.";
                case ItemKind.MemeDrive: return "Replaces the slides on the presentation laptop with memes.";
                default: return "";
            }
        }

        /// <summary>Подсказка, что делать с выбранным предметом.</summary>
        public static string UseHint(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.SaltShaker: return "Tap the coffee machine";
                case ItemKind.BlankDrive:
                case ItemKind.FlashDrive: return "Tap an empty office computer";
                case ItemKind.MemeDrive: return "Tap the laptop in the conference room";
                default: return "Tap the floor to place it";
            }
        }
    }
}
