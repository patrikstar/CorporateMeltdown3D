using System;
using UnityEngine;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    /// <summary>A simple event bus, so that systems do not know about each other directly.</summary>
    public static class GameEvents
    {
        public static event Action<NpcController> PlayerSpotted;

        /// <summary>A prank worked: change of the stock price and the caption.</summary>
        public static event Action<float, string> PrankScored;

        /// <summary>A prank worked (id from PrankIds). Used by the prank list and the progress.</summary>
        public static event Action<string> PrankPerformed;

        public static void RaisePrankPerformed(string prankId)
        {
            NewsDirector.NotePrank(prankId);
            PrankPerformed?.Invoke(prankId);
        }

        public static void RaisePrankScored(float stockDelta, string label)
        {
            label = Loc.T(label);

            // The event multiplier (meeting, presentation...) is applied here, before the stock price changes.
            if (NewsDirector.Instance != null) NewsDirector.Instance.Modify(ref stockDelta, ref label);
            PrankScored?.Invoke(stockDelta, label);
        }

        /// <summary>An NPC fell because of a prank. Witnesses react to this (NpcReactions).</summary>
        public static event Action<NpcController> NpcSlipped;

        public static void RaiseNpcSlipped(NpcController npc)
        {
            NpcSlipped?.Invoke(npc);
        }

        /// <summary>Alarm: someone screamed at this point. Guards run there.</summary>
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
