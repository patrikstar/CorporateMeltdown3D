using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Лужа с табличкой «Wet floor». Любой NPC, наступивший на неё, скользит и падает.
    /// Лужа выдерживает две жертвы, один и тот же NPC дважды не падает.
    /// </summary>
    public class WetFloorTrap : MonoBehaviour
    {
        [SerializeField] private float triggerRadius = 0.95f;
        [SerializeField] private float stunSeconds = 3.5f;
        [SerializeField] private int usesLeft = 2;

        private readonly HashSet<NpcController> victims = new HashSet<NpcController>();

        public static WetFloorTrap Spawn(Vector3 position, Material puddle, Material sign)
        {
            var root = new GameObject("WetFloor");
            root.transform.position = position;

            GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pool.name = "Puddle";
            pool.transform.SetParent(root.transform, false);
            pool.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            pool.transform.localScale = new Vector3(1.8f, 0.01f, 1.8f);
            if (puddle != null) pool.GetComponent<MeshRenderer>().sharedMaterial = puddle;
            Destroy(pool.GetComponent<Collider>());

            for (int i = 0; i < 2; i++)
            {
                GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leaf.name = "SignLeaf";
                leaf.transform.SetParent(root.transform, false);
                leaf.transform.localPosition = new Vector3(0f, 0.27f, i == 0 ? -0.07f : 0.07f);
                leaf.transform.localRotation = Quaternion.Euler(i == 0 ? 12f : -12f, 0f, 0f);
                leaf.transform.localScale = new Vector3(0.36f, 0.5f, 0.03f);
                if (sign != null) leaf.GetComponent<MeshRenderer>().sharedMaterial = sign;
                Destroy(leaf.GetComponent<Collider>());
            }

            return root.AddComponent<WetFloorTrap>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;
                if (victims.Contains(npc)) continue;

                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > triggerRadius) continue;

                victims.Add(npc);
                npc.Slip(stunSeconds);
                GameEvents.RaisePrankPerformed(PrankIds.WetFloor);
                GameEvents.RaisePrankScored(npc.SlipStockDelta, npc.SlipLabel);

                usesLeft--;
                if (usesLeft <= 0)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
}
