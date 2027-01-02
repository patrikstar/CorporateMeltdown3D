using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Studio light console. A tap without an item: the spotlights flash at full power, and everyone in the
    /// studio stops seeing the player for blindSeconds seconds. It works on guards too, so it is also a way to
    /// escape.
    /// </summary>
    public class StudioLightsTarget : PrankTarget
    {
        private static readonly Color FlashColor = new Color(1f, 1f, 0.9f);
        private static readonly Color IdleColor = new Color(0.95f, 0.78f, 0.4f);

        private static readonly string[] Shouts = { "My eyes!", "Who touched the lights?!", "I see only white!", "Too bright!" };

        [SerializeField] private Renderer[] lamps = new Renderer[0];
        [SerializeField] private Light flash;
        [SerializeField] private float blindSeconds = 9f;
        [SerializeField] private float cooldown = 40f;
        [SerializeField] private float stockDelta = -2f;

        private float usedAt = -1000f;
        private bool shining = true;
        private float flashIntensity;

        public void Configure(Renderer[] lampRenderers, Light flashLight)
        {
            lamps = lampRenderers;
            flash = flashLight;
        }

        private void Start()
        {
            flashIntensity = flash.intensity;
            Shine(false);
        }

        public override bool TryUse()
        {
            BroadcastStudio studio = BroadcastStudio.Instance;
            if (studio == null) return false;
            if (Time.time < usedAt + cooldown)
            {
                PlayerController.Notify(Loc.F("The lights are cooling down: {0} s", Mathf.CeilToInt(usedAt + cooldown - Time.time)));
                return false;
            }
            usedAt = Time.time;

            int speakers = 0;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (!studio.Contains(npc.transform.position)) continue;
                npc.Blind(blindSeconds);
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;
                npc.Gesture(NpcGesture.Facepalm, 3f);
                if (speakers < 4) npc.Say(Shouts[speakers++], 2.6f);
            }

            GameEvents.RaisePrankPerformed(PrankIds.StudioLights);
            GameEvents.RaisePrankScored(stockDelta, "LIGHTS, CAMERA, AAAH!");
            return true;
        }

        private void Update()
        {
            float since = Time.time - usedAt;
            Shine(since < blindSeconds);
            if (shining) flash.intensity = flashIntensity * Mathf.Clamp01((blindSeconds - since) / 1.5f);
        }

        private void Shine(bool on)
        {
            if (shining == on) return;
            shining = on;
            flash.enabled = on;
            foreach (Renderer r in lamps) r.material.color = on ? FlashColor : IdleColor;
        }
    }
}
