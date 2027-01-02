using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The laptop and the screen in the meeting room. The player inserts the meme flash drive, and at the next
    /// meeting or presentation memes appear instead of charts: the staff laugh, the boss turns red, the stock
    /// falls with the event multiplier.
    /// </summary>
    public class SlideSwapTarget : PrankTarget
    {
        private const float SwapSeconds = 3f;
        private const float StartDelay = 4f;     // the boss has time to start the speech
        private const float ShowSeconds = 13f;
        private const float SlideSeconds = 2.2f;

        private static readonly string[] AudienceLines =
        {
            "Is that the boss?!", "Best meeting ever!", "Go back, I wasn't done!", "This is going viral.", "Finally, honest numbers."
        };

        [SerializeField] private Renderer screen;
        [SerializeField] private float stockDelta = -3f;

        private readonly Texture2D[] slides = new Texture2D[SlideArt.Count];
        private Material screenMaterial;
        private int shownSlide = -1;
        private bool busy;
        private bool swapped;
        private bool playing;
        private float bossSeenAt = -1f;

        public override bool NeedsItem => true;
        public override ItemKind RequiredItem => ItemKind.MemeDrive;

        public void Configure(Renderer screenRenderer)
        {
            screen = screenRenderer;
        }

        private void Start()
        {
            for (int i = 0; i < slides.Length; i++) slides[i] = SlideArt.Create(i);
            if (screen != null)
            {
                screenMaterial = screen.material;
                screenMaterial.color = Color.white;
            }
            Show(SlideArt.Idle);
        }

        private void OnDestroy()
        {
            foreach (Texture2D t in slides)
                if (t != null) Destroy(t);
            if (screenMaterial != null) Destroy(screenMaterial);
        }

        public override bool TryUse()
        {
            if (busy) return false;
            if (swapped || playing)
            {
                PlayerController.Notify("The memes are already on the laptop");
                return false;
            }

            busy = true;
            HackTerminal.OpenProgress("SWAPPING SLIDES", SwapSeconds, OnSwapped, "MEMES ARE READY");
            return false; // the drive is spent when the upload is finished
        }

        private void OnSwapped(int result)
        {
            busy = false;
            if (result < 0) return;

            swapped = true;
            bossSeenAt = -1f;
            if (Inventory.Instance != null) Inventory.Instance.Consume(ItemKind.MemeDrive);
            PlayerController.Notify("Now wait for a meeting in this room");
        }

        private void Update()
        {
            if (playing) return;

            bool meeting = MeetingIsOn();
            Show(meeting ? SlideArt.Chart : SlideArt.Idle);
            if (!swapped || !meeting) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (!BossIsHere())
            {
                bossSeenAt = -1f;
                return;
            }
            if (bossSeenAt < 0f) bossSeenAt = Time.time;
            if (Time.time - bossSeenAt >= StartDelay) StartCoroutine(PlayMemes());
        }

        private static bool MeetingIsOn()
        {
            NewsEvent ev = NewsDirector.Instance != null ? NewsDirector.Instance.ActiveEvent : null;
            return ev != null && ev.template.venue == VenueKind.Conference;
        }

        private static bool BossIsHere()
        {
            foreach (NpcController n in NpcController.All)
                if (n.Role == NpcRole.Boss && n.AtEvent && !n.IsReacting) return true;
            return false;
        }

        private IEnumerator PlayMemes()
        {
            swapped = false;
            playing = true;

            GameEvents.RaisePrankPerformed(PrankIds.SlideSwap);
            GameEvents.RaisePrankScored(stockDelta, "WRONG SLIDES!");

            float start = Time.time;
            bool secondWave = false;
            React("THAT'S NOT MY SLIDE!", NpcGesture.Facepalm);

            while (Time.time - start < ShowSeconds)
            {
                float t = Time.time - start;
                Show(SlideArt.FirstMeme + (int)(t / SlideSeconds) % (SlideArt.Count - SlideArt.FirstMeme));
                if (!secondWave && t > ShowSeconds * 0.5f)
                {
                    secondWave = true;
                    React("TURN IT OFF! TURN IT OFF!", NpcGesture.HandsUp);
                }
                yield return null;
            }

            playing = false;
        }

        /// <summary>The boss shouts and turns red, the other participants turn to the screen and laugh.</summary>
        private void React(string bossLine, NpcGesture bossGesture)
        {
            const float seconds = 4.5f;
            Vector3 look = screen != null ? screen.transform.position : transform.position;
            int line = Random.Range(0, AudienceLines.Length);
            int speakers = 0;

            foreach (NpcController n in new List<NpcController>(NpcController.All))
            {
                if (!n.AtEvent) continue;
                if (n.Role == NpcRole.Boss)
                {
                    n.ReactTo(look, bossGesture, seconds);
                    n.Blush(ShowSeconds);
                    n.Say(bossLine, seconds);
                    continue;
                }

                n.ReactTo(look, NpcGesture.Laugh, seconds);
                if (speakers < 2) n.Say(AudienceLines[(line + speakers++) % AudienceLines.Length], 3.5f);
            }
        }

        private void Show(int slide)
        {
            if (screenMaterial == null || shownSlide == slide) return;
            shownSlide = slide;
            screenMaterial.mainTexture = slides[slide];
        }
    }
}
