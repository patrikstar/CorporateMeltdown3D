using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    public static class AgentUtil
    {
        /// <summary>
        /// Включает NavMeshAgent и при необходимости ставит его на ближайшую точку NavMesh.
        /// </summary>
        public static bool Activate(NavMeshAgent agent)
        {
            agent.enabled = true;

            if (!agent.isOnNavMesh &&
                NavMesh.SamplePosition(agent.transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }

            return agent.isOnNavMesh;
        }
    }
}
