using System;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Простая шина событий: системы не знают друг о друге напрямую.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<NpcController> PlayerSpotted;

        /// <summary>Пранк сработал: изменение цены акций и подпись.</summary>
        public static event Action<float, string> PrankScored;

        public static void RaisePrankScored(float stockDelta, string label)
        {
            PrankScored?.Invoke(stockDelta, label);
        }

        public static void RaisePlayerSpotted(NpcController by)
        {
            PlayerSpotted?.Invoke(by);
        }
    }
}
