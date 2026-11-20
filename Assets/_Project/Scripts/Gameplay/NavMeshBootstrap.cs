using Unity.AI.Navigation;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Печёт NavMesh при старте сцены по коллайдерам (стены, мебель, пол).
    /// Запекание идёт в Start с самым ранним порядком: к этому моменту у всех объектов уже выполнился OnEnable.
    /// Агенты в сцене выключены и включаются в своём Start, уже после этого запекания.
    /// На время запекания коллайдеры дверных створок выключаются: через двери всегда можно пройти.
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
            foreach (AutoDoor door in FindObjectsByType<AutoDoor>(FindObjectsSortMode.None))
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
