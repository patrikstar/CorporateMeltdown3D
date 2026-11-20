using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Идентификаторы пранков. Совпадают с ключами в Progress и в каталоге.</summary>
    public static class PrankIds
    {
        public const string Banana = "banana";
        public const string WetFloor = "wet";
        public const string SaltCoffee = "salt";
        public const string ServerCable = "cable";
        public const string FireAlarm = "alarm";
    }

    public class PrankInfo
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Hint;

        public PrankInfo(string id, string title, string hint)
        {
            Id = id;
            Title = title;
            Hint = hint;
        }
    }

    /// <summary>Список пранков для каждого уровня (ключ: имя сцены) с подсказками, как их выполнить.</summary>
    public static class PrankCatalog
    {
        private static readonly PrankInfo[] Training =
        {
            new PrankInfo(PrankIds.Banana, "Banana Peel",
                "Pick up the banana from the desk, select it in the inventory and tap the floor on the long rug where the boss walks. When he steps on it, he falls.")
        };

        private static readonly PrankInfo[] Office =
        {
            new PrankInfo(PrankIds.Banana, "Banana Peel",
                "Take the banana from the kitchen counter, select it in the inventory and tap the floor on the boss's route. The boss slipping drops the stock the most."),
            new PrankInfo(PrankIds.WetFloor, "Wet Floor",
                "Take the Wet Floor sign in the storage room next to the trolley, select it and place it on a walkway. It catches two victims."),
            new PrankInfo(PrankIds.SaltCoffee, "Salty Coffee",
                "Grab the salt shaker from the kitchen table, select it and tap the coffee machine. The first person who stops for coffee spits it out and falls."),
            new PrankInfo(PrankIds.ServerCable, "Server Cable",
                "With no item selected, tap the server rack in the annex (bottom right). Workers panic and the boss goes to check what happened."),
            new PrankInfo(PrankIds.FireAlarm, "Fire Alarm",
                "With no item selected, tap the red button on the right wall. Everyone runs to the exit, but security comes to the button, so flee!")
        };

        public static PrankInfo[] ForScene(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.Tutorial: return Training;
                case SceneNames.Office: return Office;
                default: return new PrankInfo[0];
            }
        }
    }
}
