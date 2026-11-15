namespace CorporateMeltdown.Core
{
    public enum ItemKind
    {
        BananaPeel
    }

    public static class ItemInfo
    {
        public static string DisplayName(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.BananaPeel: return "Banana\npeel";
                default: return kind.ToString();
            }
        }
    }
}
