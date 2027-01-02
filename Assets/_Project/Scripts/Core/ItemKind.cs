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
        /// <summary>Name in the current language, in two lines for the inventory slot.</summary>
        public static string DisplayName(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BananaPeel: return Loc.T("Banana\npeel");
                case ItemKind.WetFloorSign: return Loc.T("Wet floor\nsign");
                case ItemKind.SaltShaker: return Loc.T("Salt");
                case ItemKind.BlankDrive: return Loc.T("Blank\ndrive");
                case ItemKind.FlashDrive: return Loc.T("Virus\ndrive");
                case ItemKind.MemeDrive: return Loc.T("Meme\ndrive");
                case ItemKind.Laxative: return Loc.T("Laxative");
                case ItemKind.Glue: return Loc.T("Super\nglue");
                case ItemKind.AirHorn: return Loc.T("Air horn");
                default: return kind.ToString();
            }
        }

        public static string Description(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BananaPeel: return Loc.T("A slippery trap for any walkway. The boss falls hardest.");
                case ItemKind.WetFloorSign: return Loc.T("Spills a puddle and catches up to two people.");
                case ItemKind.SaltShaker: return Loc.T("Spoils the coffee machine for the first person who drinks.");
                case ItemKind.BlankDrive: return Loc.T("Sit at an empty desk and copy the files. Stealing company data drops the stock.");
                case ItemKind.FlashDrive: return Loc.T("Build it at your home computer. Plug it into an empty office PC to hack it.");
                case ItemKind.MemeDrive: return Loc.T("Replaces the slides on the presentation laptop with memes.");
                case ItemKind.Laxative: return Loc.T("Turns a water break into a race for the restroom.");
                case ItemKind.Glue: return Loc.T("For the boss's chair. It leaves the office together with the boss.");
                case ItemKind.AirHorn: return Loc.T("Hides under any free seat and goes off when someone sits down.");
                default: return "";
            }
        }

        /// <summary>A hint on what to do with the selected item.</summary>
        public static string UseHint(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.SaltShaker: return Loc.T("Tap the coffee machine");
                case ItemKind.BlankDrive:
                case ItemKind.FlashDrive: return Loc.T("Tap an empty office computer");
                case ItemKind.MemeDrive: return Loc.T("Tap the laptop in the conference room");
                case ItemKind.Laxative: return Loc.T("Tap the water cooler");
                case ItemKind.Glue: return Loc.T("Tap the boss's chair");
                case ItemKind.AirHorn: return Loc.T("Tap a free chair or sofa");
                default: return Loc.T("Tap the floor to place it");
            }
        }
    }
}
