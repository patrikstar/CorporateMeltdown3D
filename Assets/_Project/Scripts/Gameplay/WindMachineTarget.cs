using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The wind machine at the weather forecast. A tap without an item: the blades speed up, sheets fly across
    /// the set, and a gust knocks down everyone in front of the fan. Guards run to the noise.
    /// </summary>
    public class WindMachineTarget : PrankTarget
    {
        private const float SpinUpSeconds = 1f;
        private const float BlowSeconds = 4f;
        private const int SheetCount = 14;

        [SerializeField] private Transform blades;
        [SerializeField] private Transform sheet;
        [SerializeField] private Vector3 areaCenter;
        [SerializeField] private Vector2 areaHalf;
        [SerializeField] private float cooldown = 35f;
        [SerializeField] private float stunSeconds = 3.5f;
        [SerializeField] private float stockDelta = -2f;

        private readonly HashSet<NpcController> victims = new HashSet<NpcController>();
        private Transform[] sheets;
        private float usedAt = -1000f;
        private bool gusted = true;

        /// <summary>
        /// fan spins around its Z axis. template: a disabled sheet. center and half: where it blows (to the
        /// left of the console, towards -X).
        /// </summary>
        public void Configure(Transform fan, Transform template, Vector3 center, Vector2 half)
        {
            blades = fan;
            sheet = template;
            areaCenter = center;
            areaHalf = half;
        }

        private void Start()
        {
            sheets = new Transform[SheetCount];
            for (int i = 0; i < SheetCount; i++)
            {
                sheets[i] = Instantiate(sheet, transform);
                sheets[i].gameObject.SetActive(false);
            }
        }

        public override bool TryUse()
        {
            if (Time.time < usedAt + cooldown)
            {
                PlayerController.Notify("The wind machine is overheated");
                return false;
            }
            usedAt = Time.time;
            gusted = false;
            victims.Clear();
            return true;
        }

        private void Update()
        {
            float since = Time.time - usedAt;
            float end = SpinUpSeconds + BlowSeconds;
            float power = since >= end + 1f ? 0f : since < SpinUpSeconds ? since / SpinUpSeconds : Mathf.Clamp01(end + 1f - since);
            blades.Rotate(0f, 0f, (40f + 1400f * power) * Time.deltaTime, Space.Self);
            PoseSheets(since - SpinUpSeconds);

            if (since < SpinUpSeconds || since > end) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float delta = BlowDown();
            if (!gusted)
            {
                // The first gust counts even without victims.
                gusted = true;
                GameEvents.RaisePrankPerformed(PrankIds.WindMachine);
                GameEvents.RaiseAlarm(areaCenter);
                GameEvents.RaisePrankScored(stockDelta + delta, victims.Count > 0 ? "BLOWN AWAY!" : "STORM IN THE STUDIO!");
            }
            else if (delta < 0f)
            {
                GameEvents.RaisePrankPerformed(PrankIds.WindMachine);
                GameEvents.RaisePrankScored(delta, "BLOWN AWAY!");
            }
        }

        /// <summary>Knocks down all new people in front of the fan. Returns the sum of their falls.</summary>
        private float BlowDown()
        {
            float delta = 0f;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted || victims.Contains(npc)) continue;

                Vector3 d = npc.transform.position - areaCenter;
                if (Mathf.Abs(d.x) > areaHalf.x || Mathf.Abs(d.z) > areaHalf.y) continue;

                victims.Add(npc);
                delta += npc.SlipStockDelta;
                npc.Slip(stunSeconds);
            }
            return delta;
        }

        private void PoseSheets(float since)
        {
            for (int i = 0; i < SheetCount; i++)
            {
                float t = since - i * 0.2f;
                float k = t / 1.3f;
                bool visible = k >= 0f && k < 1f;
                if (sheets[i].gameObject.activeSelf != visible) sheets[i].gameObject.SetActive(visible);
                if (!visible) continue;

                float lane = Mathf.Repeat(i * 0.37f, 1f) * 2f - 1f;
                sheets[i].position = new Vector3(
                    Mathf.Lerp(areaCenter.x + areaHalf.x, areaCenter.x - areaHalf.x, k),
                    1.1f + Mathf.Sin(k * 9f + i) * 0.5f,
                    areaCenter.z + lane * areaHalf.y * 0.8f);
                sheets[i].rotation = Quaternion.Euler(k * 700f, i * 50f, k * 400f);
            }
        }
    }
}
