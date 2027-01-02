using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The anchors' teleprompter. A tap without an item during a broadcast: the player picks a text and the
    /// anchor reads it without thinking. "The boss will sing" brings the boss to the studio, "pizza" takes the
    /// staff to the lobby, "panic" lowers the stock the most.
    /// </summary>
    public class TeleprompterTarget : PrankTarget
    {
        private enum Script { BossSings, Pizza, Panic }

        private const float LineSeconds = 2.8f;
        private const float BossStays = 9f;
        private const float PizzaSeconds = 20f;

        private static readonly string[] Titles =
        {
            "And now our boss will sing!", "Free pizza in our lobby!", "Our company is out of money!"
        };

        private static readonly string[] Notes =
        {
            "The boss runs to the news desk and stays there for a while.",
            "Staff leave their desks and wait in the lobby.",
            "Nobody moves, but the stock takes the biggest hit."
        };

        private static readonly string[][] Lines =
        {
            new[] { "And now, live: our boss sings!", "A love song. For the shareholders.", "Is this... real?" },
            new[] { "Breaking: free pizza in our lobby!", "Yes, right now. Run.", "Wait, why am I still here?" },
            new[] { "This just in: we are out of money.", "We pay our staff in stickers.", "Who writes this stuff?!" }
        };

        private static readonly string[] PizzaLines = { "Pizza?!", "Save me a slice!", "Out of my way!" };

        [SerializeField] private float cooldown = 45f;

        private float nextUse;

        public override bool TryUse()
        {
            BroadcastStudio studio = BroadcastStudio.Instance;
            if (studio == null) return false;

            if (Time.time < nextUse)
            {
                PlayerController.Notify(Loc.F("They are checking the teleprompter: {0} s", Mathf.CeilToInt(nextUse - Time.time)));
                return false;
            }
            if (!CanRead(studio)) return false;

            HackTerminal.OpenChoice("TELEPROMPTER", "What should the anchor read?", Titles, Notes, OnChosen);
            return false;
        }

        private static bool CanRead(BroadcastStudio studio)
        {
            if (!studio.IsLive)
            {
                PlayerController.Notify("Nobody reads it now. Wait for ON AIR");
                return false;
            }
            if (studio.AnchorAtDesk() == null)
            {
                PlayerController.Notify("There is no anchor at the news desk");
                return false;
            }
            return true;
        }

        private void OnChosen(int choice)
        {
            BroadcastStudio studio = BroadcastStudio.Instance;
            if (choice < 0 || choice >= Titles.Length || studio == null) return;
            if (!CanRead(studio)) return; // the broadcast ended while the player was choosing

            nextUse = Time.time + cooldown;
            studio.HoldHeadlines(LineSeconds * 3f + 3f);
            StartCoroutine(Read(studio.AnchorAtDesk(), Lines[choice]));

            var script = (Script)choice;
            if (script == Script.BossSings) CallBoss(studio.Desk + new Vector3(0f, 0f, -1.9f));
            else if (script == Script.Pizza) SendForPizza();

            GameEvents.RaisePrankPerformed(PrankIds.Teleprompter);
            GameEvents.RaisePrankScored(script == Script.Panic ? -6f : -3f, "READ IT LIVE!");
        }

        private static IEnumerator Read(NpcController anchor, string[] lines)
        {
            foreach (string line in lines)
            {
                // The anchor may have been knocked down or called away: nobody is left to read.
                if (anchor == null || anchor.State != NpcState.Waiting) yield break;
                anchor.Say(line, LineSeconds);
                anchor.Gesture(line == lines[lines.Length - 1] ? NpcGesture.Facepalm : NpcGesture.Talk, LineSeconds - 0.3f);
                yield return new WaitForSeconds(LineSeconds);
            }
        }

        private static void CallBoss(Vector3 point)
        {
            foreach (NpcController n in NpcController.All)
            {
                if (n.Role != NpcRole.Boss) continue;
                n.CallTo(point, 1.6f, BossStays);
                n.Say("I do NOT sing! Cut! CUT!", 3f);
            }
        }

        private static void SendForPizza()
        {
            EventVenue lobby = EventVenue.Find(VenueKind.Lobby);
            if (lobby == null) return;

            // The anchors stay: they are on air.
            BroadcastStudio studio = BroadcastStudio.Instance;
            var hungry = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
            {
                if (n.Role != NpcRole.Worker && n.Role != NpcRole.Runner) continue;
                if (n.CanReact && !studio.IsAnchor(n)) hungry.Add(n);
            }

            List<Vector3> spots = lobby.Spots(hungry.Count);
            for (int i = 0; i < hungry.Count; i++)
                if (hungry[i].Summon(spots[i], lobby.transform.position, PizzaSeconds) && i < PizzaLines.Length)
                    hungry[i].Say(PizzaLines[i], 2.6f);
        }
    }
}
