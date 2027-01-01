using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// То, на чём игрок едет: транспорт или багажная лента. Тап по объекту: игрок подходит и садится.
    /// Пока он едет, его двигает этот объект, а тапы по экрану приходят в HandleTap.
    /// </summary>
    public abstract class PlayerRide : PrankTarget
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>Едущего игрока не видно.</summary>
        public virtual bool HidesPlayer => false;

        public abstract void HandleTap(Vector2 screenPosition);

        /// <summary>
        /// Место, куда можно слезть: на NavMesh рядом с wanted и не за стеной от from.
        /// Свои коллайдеры стеной не считаются.
        /// </summary>
        protected bool FindExit(Vector3 from, Vector3 wanted, out Vector3 point)
        {
            point = default;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 0.8f, NavMesh.AllAreas)) return false;
            point = hit.position;

            Vector3 a = new Vector3(from.x, 0.4f, from.z);
            Vector3 d = new Vector3(point.x, 0.4f, point.z) - a;
            int n = Physics.RaycastNonAlloc(a, d.normalized, Hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!Hits[i].transform.IsChildOf(transform)) return false;
            return true;
        }
    }
}
