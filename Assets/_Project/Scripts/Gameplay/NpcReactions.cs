using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// How witnesses react to a fallen colleague: the nearest employees turn around, laugh or grab their heads,
    /// two of them comment. Guards are not distracted, so that stealth does not change, and the forklift does
    /// not stop. Added in GameManager.Awake.
    /// </summary>
    public class NpcReactions : MonoBehaviour
    {
        private const float Radius = 7.5f;
        private const float EyeHeight = 1.5f;
        private const float BossEyeHeight = 1f; // below the partitions (1.2): the boss does not see through walls
        private const float ReactSeconds = 2.6f;
        private const int MaxWitnesses = 5;
        private const int MaxSpeakers = 2;

        private static readonly string[] ColleagueFell =
        {
            "Are you okay?!", "Ha! Classic.", "That's going in the group chat.", "Watch your step!",
            "Third time this week!", "Should we call HR?"
        };

        private static readonly string[] BossFell =
        {
            "Don't laugh. Don't laugh.", "Did anyone film that?!", "Is the boss okay?!",
            "I saw nothing!", "Best day ever."
        };

        private static readonly string[] BossReacts =
        {
            "Get up! We have deadlines!", "Do I pay you to lie down?!", "Unbelievable!", "Who is responsible for this?!"
        };

        private static readonly NpcGesture[] Gestures = { NpcGesture.Laugh, NpcGesture.Facepalm, NpcGesture.HandsUp };

        private void OnEnable()
        {
            GameEvents.NpcSlipped += OnNpcSlipped;
        }

        private void OnDisable()
        {
            GameEvents.NpcSlipped -= OnNpcSlipped;
        }

        private void OnNpcSlipped(NpcController victim)
        {
            StartCoroutine(React(victim));
        }

        private static IEnumerator React(NpcController victim)
        {
            yield return new WaitForSeconds(0.4f); // the fall first, then the reaction
            if (victim == null) yield break;

            Vector3 point = victim.transform.position;
            bool bossFell = victim.Role == NpcRole.Boss;
            List<NpcController> witnesses = FindWitnesses(victim, point);

            int spoke = 0;
            for (int i = 0; i < witnesses.Count && i < MaxWitnesses; i++)
            {
                NpcController n = witnesses[i];
                if (n != null && n.ReactTo(point, PickGesture(n), ReactSeconds) && spoke < MaxSpeakers)
                {
                    spoke++;
                    n.Say(PickLine(n, bossFell), ReactSeconds);
                }
                yield return new WaitForSeconds(Random.Range(0.1f, 0.35f));
            }
        }

        private static List<NpcController> FindWitnesses(NpcController victim, Vector3 point)
        {
            var found = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
            {
                if (n == victim || n.Role == NpcRole.Guard || n.Role == NpcRole.Driver || !n.CanReact) continue;
                if (FlatSqr(n, point) > Radius * Radius) continue;
                Vector3 eye = Vector3.up * (n.Role == NpcRole.Boss ? BossEyeHeight : EyeHeight);
                if (Physics.Linecast(n.transform.position + eye, point + eye, ~0, QueryTriggerInteraction.Ignore)) continue;
                found.Add(n);
            }
            found.Sort((a, b) => FlatSqr(a, point).CompareTo(FlatSqr(b, point)));
            return found;
        }

        private static float FlatSqr(NpcController n, Vector3 point)
        {
            Vector3 d = n.transform.position - point;
            d.y = 0f;
            return d.sqrMagnitude;
        }

        private static NpcGesture PickGesture(NpcController n)
        {
            return n.Role == NpcRole.Boss ? NpcGesture.Facepalm : Gestures[Random.Range(0, Gestures.Length)];
        }

        private static string PickLine(NpcController n, bool bossFell)
        {
            string[] lines = n.Role == NpcRole.Boss ? BossReacts : bossFell ? BossFell : ColleagueFell;

            // At an event half of the lines are about the event itself.
            NewsTemplate ev = NewsDirector.Instance != null ? NewsDirector.Instance.GatheringTemplate : null;
            if (n.InEvent && ev != null && ev.prankLines.Length > 0 && Random.value < 0.5f) lines = ev.prankLines;

            return lines[Random.Range(0, lines.Length)];
        }
    }
}
