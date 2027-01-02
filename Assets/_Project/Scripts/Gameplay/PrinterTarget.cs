using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The crazy printer in the corridor. A tap without an item: the printer shakes and covers the passage with
    /// paper, and guards run to the noise. Those who walk by slip on the paper (up to maxSlips people), then
    /// the sheets are removed and the printer can be started again.
    /// </summary>
    public class PrinterTarget : PrankTarget
    {
        private static readonly Color ReadyColor = new Color(0.25f, 0.85f, 0.35f);
        private static readonly Color JamColor = new Color(0.95f, 0.15f, 0.12f);

        private static readonly string[] Shouts =
        {
            "PC LOAD LETTER?!", "It's printing the whole internet!", "Pull the plug!", "Those poor trees!", "I only needed one page!"
        };

        private const int SheetCount = 30;
        private const float PrintSeconds = 5f;
        private const float FlightSeconds = 1.1f;
        private const float SlipFrom = 1.5f;     // the first sheets are on the floor already
        private const float SweepSeconds = 0.6f;

        [SerializeField] private Transform body;
        [SerializeField] private Transform sheet;
        [SerializeField] private Renderer lamp;
        [SerializeField] private Vector3 areaCenter;
        [SerializeField] private Vector2 areaHalf = new Vector2(2.4f, 0.9f);
        [SerializeField] private float paperSeconds = 30f;
        [SerializeField] private float cooldown = 45f;
        [SerializeField] private float stunSeconds = 3.5f;
        [SerializeField] private float shoutRadius = 9f;
        [SerializeField] private float stockDelta = -2f;
        [SerializeField] private int maxSlips = 2;

        private readonly HashSet<NpcController> victims = new HashSet<NpcController>();
        private Transform[] sheets;
        private Vector3[] landing;
        private Quaternion[] landingRotation;
        private Vector3 sheetScale;
        private Vector3 bodyRest;
        private float usedAt = -1000f;
        private float sweepAt = -1000f;
        private Color shownColor;

        /// <summary>
        /// printerBody: shakes while printing. template: a disabled sample sheet. center and half: the passage
        /// it covers with paper.
        /// </summary>
        public void Configure(Transform printerBody, Transform template, Renderer statusLamp, Vector3 center, Vector2 half)
        {
            body = printerBody;
            sheet = template;
            lamp = statusLamp;
            areaCenter = center;
            areaHalf = half;
        }

        private void Start()
        {
            bodyRest = body.localPosition;
            sheetScale = sheet.localScale;
            sheets = new Transform[SheetCount];
            landing = new Vector3[SheetCount];
            landingRotation = new Quaternion[SheetCount];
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
                PlayerController.Notify("The printer is out of paper");
                return false;
            }

            usedAt = Time.time;
            sweepAt = usedAt + paperSeconds;
            victims.Clear();
            for (int i = 0; i < SheetCount; i++)
            {
                // Sheets are slightly above each other so that they do not flicker where they overlap.
                landing[i] = areaCenter + new Vector3(Random.Range(-areaHalf.x, areaHalf.x), 0.03f + i * 0.0015f, Random.Range(-areaHalf.y, areaHalf.y));
                landingRotation[i] = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            foreach (NpcController npc in NpcController.All)
            {
                if (npc.Role == NpcRole.Guard || npc.Role == NpcRole.Driver || !npc.CanReact) continue;
                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > shoutRadius) continue;
                npc.Say(Shouts[Random.Range(0, Shouts.Length)], 2.8f);
                npc.Gesture(NpcGesture.HandsUp, 2f);
            }

            GameEvents.RaisePrankPerformed(PrankIds.Printer);
            GameEvents.RaiseAlarm(areaCenter);
            GameEvents.RaisePrankScored(stockDelta, "PRINTER GONE MAD!");
            return true;
        }

        private void Update()
        {
            float since = Time.time - usedAt;
            ShowColor(since < cooldown ? JamColor : ReadyColor);

            bool printing = since < PrintSeconds;
            body.localPosition = printing
                ? bodyRest + new Vector3(Mathf.Sin(Time.time * 47f), Mathf.Abs(Mathf.Sin(Time.time * 31f)), 0f) * 0.03f
                : bodyRest;

            PoseSheets(since);
            if (since > SlipFrom && Time.time < sweepAt) CatchWalkers();
        }

        private void PoseSheets(float since)
        {
            float swept = Mathf.Clamp01((Time.time - sweepAt) / SweepSeconds);
            Vector3 from = transform.position + Vector3.up * 1.05f;

            for (int i = 0; i < SheetCount; i++)
            {
                float t = since - i * PrintSeconds / SheetCount;
                bool visible = t >= 0f && swept < 1f;
                if (sheets[i].gameObject.activeSelf != visible) sheets[i].gameObject.SetActive(visible);
                if (!visible) continue;

                float k = Mathf.Clamp01(t / FlightSeconds);
                sheets[i].position = Vector3.Lerp(from, landing[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.9f);
                sheets[i].rotation = landingRotation[i] * Quaternion.Euler((1f - k) * 540f, 0f, (1f - k) * 200f);
                sheets[i].localScale = sheetScale * (1f - swept);
            }
        }

        private void CatchWalkers()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                // People slip only while walking: whoever stands still is safe.
                if (npc.State != NpcState.Patrol && npc.State != NpcState.Investigating) continue;
                if (victims.Contains(npc)) continue;

                Vector3 d = npc.transform.position - areaCenter;
                if (Mathf.Abs(d.x) > areaHalf.x || Mathf.Abs(d.z) > areaHalf.y) continue;

                victims.Add(npc);
                npc.Slip(stunSeconds);
                GameEvents.RaisePrankPerformed(PrankIds.Printer);
                GameEvents.RaisePrankScored(npc.SlipStockDelta, "PAPER SLIP!");
                if (victims.Count >= maxSlips)
                {
                    sweepAt = Time.time + stunSeconds;
                    return;
                }
            }
        }

        private void ShowColor(Color c)
        {
            if (lamp == null || shownColor == c) return;
            shownColor = c;
            lamp.material.color = c;
        }
    }
}
