using System;
using UnityEngine;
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

        /// <summary>Пранк сработал (id из PrankIds). Нужен для списка пранков и прогресса.</summary>
        public static event Action<string> PrankPerformed;

        public static void RaisePrankPerformed(string prankId)
        {
            NewsDirector.NotePrank(prankId);
            PrankPerformed?.Invoke(prankId);
        }

        public static void RaisePrankScored(float stockDelta, string label)
        {
            label = Loc.T(label);

            // Множитель события (встреча, презентация...) применяется здесь, до того как цена акций изменится.
            if (NewsDirector.Instance != null) NewsDirector.Instance.Modify(ref stockDelta, ref label);
            PrankScored?.Invoke(stockDelta, label);
        }

        /// <summary>NPC упал из-за пранка. На это реагируют свидетели (NpcReactions).</summary>
        public static event Action<NpcController> NpcSlipped;

        public static void RaiseNpcSlipped(NpcController npc)
        {
            NpcSlipped?.Invoke(npc);
        }

        /// <summary>Тревога: кто-то закричал в указанной точке. Охрана бежит туда.</summary>
        public static event Action<Vector3> AlarmRaised;

        public static void RaiseAlarm(Vector3 position)
        {
            AlarmRaised?.Invoke(position);
        }

        public static void RaisePlayerSpotted(NpcController by)
        {
            PlayerSpotted?.Invoke(by);
        }
    }
}
