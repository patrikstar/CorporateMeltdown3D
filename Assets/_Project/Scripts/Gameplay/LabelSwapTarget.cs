using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The label table in the warehouse. The player swaps the labels, and the forklift takes its cargo to the
    /// top corridor and dumps it there. Whoever is near falls at once, two more can trip over the pile. Then
    /// the boxes are cleaned up.
    /// </summary>
    public class LabelSwapTarget : PrankTarget
    {
        private enum Phase { Ready, Driving, Dumped }

        private const float SwapSeconds = 3f;
        private const float ThrowSeconds = 0.6f;
        private const float StopShort = 2.2f; // the forklift stops to the right of the place where it dumps the cargo
        private const float StunSeconds = 3.5f;
        private const int MaxTrips = 2;

        [SerializeField] private Transform[] boxes = new Transform[0];
        [SerializeField] private Vector3 dumpPoint;
        [SerializeField] private float pileRadius = 1.3f;
        [SerializeField] private float pileSeconds = 25f;
        [SerializeField] private float stockDelta = -3f;

        private readonly HashSet<NpcController> victims = new HashSet<NpcController>();
        private Phase phase;
        private bool busy;
        private float nextOrder;
        private float dumpedAt;
        private bool landed;
        private int trips;
        private Vector3 throwFrom;

        public void Configure(Transform[] cargo, Vector3 wrongAddress)
        {
            boxes = cargo;
            dumpPoint = wrongAddress;
        }

        public override bool TryUse()
        {
            if (busy) return false;
            if (phase != Phase.Ready)
            {
                PlayerController.Notify("The labels are already mixed up");
                return false;
            }

            busy = true;
            HackTerminal.OpenProgress("SWAPPING LABELS", SwapSeconds, OnSwapped, "LABELS SWAPPED");
            return false;
        }

        private void OnSwapped(int result)
        {
            busy = false;
            if (result < 0) return;
            phase = Phase.Driving;
            nextOrder = 0f;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (phase == Phase.Driving) UpdateDriving();
            else if (phase == Phase.Dumped) UpdatePile();
        }

        private void UpdateDriving()
        {
            foreach (NpcController n in NpcController.All)
            {
                if (n.Role != NpcRole.Driver) continue;
                if (n.IsInCrowd)
                {
                    Dump(n);
                    return;
                }

                // If the driver was knocked down on the way, they get the same address again.
                if (!n.IsBusy && Time.time >= nextOrder)
                {
                    nextOrder = Time.time + 1f;
                    if (n.Summon(dumpPoint + Vector3.right * StopShort, dumpPoint, 3f)) n.Say("Top corridor? If you say so...", 2.6f);
                }
                return;
            }
        }

        private void Dump(NpcController driver)
        {
            phase = Phase.Dumped;
            dumpedAt = Time.time;
            landed = false;
            trips = 0;
            victims.Clear();
            victims.Add(driver); // the driver does not trip over their own cargo
            throwFrom = driver.transform.position + Vector3.left * 1.1f + Vector3.up * 0.6f;
            foreach (Transform b in boxes) b.gameObject.SetActive(true);
            driver.Say("Wait, this isn't aisle seven!", 3f);
        }

        private void UpdatePile()
        {
            float t = Time.time - dumpedAt;
            float left = pileSeconds + 0.5f - t;
            if (left <= 0f)
            {
                foreach (Transform b in boxes) b.gameObject.SetActive(false);
                phase = Phase.Ready;
                return;
            }

            PoseBoxes(Mathf.Clamp01(t / ThrowSeconds), Mathf.Clamp01(left / 0.5f));
            if (t < ThrowSeconds) return;
            if (!landed) Land();
            else if (trips < MaxTrips && t < pileSeconds) CatchWalkers();
        }

        private void PoseBoxes(float k, float size)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                float a = i * 2.4f;
                float r = pileRadius * 0.7f * Mathf.Sqrt((i + 0.5f) / boxes.Length);
                bool onTop = i % 4 == 3;
                var land = new Vector3(dumpPoint.x + Mathf.Sin(a) * r, onTop ? 0.55f : 0.19f, dumpPoint.z + Mathf.Cos(a) * r);
                boxes[i].position = Vector3.Lerp(throwFrom, land, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.8f);
                boxes[i].rotation = Quaternion.Euler((1f - k) * 200f, i * 67f, 0f);
                boxes[i].localScale = new Vector3(0.54f, 0.38f, 0.46f) * Mathf.Max(0.01f, size);
            }
        }

        private void Land()
        {
            landed = true;
            float delta = stockDelta;
            foreach (NpcController npc in new List<NpcController>(NpcController.All))
            {
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted || !InPile(npc) || !victims.Add(npc)) continue;
                delta += npc.SlipStockDelta;
                npc.Slip(StunSeconds);
            }

            GameEvents.RaisePrankPerformed(PrankIds.LabelSwap);
            GameEvents.RaiseAlarm(dumpPoint);
            GameEvents.RaisePrankScored(delta, "WRONG ADDRESS!");
        }

        private void CatchWalkers()
        {
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State != NpcState.Patrol && npc.State != NpcState.Investigating) continue;
                if (!InPile(npc) || !victims.Add(npc)) continue;

                trips++;
                npc.Slip(StunSeconds);
                GameEvents.RaisePrankPerformed(PrankIds.LabelSwap);
                GameEvents.RaisePrankScored(npc.SlipStockDelta, "TRIPPED OVER!");
                return;
            }
        }

        private bool InPile(NpcController npc)
        {
            Vector3 d = npc.transform.position - dumpPoint;
            d.y = 0f;
            return d.magnitude <= pileRadius;
        }
    }
}
