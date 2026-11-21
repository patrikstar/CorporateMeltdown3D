using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Реплики NPC: случайная болтовня, когда игрок проходит рядом, и ругань вместо поимки.
    /// Показывает текст через SpeechBubble на том же объекте.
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

        public void SayScold(float seconds)
        {
            if (scoldPhrases == null || scoldPhrases.Length == 0) return;
            Say(scoldPhrases[Random.Range(0, scoldPhrases.Length)], seconds);
        }

        /// <summary>Если игрок рядом, иногда говорит случайную фразу. allowed = false, когда NPC не до разговоров.</summary>
        public void TryChatter(Transform target, bool allowed)
        {
            if (!allowed || chatterPhrases == null || chatterPhrases.Length == 0 || target == null) return;
            if (Time.time < nextChatter || IsSpeaking) return;

            Vector3 d = target.position - transform.position;
            d.y = 0f;
            if (d.magnitude > chatterRadius) return;

            Say(chatterPhrases[Random.Range(0, chatterPhrases.Length)], 2.2f);
            nextChatter = Time.time + Random.Range(chatterCooldown * 0.7f, chatterCooldown * 1.4f);
        }
    }
}
