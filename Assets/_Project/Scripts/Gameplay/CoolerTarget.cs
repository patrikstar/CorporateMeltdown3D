using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A cooler with laxative. The nearest employees come to drink and run to the toilet a couple of seconds
    /// later: the first ones take the stalls, the rest queue at the doors. Their desks are left empty.
    /// </summary>
    public class CoolerTarget : PrankTarget
    {
        private const int MaxDrinkers = 6;
        private const int StallsTaken = 3;
        private const float DrinkSeconds = 4f;
        private const float GiveUpSeconds = 30f;
        private const float RestroomSeconds = 16f;

        private static readonly string[] DrinkLines = { "Lemon-flavored? Nice.", "Hydration time.", "Tastes... different." };
        private static readonly string[] RunLines = { "Oh no. Oh no no no.", "MOVE! MOVE!", "Out of my way!", "It was the water!" };
        private static readonly string[] QueueLines = { "Hurry up in there!", "I can't wait any longer!", "Is there another restroom?!" };

        [SerializeField] private Vector3 drinkSpot;
        [SerializeField] private Vector3 queueStart;
        [SerializeField] private float cooldown = 60f;

        private float nextUse;

        public override bool NeedsItem => true;
        public override ItemKind RequiredItem => ItemKind.Laxative;

        /// <summary>
        /// firstDrinkSpot: where the first one stands at the cooler, the others are to the left.
        /// firstQueueSpot: start of the toilet queue, it goes to the right.
        /// </summary>
        public void Configure(Vector3 firstDrinkSpot, Vector3 firstQueueSpot)
        {
            drinkSpot = firstDrinkSpot;
            queueStart = firstQueueSpot;
        }

        public override bool TryUse()
        {
            if (Time.time < nextUse)
            {
                PlayerController.Notify("The cooler is empty for now");
                return false;
            }

            var thirsty = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
                if ((n.Role == NpcRole.Worker || n.Role == NpcRole.Runner) && n.CanReact) thirsty.Add(n);
            if (thirsty.Count == 0)
            {
                PlayerController.Notify("Nobody is free for a water break");
                return false;
            }

            nextUse = Time.time + cooldown;
            thirsty.Sort((a, b) => Flat(a).CompareTo(Flat(b)));

            var stalls = new List<Vector3>();
            foreach (RoutinePoint p in RoutinePoint.All)
                if (p.Kind == RoutineKind.Restroom) stalls.Insert(Random.Range(0, stalls.Count + 1), p.transform.position);

            for (int i = 0; i < thirsty.Count && i < MaxDrinkers; i++)
            {
                bool inQueue = i >= StallsTaken || i >= stalls.Count;
                Vector3 goal = inQueue ? queueStart + Vector3.right * (0.9f * (i - Mathf.Min(StallsTaken, stalls.Count))) : stalls[i];
                StartCoroutine(DrinkAndRun(thirsty[i], drinkSpot + Vector3.left * (0.85f * i), goal, inQueue, i));
            }
            return true;
        }

        private IEnumerator DrinkAndRun(NpcController npc, Vector3 spot, Vector3 goal, bool inQueue, int index)
        {
            if (!npc.Summon(spot, transform.position, DrinkSeconds + 3f)) yield break;

            float giveUp = Time.time + GiveUpSeconds;
            while (npc != null && !npc.IsInCrowd)
            {
                if (!npc.IsBusy || Time.time > giveUp) yield break; // fell or was distracted
                yield return null;
            }
            if (npc == null) yield break;

            npc.Say(DrinkLines[index % DrinkLines.Length], 2.2f);
            npc.Gesture(NpcGesture.Drink, DrinkSeconds - 1f);
            yield return new WaitForSeconds(DrinkSeconds + index * 0.4f);
            if (npc == null || !npc.IsInCrowd || !npc.Rush(goal, goal + Vector3.back, RestroomSeconds, 2.1f)) yield break;

            npc.Say(RunLines[index % RunLines.Length], 2.6f);
            GameEvents.RaisePrankPerformed(PrankIds.Laxative);
            GameEvents.RaisePrankScored(-1f, "BATHROOM EMERGENCY!");

            if (!inQueue) yield break;
            while (npc != null && npc.IsBusy && !npc.IsInCrowd) yield return null;
            if (npc != null && npc.IsInCrowd) npc.Say(QueueLines[index % QueueLines.Length], 3f);
        }

        private float Flat(NpcController n)
        {
            Vector3 d = n.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
