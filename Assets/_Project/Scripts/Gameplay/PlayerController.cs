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
        private enum Pending { None, Pickup, Place, UseTarget }

        [SerializeField] private float maxSampleDistance = 2f;
        [SerializeField] private float pickupReach = 1.9f;
        [SerializeField] private Material peelMaterial;
        [SerializeField] private Material wetMaterial;

        private NavMeshAgent agent;
        private Camera cam;
        private bool frozen;

        private Pending pending;
        private Pickup pendingPickup;
        private Vector3 placePoint;
        private ItemKind placeKind;
        private PrankTarget pendingTarget;

        public void Configure(Material peel, Material wet)
        {
            peelMaterial = peel;
            wetMaterial = wet;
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
                    if (placeKind == ItemKind.WetFloorSign) WetFloorTrap.Spawn(placePoint, wetMaterial, peelMaterial);
                    else BananaPeelTrap.Spawn(placePoint, peelMaterial);
                    if (Inventory.Instance != null) Inventory.Instance.ConsumeSelected();

                    agent.ResetPath();
                    pending = Pending.None;
                }
            }
            else if (pending == Pending.UseTarget)
            {
                if (pendingTarget == null)
                {
                    pending = Pending.None;
                }
                else
                {
                    Vector3 d = pendingTarget.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude <= pendingTarget.Reach)
                    {
                        bool used = pendingTarget.TryUse();
                        if (used && pendingTarget.NeedsItem && Inventory.Instance != null)
                            Inventory.Instance.ConsumeSelected();

                        agent.ResetPath();
                        pending = Pending.None;
                        pendingTarget = null;
                    }
                    else if (!agent.pathPending && agent.remainingDistance <= 0.3f)
                    {
                        pending = Pending.None;
                        pendingTarget = null;
                    }
                }
            }
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (PrankList.ConsumesTap(screenPosition)) return;

            Inventory inventory = Inventory.Instance;
            if (inventory != null && inventory.TryHandleTap(screenPosition)) return;

            if (!agent.enabled || !agent.isOnNavMesh) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPosition);

            // Предмет в руке.
            if (inventory != null && inventory.HasSelection)
            {
                ItemKind selectedKind = inventory.Selected;

                // Предмет для объекта (соль для кофемашины): тап по объекту.
                PrankTarget itemTarget = FindTarget(ray);
                if (itemTarget != null && itemTarget.NeedsItem && itemTarget.RequiredItem == selectedKind)
                {
                    StartUse(itemTarget);
                    return;
                }

                // Ловушки кладутся на пол.
                if (selectedKind == ItemKind.BananaPeel || selectedKind == ItemKind.WetFloorSign)
                {
                    if (TryFloorPoint(ray, out Vector3 floorPoint))
                    {
                        placePoint = floorPoint;
                        placeKind = selectedKind;
                        pending = Pending.Place;
                        pendingPickup = null;
                        pendingTarget = null;
                        agent.SetDestination(floorPoint);
                    }
                    return;
                }

                // Предмет, который кладётся не на пол: просто идём, выбор остаётся.
                if (TryFloorPoint(ray, out Vector3 walkPoint))
                {
                    pending = Pending.None;
                    pendingTarget = null;
                    agent.SetDestination(walkPoint);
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

            // Тап по объекту без предмета (серверная стойка).
            PrankTarget target = FindTarget(ray);
            if (target != null && !target.NeedsItem)
            {
                StartUse(target);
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

        private void StartUse(PrankTarget target)
        {
            Vector3 p = target.transform.position;
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return;

            pending = Pending.UseTarget;
            pendingTarget = target;
            pendingPickup = null;
            agent.SetDestination(hit.position);
        }

        private static PrankTarget FindTarget(Ray ray)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, ~0, QueryTriggerInteraction.Collide);
            PrankTarget best = null;
            float bestDistance = float.MaxValue;

            foreach (RaycastHit h in hits)
            {
                PrankTarget t = h.collider.GetComponentInParent<PrankTarget>();
                if (t != null && h.distance < bestDistance)
                {
                    best = t;
                    bestDistance = h.distance;
                }
            }
            return best;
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
