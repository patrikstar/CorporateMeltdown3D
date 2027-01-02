using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Server rack. A tap without an item pulls out a cable. The staff complain, the stock falls, and the boss
    /// goes to see what happened. Available again after cooldown seconds.
    /// </summary>
    public class ServerRackTarget : PrankTarget
    {
        [SerializeField] private float cooldown = 25f;
        [SerializeField] private float complainRadius = 14f;
        [SerializeField] private float stockDelta = -4f;

        private static readonly string[] Complaints =
        {
            "My computer died!",
            "Is the network down?!",
            "I lost my report!",
            "Who touched the server?",
            "Not again..."
        };

        private float nextUse;

        public override bool TryUse()
        {
            if (Time.time < nextUse) return false;
            nextUse = Time.time + cooldown;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;

                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > complainRadius) continue;

                npc.Say(Complaints[Random.Range(0, Complaints.Length)], 2.8f);
                npc.Gesture(NpcGesture.Facepalm, 2.4f);
            }

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.name == "Boss")
                {
                    npc.CallTo(transform.position + new Vector3(-0.5f, 0f, 1.8f));
                    npc.Say("Who broke the network?!", 3f);
                }
            }

            GameEvents.RaisePrankPerformed(PrankIds.ServerCable);
            GameEvents.RaisePrankScored(stockDelta, "NETWORK DOWN!");
            return true;
        }
    }
}
