using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    public static class AgentUtil
    {
        /// <summary>Enables a NavMeshAgent and, if needed, puts it on the nearest NavMesh point.</summary>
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
