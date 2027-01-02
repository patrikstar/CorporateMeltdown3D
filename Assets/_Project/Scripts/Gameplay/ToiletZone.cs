using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Toilet. If the player enters while an NPC is inside, the NPC starts scolding and a timer starts. If the
    /// player does not leave in time, the NPC screams and guards run there.
    /// </summary>
    public class ToiletZone : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector2 size = new Vector2(3.8f, 5.8f);
        [SerializeField] private float warnSeconds = 3.5f;
        [SerializeField] private float warnLineEvery = 1.6f;
        [SerializeField] private string[] warnPhrases =
        {
            "Hey! This is the toilet!",
            "Get out of here!",
            "Do you mind?!",
            "Privacy, please!"
        };
        [SerializeField] private string screamPhrase = "HELP! INTRUDER!";

        private float timer;
        private bool screamed;
        private NpcController speaker;
        private float nextLine;
        private float alarmMessageUntil;

        public void Configure(Transform playerTransform, Vector2 zoneSize)
        {
            player = playerTransform;
            size = zoneSize;
        }

        private bool Inside(Vector3 position)
        {
            Vector3 d = position - transform.position;
            return Mathf.Abs(d.x) <= size.x * 0.5f && Mathf.Abs(d.z) <= size.y * 0.5f;
        }

        private NpcController FindOccupant()
        {
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned) continue;
                if (Inside(npc.transform.position)) return npc;
            }
            return null;
        }

        private void Update()
        {
            if (player == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (!Inside(player.position))
            {
                timer = 0f;
                screamed = false;
                speaker = null;
                return;
            }

            NpcController occupant = FindOccupant();
            if (occupant == null)
            {
                timer = 0f;
                speaker = null;
                return;
            }

            if (screamed) return;

            if (speaker != occupant)
            {
                speaker = occupant;
                timer = 0f;
                nextLine = 0f;
            }

            timer += Time.deltaTime;

            if (Time.time >= nextLine && warnPhrases.Length > 0)
            {
                occupant.Say(warnPhrases[Random.Range(0, warnPhrases.Length)], warnLineEvery + 0.2f);
                nextLine = Time.time + warnLineEvery;
            }

            if (timer >= warnSeconds)
            {
                screamed = true;
                occupant.Say(screamPhrase, 3f);
                alarmMessageUntil = Time.unscaledTime + 3.5f;
                GameEvents.RaiseAlarm(transform.position);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            bool countdown = timer > 0f && !screamed;
            bool alarm = Time.unscaledTime < alarmMessageUntil;
            if (!countdown && !alarm) return;

            string text = countdown
                ? Loc.F("GET OUT!  {0}", Mathf.Max(0f, warnSeconds - timer).ToString("0.0"))
                : Loc.T("ALARM! Security is coming!");

            int size = Mathf.RoundToInt(Screen.height * 0.06f);
            Vector2 m = UiKit.Measure(text, size);
            float w = m.x + size * 1.4f;
            float h = size * 1.7f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.2f, w, h);
            UiKit.PanelOutlined(r, new Color(0.15f, 0.05f, 0.05f, 0.85f), new Color(1f, 0.3f, 0.25f, 0.7f), 2f, h * 0.45f);
            UiKit.Text(r, text, size, new Color(1f, 0.4f, 0.35f));
        }
    }
}
