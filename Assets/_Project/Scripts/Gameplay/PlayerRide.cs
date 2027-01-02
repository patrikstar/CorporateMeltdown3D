using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// What the player rides: a vehicle or the baggage belt. A tap on the object: the player walks up and gets
    /// on. While riding, this object moves the player, and screen taps come to HandleTap.
    /// </summary>
    public abstract class PlayerRide : PrankTarget
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>The riding player is not visible.</summary>
        public virtual bool HidesPlayer => false;

        public abstract void HandleTap(Vector2 screenPosition);

        /// <summary>
        /// A place to get off: on the NavMesh near wanted and not behind a wall as seen from the from point. Its own colliders do
        /// not count as a wall.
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
