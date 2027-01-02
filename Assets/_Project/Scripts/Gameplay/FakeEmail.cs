using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// An email in the boss's name. The player sits down at a free computer with nothing in hand and picks what
    /// to send: everyone to the lobby, cake in the kitchen, or everyone goes home. The staff leave and the room
    /// becomes empty. Guards and the driver do not read mail. Added in GameManager.Awake.
    /// </summary>
    public class FakeEmail : MonoBehaviour
    {
        private enum Letter { Lobby, Cake, Home }

        private const float Cooldown = 60f;
        private const float StaySeconds = 22f;   // how long they wait in place
        private const float AwaySeconds = 45f;   // when those who went home come back
        private const float BossReplyDelay = 9f;

        private static readonly string[] LobbyLines =
        {
            "All hands? Now?!", "Is it about the layoffs?", "This better be good.", "Two minutes' notice, classic."
        };

        private static readonly string[] CakeLines =
        {
            "Did someone say cake?", "Out of my way!", "Finally, a useful email.", "I call the corner piece!"
        };

        private static readonly string[] WaitingLines =
        {
            "So... where is the boss?", "Was this a prank?", "I had a deadline, you know.", "Anyone got the agenda?"
        };

        private static readonly string[] NoCakeLines =
        {
            "Where is the cake?", "The cake is a lie!", "I skipped lunch for this.", "Not even a cookie?"
        };

        public static FakeEmail Instance { get; private set; }

        private readonly List<Letter> offered = new List<Letter>();
        private float nextUse;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Whether an email can be written now. If not, the player sees the reason.</summary>
        public bool CanCompose()
        {
            if (IsNight)
            {
                PlayerController.Notify("Nobody is at work to read an email");
                return false;
            }
            if (Time.time < nextUse)
            {
                PlayerController.Notify(Loc.F("Too soon for another email: {0} s", Mathf.CeilToInt(nextUse - Time.time)));
                return false;
            }
            return true;
        }

        public void Compose()
        {
            offered.Clear();
            var titles = new List<string>();
            var notes = new List<string>();

            if (EventVenue.Find(VenueKind.Lobby) != null)
            {
                offered.Add(Letter.Lobby);
                titles.Add("Everyone to the lobby!");
                notes.Add("Staff leave their rooms and wait in the lobby.");
            }
            if (EventVenue.Find(VenueKind.Kitchen) != null)
            {
                offered.Add(Letter.Cake);
                titles.Add("Free cake in the kitchen");
                notes.Add("Staff and the front desk rush to the kitchen.");
            }
            offered.Add(Letter.Home);
            titles.Add("Go home early today");
            notes.Add("Staff walk out for a while. The biggest stock drop.");

            HackTerminal.OpenChoice("BOSS'S MAILBOX", "What does the boss write today?", titles.ToArray(), notes.ToArray(), OnChosen);
        }

        private void OnChosen(int choice)
        {
            if (choice < 0 || choice >= offered.Count || IsNight) return;
            nextUse = Time.time + Cooldown;

            Letter letter = offered[choice];
            switch (letter)
            {
                case Letter.Lobby:
                    Post("\"Everyone to the lobby. Now. No questions.\"");
                    Gather(VenueKind.Lobby, false, LobbyLines, WaitingLines);
                    Score(-2f, "FAKE MEETING!");
                    break;
                case Letter.Cake:
                    Post("\"Free cake in the kitchen. First come, first served.\"");
                    Gather(VenueKind.Kitchen, true, CakeLines, NoCakeLines);
                    Score(-2f, "NO CAKE!");
                    break;
                default:
                    Post("\"Great work, everyone. Go home early today!\"");
                    SendHome();
                    Score(-4f, "EVERYONE WENT HOME!");
                    break;
            }
            StartCoroutine(BossFindsOut(letter));
        }

        private static bool IsNight => GameClock.Instance != null && GameClock.Instance.IsNight;

        private static void Post(string text)
        {
            if (NewsDirector.Instance != null)
                NewsDirector.Instance.Post(Loc.F("New email from the boss: {0}", Loc.T(text)), new Color(0.65f, 0.95f, 1f), true);
        }

        private static void Score(float delta, string label)
        {
            GameEvents.RaisePrankPerformed(PrankIds.BossEmail);
            GameEvents.RaisePrankScored(delta, label);
        }

        private static List<NpcController> Readers(bool withSecretary)
        {
            var list = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
            {
                bool staff = n.Role == NpcRole.Worker || n.Role == NpcRole.Runner || (withSecretary && n.Role == NpcRole.Secretary);
                if (staff && n.CanReact) list.Add(n);
            }
            return list;
        }

        private void Gather(VenueKind kind, bool withSecretary, string[] leaveLines, string[] waitLines)
        {
            EventVenue venue = EventVenue.Find(kind);
            if (venue == null) return;

            List<NpcController> readers = Readers(withSecretary);
            List<Vector3> spots = venue.Spots(readers.Count);
            Vector3 center = venue.transform.position;
            var crowd = new List<NpcController>();
            for (int i = 0; i < readers.Count; i++)
                if (readers[i].Summon(spots[i], center, StaySeconds)) crowd.Add(readers[i]);

            SayRandom(crowd, leaveLines, 3);
            StartCoroutine(Grumble(crowd, waitLines));
        }

        /// <summary>Those who came stand and wonder why they were called.</summary>
        private static IEnumerator Grumble(List<NpcController> crowd, string[] lines)
        {
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(6f);
                var waiting = new List<NpcController>();
                foreach (NpcController n in crowd)
                    if (n != null && n.IsInCrowd) waiting.Add(n);
                SayRandom(waiting, lines, 1);
            }
        }

        private static void SayRandom(List<NpcController> from, string[] lines, int count)
        {
            var left = new List<NpcController>(from);
            int first = Random.Range(0, lines.Length);
            for (int i = 0; i < count && left.Count > 0; i++)
            {
                int k = Random.Range(0, left.Count);
                left[k].Say(lines[(first + i) % lines.Length], 2.6f);
                left[k].Gesture(NpcGesture.Talk, 2.2f);
                left.RemoveAt(k);
            }
        }

        private void SendHome()
        {
            Vector3 exit = GameManager.Instance != null ? GameManager.Instance.ExitPosition : Vector3.zero;
            foreach (NpcController n in Readers(true)) StartCoroutine(LeaveEarly(n, exit, Random.Range(0f, 3f)));
        }

        private static IEnumerator LeaveEarly(NpcController n, Vector3 exit, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (n == null || !n.CanReact) yield break;
            n.GoHome(exit);

            // They realised the email was fake. If it is night already, they come back in the morning with
            // everyone else.
            yield return new WaitForSeconds(AwaySeconds + delay);
            if (n == null || IsNight) yield break;
            n.ComeBack();
            if (Random.value < 0.3f) n.Say("So nobody told us to go home?!", 2.6f);
        }

        private static IEnumerator BossFindsOut(Letter letter)
        {
            yield return new WaitForSeconds(BossReplyDelay);
            foreach (NpcController n in NpcController.All)
            {
                if (n.Role != NpcRole.Boss) continue;
                n.ReactTo(n.transform.position + n.transform.forward, NpcGesture.Facepalm, 3f);
                n.Say(letter == Letter.Home ? "WHERE IS EVERYBODY?!" : "I never sent that email!", 3f);
                yield break;
            }
        }
    }
}
