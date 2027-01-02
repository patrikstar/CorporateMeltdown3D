using Unity.AI.Navigation;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Bakes the NavMesh from colliders (walls, furniture, floor) when the scene starts. It runs in Start with
    /// the earliest order: by then OnEnable has run on every object. Agents in the scene are disabled and turn
    /// on in their own Start, after the bake. Door leaf colliders are disabled while baking: doors can always
    /// be walked through.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class NavMeshBootstrap : MonoBehaviour
    {
        [SerializeField] private NavMeshSurface surface;

        public void Configure(NavMeshSurface navMeshSurface)
        {
            surface = navMeshSurface;
        }

        private void Start()
        {
            if (surface == null) return;

            var disabled = new System.Collections.Generic.List<Collider>();
            foreach (AutoDoor door in FindObjectsByType<AutoDoor>())
            {
                foreach (Collider c in door.GetComponentsInChildren<Collider>())
                {
                    if (!c.enabled) continue;
                    c.enabled = false;
                    disabled.Add(c);
                }
            }

            surface.BuildNavMesh();

            foreach (Collider c in disabled) c.enabled = true;
        }
    }
}
