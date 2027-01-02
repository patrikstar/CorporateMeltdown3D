using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A pile of suitcases. The tug or a cart at speed breaks it: suitcases fly in the direction of the hit and
    /// knock down people nearby. Some time later the pile is put together again.
    /// </summary>
    public class LuggagePile : MonoBehaviour
    {
        private const float SmashSpeed = 3f;
        private const float FlightSeconds = 0.9f;
        private const float StunSeconds = 3.5f;
        private const float RebuildClearance = 3.5f;

        private static readonly string[] OwnerLines =
        {
            "My bag was in there!", "That one is fragile!", "Is that MY underwear?!", "I want to speak to a manager!"
        };

        [SerializeField] private Transform[] bags = new Transform[0];
        [SerializeField] private Collider solid;
        [SerializeField] private float hitRadius = 2.6f;
        [SerializeField] private float rebuildSeconds = 40f;
        [SerializeField] private float stockDelta = -3f;
        [SerializeField] private float damageShare = 0.5f;

        private Vector3[] home, from, to;
        private Quaternion[] homeTurn;
        private float smashedAt = -1f;
        private bool landed;
        private Vector3 landing;

        public bool IsScattered => smashedAt >= 0f;

        public void Configure(Transform[] suitcases, Collider body)
        {
            bags = suitcases;
            solid = body;
        }

        private void Awake()
        {
            int n = bags.Length;
            home = new Vector3[n];
            from = new Vector3[n];
            to = new Vector3[n];
            homeTurn = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                home[i] = bags[i].position;
                homeTurn[i] = bags[i].rotation;
            }
        }

        /// <summary>A hit. true if the pile broke apart and the way is clear; at low speed it holds.</summary>
        public bool Hit(Vector3 velocity)
        {
            velocity.y = 0f;
            if (IsScattered) return true;
            if (velocity.magnitude < SmashSpeed) return false;

            smashedAt = Time.time;
            landed = false;
            solid.enabled = false;

            Vector3 dir = velocity.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            landing = transform.position + dir * 1.6f;
            for (int i = 0; i < bags.Length; i++)
            {
                from[i] = bags[i].position;
                Vector3 p = transform.position + dir * Random.Range(0.4f, 3.4f) + side * Random.Range(-1.9f, 1.9f);

                // A suitcase does not fly past a wall: it lands in front of it.
                Vector3 start = transform.position + Vector3.up * 0.4f;
                Vector3 d = p + Vector3.up * 0.4f - start;
                if (Physics.Raycast(start, d.normalized, out RaycastHit wall, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    p = transform.position + d.normalized * Mathf.Max(0f, wall.distance - 0.4f);
                p.y = bags[i].lossyScale.z * 0.5f + 0.02f;
                to[i] = p;
            }
            return true;
        }

        private void Update()
        {
            if (!IsScattered) return;
            float t = Time.time - smashedAt;

            if (t < FlightSeconds || !landed)
            {
                float k = Mathf.Clamp01(t / FlightSeconds);
                for (int i = 0; i < bags.Length; i++)
                {
                    bags[i].position = Vector3.Lerp(from[i], to[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (0.9f + 0.25f * (i % 4)));
                    bags[i].rotation = Quaternion.Slerp(homeTurn[i], Quaternion.Euler(90f, i * 53f, 0f), k) * Quaternion.Euler(0f, 0f, (1f - k) * k * 500f);
                }
                if (!landed && t >= FlightSeconds * 0.6f && IsPlaying) Land();
                if (t >= FlightSeconds && !IsPlaying) landed = true;
                return;
            }

            if (t >= rebuildSeconds && IsClear()) Rebuild();
        }

        private static bool IsPlaying => GameManager.Instance == null || GameManager.Instance.IsPlaying;

        private void Land()
        {
            landed = true;
            float delta = stockDelta;
            int victims = 0;
            int speakers = 0;
            foreach (NpcController npc in new List<NpcController>(NpcController.All))
            {
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;
                float d = Flat(npc.transform.position, landing);
                if (d <= hitRadius)
                {
                    npc.Slip(StunSeconds);
                    if (npc.State != NpcState.Stunned) continue;
                    delta += npc.SlipStockDelta * damageShare;
                    victims++;
                }
                else if (d <= hitRadius * 3f && speakers < 2 && npc.CanReact && npc.Role != NpcRole.Guard)
                {
                    npc.Say(OwnerLines[Random.Range(0, OwnerLines.Length)], 2.8f);
                    npc.Gesture(NpcGesture.HandsUp, 2.4f);
                    speakers++;
                }
            }

            GameEvents.RaisePrankPerformed(PrankIds.Luggage);
            Crash.Noise(transform.position);
            GameEvents.RaisePrankScored(delta, victims > 0 ? "BAG STRIKE!" : "LUGGAGE EVERYWHERE!");
        }

        /// <summary>Nobody is near who would get stuck in the new pile.</summary>
        private bool IsClear()
        {
            foreach (Collider c in Physics.OverlapSphere(transform.position, RebuildClearance, ~0, QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<DriveableVehicle>() != null || c.GetComponentInParent<BaggageCart>() != null) return false;

            PlayerController player = PlayerController.Instance;
            return player == null || Flat(player.transform.position, transform.position) > RebuildClearance;
        }

        private void Rebuild()
        {
            smashedAt = -1f;
            solid.enabled = true;
            for (int i = 0; i < bags.Length; i++) bags[i].SetPositionAndRotation(home[i], homeTurn[i]);
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }
    }
}
