using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// NPC lines: random chatter when the player passes by, and scolding instead of catching. The text is shown
    /// by the SpeechBubble on the same object.
    /// </summary>
    public class NpcDialogue : MonoBehaviour
    {
        [SerializeField] private string[] chatterPhrases;
        [SerializeField] private string[] scoldPhrases;
        [SerializeField] private float chatterRadius = 2.6f;
        [SerializeField] private float chatterCooldown = 14f;

        private SpeechBubble speech;
        private float nextChatter;

        public bool IsSpeaking => speech != null && speech.IsSpeaking;

        public void Configure(NpcProfile profile)
        {
            chatterPhrases = profile.chatterPhrases;
            scoldPhrases = profile.scoldPhrases;
            chatterRadius = profile.chatterRadius;
            chatterCooldown = profile.chatterCooldown;
        }

        private void Awake()
        {
            speech = GetComponent<SpeechBubble>();
            if (speech == null) speech = gameObject.AddComponent<SpeechBubble>();
            nextChatter = Time.time + Random.Range(1f, 6f);
        }

        public void Say(string line, float seconds)
        {
            if (speech != null) speech.Say(line, seconds);
        }

        public void Hide()
        {
            if (speech != null) speech.Hide();
        }

        /// <summary>
        /// Scolds the player, or greets them if they are an insider here (costume of this company).
        /// </summary>
        public void SayScold(NpcRole role, float seconds)
        {
            string line = Disguise.PickLine(role, scoldPhrases, Disguise.IsWelcome ? 1f : 0.6f);
            if (line != null) Say(line, seconds);
        }

        /// <summary>
        /// Sometimes says a random line if the player is near. allowed = false when the NPC has no time to
        /// talk.
        /// </summary>
        public void TryChatter(NpcRole role, Transform target, bool allowed)
        {
            if (!allowed || chatterPhrases == null || chatterPhrases.Length == 0 || target == null) return;
            if (Time.time < nextChatter || IsSpeaking) return;

            Vector3 d = target.position - transform.position;
            d.y = 0f;
            if (d.magnitude > chatterRadius) return;

            string line = Disguise.PickLine(role, chatterPhrases, 0.6f);
            if (line != null) Say(line, 2.2f);
            nextChatter = Time.time + Random.Range(chatterCooldown * 0.7f, chatterCooldown * 1.4f);
        }
    }
}
