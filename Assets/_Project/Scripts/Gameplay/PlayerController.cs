using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Управление игроком тапами:
    /// - тап по слоту инвентаря выбирает предмет;
    /// - предмет выбран: тап по полу, игрок идёт туда и кладёт предмет;
    /// - предмета нет: тап по предмету, игрок идёт и подбирает; тап по полу, игрок просто идёт.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerController : MonoBehaviour
    {
        private enum Pending { None, Pickup, Place }

        [SerializeField] private float maxSampleDistance = 2f;
        [SerializeField] private float pickupReach = 1.9f;
        [SerializeField] private Material peelMaterial;

        private NavMeshAgent agent;
        private Camera cam;
        private bool frozen;

        private Pending pending;
        private Pickup pendingPickup;
        private Vector3 placePoint;

        public void Configure(Material peel)
        {
            peelMaterial = peel;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        private void Start()
        {
            AgentUtil.Activate(agent);
        }

        private void OnEnable()
        {
            GameInput.Tapped += OnTapped;
            AutoDoor.Actors.Add(transform);
        }

        private void OnDisable()
        {
            GameInput.Tapped -= OnTapped;
            AutoDoor.Actors.Remove(transform);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            {
                if (!frozen && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    frozen = true;
                }
                return;
            }

            if (!agent.isOnNavMesh) return;

            if (pending == Pending.Pickup)
            {
                if (pendingPickup == null || !pendingPickup.IsAvailable)
                {
                    pending = Pending.None;
                }
                else
                {
                    Vector3 d = pendingPickup.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude <= pickupReach)
                    {
                        if (Inventory.Instance != null && Inventory.Instance.Add(pendingPickup.Kind))
                            pendingPickup.Collect();

                        agent.ResetPath();
                        pending = Pending.None;
                        pendingPickup = null;
                    }
                }
            }
            else if (pending == Pending.Place)
            {
                if (!agent.pathPending && agent.remainingDistance <= 0.3f)
                {
                    BananaPeelTrap.Spawn(placePoint, peelMaterial);
                    if (Inventory.Instance != null) Inventory.Instance.ConsumeSelected();

                    agent.ResetPath();
                    pending = Pending.None;
                }
            }
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            Inventory inventory = Inventory.Instance;
            if (inventory != null && inventory.TryHandleTap(screenPosition)) return;

            if (!agent.enabled || !agent.isOnNavMesh) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPosition);

            // Предмет в руке: тап по полу кладёт его.
            if (inventory != null && inventory.HasSelection)
            {
                if (TryFloorPoint(ray, out Vector3 floorPoint))
                {
                    placePoint = floorPoint;
                    pending = Pending.Place;
                    pendingPickup = null;
                    agent.SetDestination(floorPoint);
                }
                return;
            }

            // Тап по предмету: идём и подбираем.
            Pickup pickup = FindPickup(ray);
            if (pickup != null)
            {
                Vector3 p = pickup.transform.position;
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                {
                    pending = Pending.Pickup;
                    pendingPickup = pickup;
                    agent.SetDestination(hit.position);
                }
                return;
            }

            // Просто идём.
            if (TryFloorPoint(ray, out Vector3 point))
            {
                pending = Pending.None;
                pendingPickup = null;
                agent.SetDestination(point);
            }
        }

        private bool TryFloorPoint(Ray ray, out Vector3 navPoint)
        {
            navPoint = default;
            var floor = new Plane(Vector3.up, Vector3.zero);
            if (!floor.Raycast(ray, out float enter)) return false;

            Vector3 point = ray.GetPoint(enter);
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, maxSampleDistance, NavMesh.AllAreas)) return false;

            navPoint = hit.position;
            return true;
        }

        private static Pickup FindPickup(Ray ray)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, ~0, QueryTriggerInteraction.Collide);
            Pickup best = null;
            float bestDistance = float.MaxValue;

            foreach (RaycastHit h in hits)
            {
                Pickup p = h.collider.GetComponentInParent<Pickup>();
                if (p != null && h.distance < bestDistance)
                {
                    best = p;
                    bestDistance = h.distance;
                }
            }
            return best;
        }
    }
}
