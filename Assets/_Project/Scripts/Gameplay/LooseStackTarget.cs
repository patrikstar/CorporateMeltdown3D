using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A loose stack of boxes in the warehouse. A tap without an item: the player pushes the stack, the boxes
    /// sway for a second and fall into the aisle. All NPCs where they land are knocked down, and guards run to
    /// the crash. After restackSeconds the boxes are back and the stack can be pushed again.
    /// </summary>
    public class LooseStackTarget : PrankTarget
    {
        [SerializeField] private Transform[] boxes = new Transform[0];
        [SerializeField] private Vector3 landingCenter;
        [SerializeField] private float landingRadius = 1.6f;
        [SerializeField] private float wobbleSeconds = 0.7f;
        [SerializeField] private float fallSeconds = 0.55f;
        [SerializeField] private float restackSeconds = 25f;
        [SerializeField] private float returnSeconds = 0.8f;
        [SerializeField] private float stunSeconds = 4f;
        [SerializeField] private float stockDelta = -2f;

        private Vector3[] restPosition;
        private Quaternion[] restRotation;
        private Vector3[] landPosition;
        private Quaternion[] landRotation;
        private readonly List<NpcController> victims = new List<NpcController>();

        private bool active;
        private bool landed;
        private float pushedAt;

        /// <summary>The boxes are in the stack and can be dropped.</summary>
        public bool IsStanding => !active;

        /// <summary>
        /// boxes: the boxes that fall. landing: centre of the landing area on the floor (world coordinates).
        /// </summary>
        public void Configure(Transform[] looseBoxes, Vector3 landing)
        {
            boxes = looseBoxes;
            landingCenter = landing;
        }

        private void Start()
        {
            int n = boxes.Length;
            restPosition = new Vector3[n];
            restRotation = new Quaternion[n];
            landPosition = new Vector3[n];
            landRotation = new Quaternion[n];

            for (int i = 0; i < n; i++)
            {
                restPosition[i] = boxes[i].position;
                restRotation[i] = boxes[i].rotation;

                // Boxes land in a spiral around the landing centre so that they do not overlap.
                float a = i * 2.4f;
                float r = landingRadius * 0.75f * Mathf.Sqrt((i + 0.5f) / n);
                landPosition[i] = new Vector3(landingCenter.x + Mathf.Sin(a) * r, boxes[i].lossyScale.y * 0.5f, landingCenter.z + Mathf.Cos(a) * r);
                landRotation[i] = Quaternion.Euler(0f, i * 67f, 0f);
            }
        }

        public override bool TryUse()
        {
            if (active)
            {
                PlayerController.Notify("The boxes have already been knocked over");
                return false;
            }

            active = true;
            landed = false;
            pushedAt = Time.time;
            return true;
        }

        private void Update()
        {
            if (!active) return;

            float t = Time.time - pushedAt;
            float fallEnd = wobbleSeconds + fallSeconds;
            float returnStart = fallEnd + restackSeconds;

            if (t < wobbleSeconds) Wobble(t / wobbleSeconds);
            else if (t < fallEnd) Pose((t - wobbleSeconds) / fallSeconds, 0.5f);
            else if (!landed) Land();
            else if (t >= returnStart + returnSeconds) Restore();
            else if (t >= returnStart) Pose(1f - (t - returnStart) / returnSeconds, 0.8f);
        }

        private void Wobble(float k)
        {
            Vector3 toLanding = landingCenter - transform.position;
            toLanding.y = 0f;
            Vector3 shift = toLanding.normalized * (Mathf.Sin(k * Mathf.PI * 5f) * 0.09f * k);
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].position = restPosition[i] + shift * restPosition[i].y;
        }

        /// <summary>
        /// k = 0: boxes in the stack, k = 1: boxes in the aisle. In between they fly in an arc of height arc.
        /// </summary>
        private void Pose(float k, float arc)
        {
            k = Mathf.Clamp01(k);
            for (int i = 0; i < boxes.Length; i++)
            {
                Vector3 p = Vector3.Lerp(restPosition[i], landPosition[i], k);
                p.y = Mathf.Lerp(restPosition[i].y, landPosition[i].y, k * k) + Mathf.Sin(k * Mathf.PI) * arc;
                boxes[i].position = p;
                boxes[i].rotation = Quaternion.Slerp(restRotation[i], landRotation[i], k)
                    * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 100f, 0f, 0f);
            }
        }

        private void Restore()
        {
            for (int i = 0; i < boxes.Length; i++) boxes[i].SetPositionAndRotation(restPosition[i], restRotation[i]);
            active = false;
        }

        private void Land()
        {
            landed = true;
            Pose(1f, 0f);
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            victims.Clear();
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;

                Vector3 d = npc.transform.position - landingCenter;
                d.y = 0f;
                if (d.magnitude <= landingRadius) victims.Add(npc);
            }

            float delta = stockDelta;
            foreach (NpcController npc in victims)
            {
                delta += npc.SlipStockDelta;
                npc.Slip(stunSeconds);
            }

            GameEvents.RaisePrankPerformed(PrankIds.FallingBoxes);
            GameEvents.RaiseAlarm(landingCenter);
            GameEvents.RaisePrankScored(delta, victims.Count > 0 ? "DIRECT HIT!" : "GOODS DAMAGED!");
        }
    }
}
