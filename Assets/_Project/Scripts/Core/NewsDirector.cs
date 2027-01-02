using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Gameplay;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Company news. Every morning it builds a schedule of random events (meeting, presentation, fundraiser,
    /// announcement), announces them in the feed, gathers the staff at the venue and multiplies the stock
    /// points for pranks made at the right time. At night it sends the staff home, in the morning it brings
    /// them back.
    /// </summary>
    public class NewsDirector : MonoBehaviour
    {
        public class FeedItem
        {
            public int day;
            public float minuteOfDay;
            public string text;
            public Color color;
            public bool important;
            public float createdAt;
        }

        public static NewsDirector Instance { get; private set; }
        public static event Action<FeedItem> ItemAdded;

        private const int MaxFeed = 30;

        private readonly List<NewsEvent> today = new List<NewsEvent>();
        private readonly List<FeedItem> feed = new List<FeedItem>();

        private GameClock clock;
        private float nextFlavor;
        private string lastPrank;
        private float lastPrankTime = -100f;
        private Light sun;
        private float sunIntensity;
        private Color sunColor;
        private EventGathering gathering;

        public IReadOnlyList<FeedItem> Feed => feed;
        public IReadOnlyList<NewsEvent> Today => today;
        public GameClock Clock => clock;

        /// <summary>Template of the event the staff are gathered for now, or null.</summary>
        public NewsTemplate GatheringTemplate => gathering != null ? gathering.Template : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            ItemAdded = null;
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
            GameClock.NightFell += OnNightFell;
            GameClock.MorningCame += OnMorning;
        }

        private void OnDisable()
        {
            GameClock.NightFell -= OnNightFell;
            GameClock.MorningCame -= OnMorning;
        }

        private void Start()
        {
            clock = GameClock.Instance;

            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Directional) continue;
                sun = l;
                sunIntensity = l.intensity;
                sunColor = l.color;
                break;
            }

            if (clock == null) return;
            GenerateDay();
            Add(Loc.T("Welcome to work! Check the news for today's schedule."), new Color(0.8f, 0.85f, 0.95f), false);
            nextFlavor = clock.Absolute + UnityEngine.Random.Range(30f, 60f);
        }

        // ---------- pranks and the multiplier ----------

        public static void NotePrank(string prankId)
        {
            if (Instance == null) return;
            Instance.lastPrank = prankId;
            Instance.lastPrankTime = Time.time;
        }

        /// <summary>
        /// Applies the event multiplier to a stock drop. Called from GameEvents.RaisePrankScored.
        /// </summary>
        public void Modify(ref float delta, ref string label)
        {
            if (delta >= 0f || clock == null || clock.IsNight) return;

            float t = clock.Absolute;
            bool recent = Time.time - lastPrankTime < 2f && lastPrank != null;
            float best = 1f;
            NewsEvent bestEvent = null;
            bool bestBoosted = false;

            foreach (NewsEvent ev in today)
            {
                bool during = t >= ev.start && t < ev.end;
                bool prep = t >= ev.prepStart && t < ev.start;
                if (!during && !prep) continue;

                bool boosted = recent && Array.IndexOf(ev.template.boosted, lastPrank) >= 0;
                float m = 1f;
                if (during) m = ev.multiplier + (boosted ? 1f : 0f);
                else if (boosted) m = ev.multiplier;

                if (m > best)
                {
                    best = m;
                    bestEvent = ev;
                    bestBoosted = boosted;
                }
            }

            if (bestEvent == null || best <= 1f) return;

            delta *= best;
            label = (string.IsNullOrEmpty(label) ? "" : label + " ") + "x" + best.ToString("0.#");
            Add((bestBoosted ? Loc.T("Perfect timing!") + " " : "") + Loc.F("Prank during \"{0}\": stock damage x{1}!", bestEvent.Title, best.ToString("0.#")),
                new Color(0.5f, 1f, 0.6f), true);
        }

        // ---------- schedule ----------

        private void GenerateDay()
        {
            today.Clear();
            if (clock == null) return;

            CompanyDefinition company = GameSession.Current;
            int min = company != null ? company.newsEventsMin : 1;
            int max = company != null ? Mathf.Max(min, company.newsEventsMax) : 2;
            int count = UnityEngine.Random.Range(min, max + 1);

            var available = new List<NewsTemplate>();
            foreach (NewsTemplate tpl in NewsLibrary.Templates)
                if (EventVenue.Find(tpl.venue) != null) available.Add(tpl);
            if (available.Count == 0) return;

            // Start time: between 10:30 and 16:30, at least 90 minutes apart.
            var starts = new List<float>();
            for (int attempt = 0; attempt < 60 && starts.Count < count; attempt++)
            {
                float s = Mathf.Round(UnityEngine.Random.Range(630f, 990f) / 5f) * 5f;
                bool ok = true;
                foreach (float other in starts)
                    if (Mathf.Abs(other - s) < 90f) ok = false;
                if (ok) starts.Add(s);
            }
            starts.Sort();

            // Templates: a shuffled set without repeats first, then with repeats.
            var order = new List<NewsTemplate>();
            while (order.Count < starts.Count)
            {
                var bag = new List<NewsTemplate>(available);
                for (int i = bag.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
                order.AddRange(bag);
            }

            float dayBase = (clock.Day - 1) * 1440f;
            for (int i = 0; i < starts.Count; i++)
            {
                NewsTemplate tpl = order[i];
                float mult = Mathf.Round(UnityEngine.Random.Range(tpl.multMin, tpl.multMax) * 2f) / 2f;
                float start = dayBase + starts[i];
                today.Add(new NewsEvent
                {
                    template = tpl,
                    multiplier = mult,
                    start = start,
                    end = start + tpl.durationMinutes,
                    prepStart = start - tpl.leadMinutes,
                    announceAt = Mathf.Max(dayBase + GameClock.DayStart + 3f, start - tpl.leadMinutes - 90f)
                });
            }
        }

        private void Update()
        {
            if (clock == null) return;
            UpdateLight();

            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (clock.IsNight) return;

            float t = clock.Absolute;

            foreach (NewsEvent ev in today)
            {
                if (ev.ended) continue;
                string at = GameClock.Format(ev.start);

                if (!ev.announced && t >= ev.announceAt)
                {
                    ev.announced = true;
                    string text = at + " - " + ev.Title + ". " + Loc.T(ev.template.description);
                    if (ev.template.boosted.Length > 0) text += " " + Loc.F("Stock damage x{0}. Hint: {1}.", ev.multiplier.ToString("0.#"), Loc.T(ev.template.boostedHint));
                    Add(text, new Color(1f, 0.85f, 0.4f), ev.Important);
                }

                if (ev.template.leadMinutes > 0f && !ev.prepAnnounced && t >= ev.prepStart && t < ev.start)
                {
                    ev.prepAnnounced = true;
                    Add(Loc.F("Prep window for \"{0}\" is open: {1} for x{2}.", ev.Title, Loc.T(ev.template.boostedHint), ev.multiplier.ToString("0.#")),
                        new Color(0.7f, 0.9f, 1f), false);
                }

                if (!ev.gathered && t >= ev.start - 15f)
                {
                    ev.gathered = true;
                    Gather(ev);
                }

                if (!ev.reminded && t >= ev.start - 10f && t < ev.start)
                {
                    ev.reminded = true;
                    Add(Loc.F("{0} starts in 10 minutes.", ev.Title), new Color(0.85f, 0.9f, 1f), false);
                }

                if (!ev.started && t >= ev.start)
                {
                    ev.started = true;
                    Add(Loc.F("{0} is on! Stock damage x{1} until {2}.", ev.Title, ev.multiplier.ToString("0.#"), GameClock.Format(ev.end)),
                        new Color(1f, 0.7f, 0.35f), true);
                }

                if (ev.started && t >= ev.end)
                {
                    ev.ended = true;
                    EndGathering();
                    Add(Loc.F("{0} is over.", ev.Title), new Color(0.75f, 0.78f, 0.85f), false);
                }
            }

            if (gathering != null) gathering.Tick(ActiveEvent != null);

            if (t >= nextFlavor)
            {
                nextFlavor = t + UnityEngine.Random.Range(50f, 90f);
                Add(Loc.T(NewsLibrary.Flavor[UnityEngine.Random.Range(0, NewsLibrary.Flavor.Length)]), new Color(0.78f, 0.82f, 0.9f), false);
            }
        }

        /// <summary>The event that is going on now, or null.</summary>
        public NewsEvent ActiveEvent
        {
            get
            {
                if (clock == null) return null;
                foreach (NewsEvent ev in today)
                    if (clock.Absolute >= ev.start && clock.Absolute < ev.end) return ev;
                return null;
            }
        }

        /// <summary>The nearest event that has not ended yet.</summary>
        public NewsEvent NextEvent
        {
            get
            {
                foreach (NewsEvent ev in today)
                    if (!ev.ended && (clock == null || clock.Absolute < ev.end)) return ev;
                return null;
            }
        }

        // ---------- staff ----------

        private static List<NpcController> Roster()
        {
            var list = new List<NpcController>(FindObjectsByType<NpcController>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            return list;
        }

        private void Gather(NewsEvent ev)
        {
            EventVenue venue = EventVenue.Find(ev.template.venue);
            if (venue == null) return;

            var bosses = new List<NpcController>();
            var others = new List<NpcController>();
            foreach (NpcController n in NpcController.All)
            {
                switch (n.Role)
                {
                    case NpcRole.Boss: bosses.Add(n); break;
                    case NpcRole.Guard: break;
                    case NpcRole.Driver: break; // the forklift does not go to meetings
                    case NpcRole.Secretary:
                        if (ev.template.attendees == AttendeeRule.Everyone) others.Add(n);
                        break;
                    default: others.Add(n); break;
                }
            }

            for (int i = others.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (others[i], others[j]) = (others[j], others[i]);
            }

            var attendees = new List<NpcController>();
            AttendeeRule rule = ev.template.attendees;
            if (rule != AttendeeRule.Workers) attendees.AddRange(bosses);

            int room = Mathf.Max(0, ev.template.maxAttendees - attendees.Count);
            if (rule == AttendeeRule.BossAndSome) room = Mathf.Min(room, 3);
            for (int i = 0; i < others.Count && i < room; i++) attendees.Add(others[i]);

            EndGathering();
            gathering = new EventGathering(ev.template, venue, attendees);
        }

        private void EndGathering()
        {
            if (gathering == null) return;
            gathering.End();
            gathering = null;
        }

        private Vector3 ExitPosition
        {
            get
            {
                GameManager gm = GameManager.Instance;
                return gm != null ? gm.ExitPosition : Vector3.zero;
            }
        }

        private void OnNightFell()
        {
            Add(Loc.T("Working day is over. Staff go home, and security starts its night patrol."), new Color(0.6f, 0.7f, 1f), true);
            foreach (NewsEvent ev in today) ev.ended = true;
            EndGathering();

            Vector3 exit = ExitPosition;
            foreach (NpcController n in Roster())
            {
                if (n.Role == NpcRole.Guard) n.SetNight(true);
                else StartCoroutine(SendHomeLater(n, exit, UnityEngine.Random.Range(0f, 6f)));
            }
        }

        private IEnumerator SendHomeLater(NpcController n, Vector3 exit, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (n != null) n.GoHome(exit);
        }

        private void OnMorning()
        {
            GenerateDay();
            Add(Loc.F("Good morning! Day {0} begins. {1} event(s) planned today.", clock.Day, today.Count), new Color(1f, 0.9f, 0.55f), true);
            nextFlavor = clock.Absolute + UnityEngine.Random.Range(30f, 60f);

            foreach (NpcController n in Roster())
            {
                if (n.Role == NpcRole.Guard) n.SetNight(false);
                else StartCoroutine(ReturnLater(n, UnityEngine.Random.Range(0f, 5f)));
            }
        }

        private IEnumerator ReturnLater(NpcController n, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (n != null) n.ReturnToWork();
        }

        // ---------- belt ----------

        /// <summary>News from other systems (for example, an email "from the boss").</summary>
        public void Post(string text, Color color, bool important)
        {
            Add(text, color, important);
        }

        private void Add(string text, Color color, bool important)
        {
            if (clock == null) return;

            var item = new FeedItem
            {
                day = clock.Day,
                minuteOfDay = clock.MinuteOfDay,
                text = text,
                color = color,
                important = important,
                createdAt = Time.unscaledTime
            };
            feed.Insert(0, item);
            if (feed.Count > MaxFeed) feed.RemoveAt(feed.Count - 1);
            if (ItemAdded != null) ItemAdded(item);
        }

        // ---------- lighting ----------

        private void UpdateLight()
        {
            if (sun == null) return;

            float dark = clock.Darkness;
            sun.intensity = Mathf.Lerp(sunIntensity, sunIntensity * 0.3f, dark);
            sun.color = Color.Lerp(sunColor, new Color(0.5f, 0.6f, 1f), dark);
        }
    }
}
