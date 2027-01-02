using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A peel on the floor. An NPC who steps on it falls, the company's stock drops, the peel disappears.
    /// </summary>
    public class BananaPeelTrap : MonoBehaviour
    {
        [SerializeField] private float triggerRadius = 0.7f;
        [SerializeField] private float stunSeconds = 4f;

        /// <summary>A peel was put on the floor (the tutorial needs this).</summary>
        public static event System.Action Placed;

        public static BananaPeelTrap Spawn(Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BananaPeel";
            go.transform.position = position + Vector3.up * 0.03f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = new Vector3(0.6f, 0.05f, 0.35f);
            if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Destroy(go.GetComponent<Collider>());
            var trap = go.AddComponent<BananaPeelTrap>();
            Placed?.Invoke();
            return trap;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;

                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > triggerRadius) continue;

                npc.Slip(stunSeconds);
                GameEvents.RaisePrankPerformed(PrankIds.Banana);
                GameEvents.RaisePrankScored(npc.SlipStockDelta, npc.SlipLabel);
                Destroy(gameObject);
                return;
            }
        }
    }
}
