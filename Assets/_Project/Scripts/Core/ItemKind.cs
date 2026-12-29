namespace CorporateMeltdown.Core
{
    public enum ItemKind
    {
        BananaPeel,
        WetFloorSign,
        SaltShaker,
        BlankDrive,
        FlashDrive,
        MemeDrive,
        Laxative,
        Glue,
        AirHorn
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
                case ItemKind.Laxative: return "Laxative";
                case ItemKind.Glue: return "Super\nglue";
                case ItemKind.AirHorn: return "Air horn";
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
                case ItemKind.Laxative: return "Turns a water break into a race for the restroom.";
                case ItemKind.Glue: return "For the boss's chair. It leaves the office together with the boss.";
                case ItemKind.AirHorn: return "Hides under any free seat and goes off when someone sits down.";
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
                case ItemKind.Laxative: return "Tap the water cooler";
                case ItemKind.Glue: return "Tap the boss's chair";
                case ItemKind.AirHorn: return "Tap a free chair or sofa";
                default: return "Tap the floor to place it";
            }
        }
    }
}
