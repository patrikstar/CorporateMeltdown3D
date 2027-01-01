using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    /// <summary>Идентификаторы пранков. Совпадают с id в ассетах PrankDefinition.</summary>
    public static class PrankIds
    {
        public const string Banana = "banana";
        public const string WetFloor = "wet";
        public const string SaltCoffee = "salt";
        public const string ServerCable = "cable";
        public const string FireAlarm = "alarm";
        public const string Hack = "hack";
        public const string Copy = "copy";
        public const string FallingBoxes = "boxes";
        public const string Conveyor = "conveyor";
        public const string SlideSwap = "slides";
        public const string BossEmail = "email";
        public const string Printer = "printer";
        public const string Laxative = "laxative";
        public const string Glue = "glue";
        public const string AirHorn = "horn";
        public const string Announcement = "speaker";
        public const string LabelSwap = "labels";
        public const string Teleprompter = "prompter";
        public const string WindMachine = "wind";
        public const string StudioLights = "lights";
        public const string Tug = "tug";
        public const string Carts = "carts";
        public const string Luggage = "luggage";
        public const string GateSwap = "gates";
        public const string Forklift = "forklift";
        public const string Cargo = "cargo";
    }

    /// <summary>
    /// Слушает GameEvents.PrankPerformed и сохраняет прогресс. Пранки сами ничего не знают о сохранениях:
    /// они только сообщают, что сработали.
    /// </summary>
    public static class PrankTracker
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            GameEvents.PrankPerformed -= Progress.SetPrankDone;
            GameEvents.PrankPerformed += Progress.SetPrankDone;
        }
    }
}
