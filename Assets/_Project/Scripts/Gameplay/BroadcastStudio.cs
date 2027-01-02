using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// TV studio: broadcasts and breaks alternate all working day. While ON AIR is lit, the anchors read the
    /// news, and the audience sees every fall inside the studio: it lowers the stock once more. There are no
    /// broadcasts at night.
    /// </summary>
    public class BroadcastStudio : MonoBehaviour
    {
        private static readonly Color LiveColor = new Color(1f, 0.12f, 0.1f);
        private static readonly Color OffColor = new Color(0.3f, 0.1f, 0.1f);

        private static readonly string[] Headlines =
        {
            "Good evening, this is Newsflash.", "Local man wins argument online.", "Markets are calm. For now.",
            "A cat was elected mayor. Again.", "Experts disagree with other experts.", "More after this short break.",
            "Scientists confirm: Mondays are real.", "Back to you, Chip."
        };

        private const float AiredDelay = 1.4f; // the prank's own caption first, then the on-air bonus

        public static BroadcastStudio Instance { get; private set; }

        [SerializeField] private Renderer[] signs = new Renderer[0];
        [SerializeField] private List<NpcController> anchors = new List<NpcController>();
        [SerializeField] private Vector3 desk;
        [SerializeField] private Vector3 labelPoint;
        [SerializeField] private Vector2 areaMin;
        [SerializeField] private Vector2 areaMax;
        [SerializeField] private float liveSeconds = 45f;
        [SerializeField] private float breakSeconds = 25f;
        [SerializeField] private float deskRadius = 2.2f;

        private bool live;
        private float phaseEnds;
        private float nextHeadline;
        private float quietUntil;
        private int headline;
        private float airedDelta;
        private float airedAt;
        private Camera cam;

        public bool IsLive => live;
        public float SecondsLeft => Mathf.Max(0f, phaseEnds - Time.time);
        public Vector3 Desk => desk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>
        /// signRenderers: ON AIR signs. min and max: studio bounds (x, z). label: where the timer hangs.
        /// </summary>
        public void Configure(Renderer[] signRenderers, List<NpcController> newsAnchors, Vector3 newsDesk, Vector2 min, Vector2 max, Vector3 label)
        {
            signs = signRenderers;
            anchors = newsAnchors;
            desk = newsDesk;
            areaMin = min;
            areaMax = max;
            labelPoint = label;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            GameEvents.NpcSlipped += OnNpcSlipped;
        }

        private void OnDisable()
        {
            GameEvents.NpcSlipped -= OnNpcSlipped;
        }

        private void Start()
        {
            SetLive(false);
        }

        public bool Contains(Vector3 p)
        {
            return p.x >= areaMin.x && p.x <= areaMax.x && p.z >= areaMin.y && p.z <= areaMax.y;
        }

        /// <summary>An anchor who is at the desk now and can read, or null.</summary>
        public NpcController AnchorAtDesk()
        {
            foreach (NpcController n in anchors)
            {
                if (n == null || !n.isActiveAndEnabled || n.State != NpcState.Waiting) continue;
                Vector3 d = n.transform.position - desk;
                d.y = 0f;
                if (d.magnitude <= deskRadius) return n;
            }
            return null;
        }

        public bool IsAnchor(NpcController npc)
        {
            return anchors.Contains(npc);
        }

        /// <summary>Anchors stop their own news: the teleprompter text is being read.</summary>
        public void HoldHeadlines(float seconds)
        {
            quietUntil = Time.time + seconds;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            bool night = GameClock.Instance != null && GameClock.Instance.IsNight;
            if (night)
            {
                if (live) SetLive(false);
                phaseEnds = Time.time + breakSeconds;
            }
            else if (Time.time >= phaseEnds)
            {
                SetLive(!live);
            }

            if (live && Time.time >= nextHeadline && Time.time >= quietUntil)
            {
                nextHeadline = Time.time + 6f;
                NpcController anchor = AnchorAtDesk();
                if (anchor != null && !anchor.IsReacting)
                {
                    anchor.Say(Headlines[headline++ % Headlines.Length], 3.4f);
                    anchor.Gesture(NpcGesture.Talk, 3f);
                }
            }

            if (airedDelta < 0f && Time.time >= airedAt)
            {
                float delta = airedDelta;
                airedDelta = 0f;
                GameEvents.RaisePrankScored(delta, "LIVE ON TV!");
            }
        }

        private void SetLive(bool on)
        {
            live = on;
            phaseEnds = Time.time + (on ? liveSeconds : breakSeconds);
            nextHeadline = Time.time + 1f;
            foreach (Renderer r in signs)
                if (r != null) r.material.color = on ? LiveColor : OffColor;
        }

        private void OnNpcSlipped(NpcController npc)
        {
            if (!live || !Contains(npc.transform.position)) return;
            if (airedDelta >= 0f) airedAt = Time.time + AiredDelay;
            airedDelta += npc.SlipStockDelta;
        }

        /// <summary>Broadcast timer above the studio: visible while the studio is in the frame.</summary>
        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || HackTerminal.IsOpen) return;
            if (GameClock.Instance != null && GameClock.Instance.IsNight) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(labelPoint);
            if (sp.z <= 0f) return;

            int seconds = Mathf.CeilToInt(SecondsLeft);
            string text = Loc.F(live ? "ON AIR  0:{0}" : "Live in 0:{0}", seconds.ToString("00"));
            int size = Mathf.RoundToInt(Screen.height * 0.022f);
            float w = UiKit.Measure(text, size).x + size * 1.6f;
            float h = size * 1.8f;
            var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h * 0.5f, w, h);
            UiKit.PanelOutlined(r, live ? new Color(0.75f, 0.07f, 0.06f, 0.92f) : new Color(0.1f, 0.11f, 0.16f, 0.85f),
                new Color(1f, 1f, 1f, live ? 0.7f : 0.25f), 2f, h * 0.3f);
            UiKit.Text(r, text, size, Color.white);
        }
    }
}
