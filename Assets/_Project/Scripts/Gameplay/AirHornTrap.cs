using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// An air horn under a seat. The first NPC who sits down falls from fright, everyone nearby jumps, and
    /// guards run to the sound.
    /// </summary>
    public class AirHornTrap : MonoBehaviour
    {
        private const float ScareRadius = 7f;
        private const float StunSeconds = 2.5f;
        private const float DeltaPerJump = -0.5f;
        private const int MaxPaidJumps = 6;

        private static readonly string[] ScaredLines = { "WHAT WAS THAT?!", "My heart!", "My coffee!!", "I'm awake! I'm awake!" };
        private static readonly HashSet<Seat> Armed = new HashSet<Seat>();

        private Seat seat;
        private Material ownMaterial;

        /// <summary>false if there is already a horn under this seat.</summary>
        public static bool Plant(Seat target, Material material)
        {
            if (Armed.Contains(target))
            {
                PlayerController.Notify("There is already a horn under this seat");
                return false;
            }

            GameObject can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            can.name = "AirHorn";
            can.transform.position = target.transform.position + target.transform.forward * 0.12f + Vector3.up * 0.14f;
            can.transform.localScale = new Vector3(0.14f, 0.13f, 0.14f);
            Destroy(can.GetComponent<Collider>());

            var trap = can.AddComponent<AirHornTrap>();
            trap.seat = target;
            if (material != null)
            {
                trap.ownMaterial = new Material(material) { color = new Color(0.9f, 0.15f, 0.12f) };
                can.GetComponent<MeshRenderer>().sharedMaterial = trap.ownMaterial;
            }
            Armed.Add(target);
            return true;
        }

        private void OnDestroy()
        {
            Armed.Remove(seat);
            if (ownMaterial != null) Destroy(ownMaterial);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (!npc.IsSeated || npc.State == NpcState.Stunned || Flat(npc) > 0.6f) continue;
                Honk(npc);
                return;
            }
        }

        private void Honk(NpcController victim)
        {
            victim.Slip(StunSeconds);
            victim.Say("AAAH!!", 2.4f);

            int jumps = 0;
            int speakers = 0;
            foreach (NpcController npc in new List<NpcController>(NpcController.All))
            {
                if (npc == victim || npc.Role == NpcRole.Driver || npc.State == NpcState.Stunned || Flat(npc) > ScareRadius) continue;
                npc.Hop();
                npc.Gesture(NpcGesture.HandsUp, 1.4f);
                jumps++;
                if (npc.Role != NpcRole.Guard && speakers < 2) npc.Say(ScaredLines[(jumps + speakers++) % ScaredLines.Length], 2.4f);
            }

            GameEvents.RaisePrankPerformed(PrankIds.AirHorn);
            GameEvents.RaiseAlarm(transform.position);
            GameEvents.RaisePrankScored(victim.SlipStockDelta + DeltaPerJump * Mathf.Min(jumps, MaxPaidJumps), "HOOOONK!");
            Destroy(gameObject);
        }

        private float Flat(NpcController npc)
        {
            Vector3 d = npc.transform.position - seat.transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
