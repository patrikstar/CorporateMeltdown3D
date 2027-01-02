using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Coffee machine. The player adds salt, and the first NPC who stops by for coffee spits it out and falls.
    /// The indicator changes colour while the salt is inside.
    /// </summary>
    public class CoffeeMachineTarget : PrankTarget
    {
        [SerializeField] private float drinkRadius = 1.9f;
        [SerializeField] private float drinkDelay = 1.2f;
        [SerializeField] private float stunSeconds = 3.5f;
        [SerializeField] private Renderer indicator;

        private bool salted;
        private Color originalColor;
        private readonly Dictionary<NpcController, float> arrivedAt = new Dictionary<NpcController, float>();
        private readonly List<NpcController> stale = new List<NpcController>();

        public override bool NeedsItem => true;
        public override ItemKind RequiredItem => ItemKind.SaltShaker;

        public void Configure(Renderer indicatorRenderer)
        {
            indicator = indicatorRenderer;
        }

        private void Start()
        {
            if (indicator != null) originalColor = indicator.material.color;
        }

        public override bool TryUse()
        {
            if (salted) return false;
            salted = true;
            if (indicator != null) indicator.material.color = Color.white;
            return true;
        }

        private void Update()
        {
            if (!salted) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            stale.Clear();
            foreach (NpcController n in arrivedAt.Keys)
                if (n == null || n.State != NpcState.Waiting || Flat(n.transform.position) > drinkRadius) stale.Add(n);
            foreach (NpcController n in stale) arrivedAt.Remove(n);

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State != NpcState.Waiting || Flat(npc.transform.position) > drinkRadius) continue;

                if (!arrivedAt.TryGetValue(npc, out float t))
                {
                    arrivedAt[npc] = Time.time;
                    continue;
                }
                if (Time.time - t < drinkDelay) continue;

                npc.Slip(stunSeconds);
                npc.Say("BLEH! Who salted my coffee?!", 2.6f); // after Slip: it hides the speech bubble
                GameEvents.RaisePrankPerformed(PrankIds.SaltCoffee);
                GameEvents.RaisePrankScored(npc.SlipStockDelta, "SALTY COFFEE!");

                salted = false;
                if (indicator != null) indicator.material.color = originalColor;
                arrivedAt.Clear();
                return;
            }
        }

        private float Flat(Vector3 p)
        {
            Vector3 d = p - transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
