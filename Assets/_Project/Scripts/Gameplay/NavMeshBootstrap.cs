using Unity.AI.Navigation;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Печёт NavMesh при старте сцены по коллайдерам (стены, мебель, пол).
    /// Агенты в сцене выключены и включаются в своём Start, уже после этого запекания.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class NavMeshBootstrap : MonoBehaviour
    {
        [SerializeField] private NavMeshSurface surface;

        public void Configure(NavMeshSurface navMeshSurface)
        {
            surface = navMeshSurface;
        }

        private void Awake()
        {
            if (surface != null) surface.BuildNavMesh();
        }
    }
}
