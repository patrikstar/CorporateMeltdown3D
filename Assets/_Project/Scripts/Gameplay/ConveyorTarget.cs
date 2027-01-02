using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The warehouse conveyor and its console. Usually parcels ride calmly along the belt. A tap on the console
    /// without an item: the belt speeds up, parcels fly off, people nearby panic, and the boss goes to the
    /// console. Then the belt stands still until the cooldown ends and starts again.
    /// </summary>
    public class ConveyorTarget : PrankTarget
    {
        private static readonly Color RunningColor = new Color(0.25f, 0.85f, 0.35f);
        private static readonly Color OverdriveColor = new Color(0.95f, 0.15f, 0.12f);
        private static readonly Color JammedColor = new Color(1f, 0.7f, 0.15f);

        private static readonly string[] Shouts =
        {
            "It's raining parcels!",
            "Hit the red button!",
            "That one said FRAGILE!",
            "I'm not paid enough for this!",
            "Duck!"
        };

        [SerializeField] private Transform[] parcels = new Transform[0];
        [SerializeField] private Vector3 beltStart;
        [SerializeField] private Vector3 beltEnd;
        [SerializeField] private Vector3 bossPoint;
        [SerializeField] private Renderer indicator;
        [SerializeField] private float beltSpeed = 0.8f;
        [SerializeField] private float overdriveFactor = 6f;
        [SerializeField] private float overdriveSeconds = 6f;
        [SerializeField] private float cooldown = 35f;
        [SerializeField] private float panicRadius = 11f;
        [SerializeField] private float stockDelta = -4f;

        private const float FlightSeconds = 0.8f;

        private float[] along;      // parcel path along the belt in metres
        private float[] launchedAt; // time since take-off, negative: the parcel is on the belt
        private Vector3[] flightFrom, flightTo;
        private float usedAt = -1000f;
        private float nextLaunch;
        private int launchCounter;
        private Color shownColor;

        public void Configure(Transform[] beltParcels, Vector3 start, Vector3 end, Vector3 bossStandsAt, Renderer indicatorRenderer)
        {
            parcels = beltParcels;
            beltStart = start;
            beltEnd = end;
            bossPoint = bossStandsAt;
            indicator = indicatorRenderer;
        }

        private float Length => Vector3.Distance(beltStart, beltEnd);

        private void Start()
        {
            int n = parcels.Length;
            along = new float[n];
            launchedAt = new float[n];
            flightFrom = new Vector3[n];
            flightTo = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                along[i] = Length * i / n;
                launchedAt[i] = -1f;
            }
        }

        public override bool TryUse()
        {
            if (Time.time < usedAt + cooldown)
            {
                PlayerController.Notify("The conveyor is still jammed");
                return false;
            }
            usedAt = Time.time;
            nextLaunch = Time.time + 0.3f;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;

                if (npc.Role == NpcRole.Boss)
                {
                    npc.CallTo(bossPoint);
                    npc.Say("Who touched my conveyor?!", 3f);
                    continue;
                }

                Vector3 d = npc.transform.position - (beltStart + beltEnd) * 0.5f;
                d.y = 0f;
                if (d.magnitude > panicRadius) continue;
                npc.Say(Shouts[Random.Range(0, Shouts.Length)], 2.8f);
                if (npc.Role != NpcRole.Driver) npc.Gesture(NpcGesture.HandsUp, 2.4f);
            }

            GameEvents.RaisePrankPerformed(PrankIds.Conveyor);
            GameEvents.RaisePrankScored(stockDelta, "CONVEYOR CHAOS!");
            return true;
        }

        private void Update()
        {
            float since = Time.time - usedAt;
            bool overdrive = since < overdriveSeconds;
            bool jammed = !overdrive && since < cooldown;

            ShowColor(overdrive ? OverdriveColor : jammed ? JammedColor : RunningColor);

            if (overdrive && Time.time >= nextLaunch)
            {
                nextLaunch = Time.time + 0.45f;
                LaunchOne();
            }

            float step = jammed ? 0f : beltSpeed * (overdrive ? overdriveFactor : 1f) * Time.deltaTime;
            float length = Length;

            for (int i = 0; i < parcels.Length; i++)
            {
                if (launchedAt[i] >= 0f)
                {
                    if (overdrive || jammed)
                    {
                        Fly(i);
                        continue;
                    }

                    // The belt works again: the parcel comes out of the housing at its start.
                    launchedAt[i] = -1f;
                    along[i] = length * i / parcels.Length;
                    parcels[i].rotation = Quaternion.identity;
                }

                along[i] = Mathf.Repeat(along[i] + step, length);
                parcels[i].position = Vector3.Lerp(beltStart, beltEnd, along[i] / length) + Vector3.up * (parcels[i].lossyScale.y * 0.5f);
            }
        }

        /// <summary>Throws off the parcel that is closest to the middle of the belt now.</summary>
        private void LaunchOne()
        {
            int best = -1;
            float bestDistance = Length * 0.4f; // at the ends of the belt the parcel is inside a housing
            for (int i = 0; i < parcels.Length; i++)
            {
                if (launchedAt[i] >= 0f) continue;
                float d = Mathf.Abs(along[i] - Length * 0.5f);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = i;
            }
            if (best < 0) return;

            launchCounter++;
            Vector3 dir = (beltEnd - beltStart).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (launchCounter % 2 == 0 ? 1f : -1f);

            launchedAt[best] = Time.time;
            flightFrom[best] = parcels[best].position;
            Vector3 to = flightFrom[best] + side * Random.Range(1.2f, 1.9f) + dir * Random.Range(-0.3f, 1.2f);
            to.y = parcels[best].lossyScale.y * 0.5f;
            flightTo[best] = to;
        }

        private void Fly(int i)
        {
            float k = Mathf.Clamp01((Time.time - launchedAt[i]) / FlightSeconds);
            parcels[i].position = Vector3.Lerp(flightFrom[i], flightTo[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.1f);
            parcels[i].rotation = Quaternion.Euler(k * 360f, k * (90f + i * 40f), 0f);
        }

        private void ShowColor(Color c)
        {
            if (indicator == null || shownColor == c) return;
            shownColor = c;
            indicator.material.color = c;
        }
    }
}
