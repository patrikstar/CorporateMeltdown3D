using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Controls the player with taps. A tap on an inventory slot selects an item. With a selected item, a tap
    /// on the floor makes the player go there and put it down. Without one, a tap on an item makes the player
    /// pick it up, and a tap on the floor just moves the player.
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
        private Seat seat;
        private PlayerRide ride;

        public static PlayerController Instance { get; private set; }

        public bool IsSeated => seat != null;
        public bool IsRiding => ride != null;

        /// <summary>The player is hidden (rides among suitcases): NPCs do not see them.</summary>
        public bool IsHidden => ride != null && ride.HidesPlayer;
        public Material TrapMaterial => peelMaterial;

        public void Configure(Material peel, Material wet)
        {
            peelMaterial = peel;
            wetMaterial = wet;
        }

        private void Awake()
        {
            Instance = this;
            agent = GetComponent<NavMeshAgent>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- sitting ----------

        /// <summary>Sit on a chair, sofa or bed. The agent is disabled while the player sits.</summary>
        public void Sit(Seat target)
        {
            if (target == null || seat == target) return;
            if (seat != null) Stand();

            pending = Pending.None;
            pendingPickup = null;
            pendingTarget = null;
            if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();

            seat = target;
            seat.Occupant = transform;
            agent.enabled = false;
            transform.SetPositionAndRotation(seat.SitPosition, Quaternion.Euler(0f, seat.Yaw, 0f));

            HumanoidAnimator anim = GetComponentInChildren<HumanoidAnimator>();
            if (anim != null) anim.SetSeated(true, seat.Kind == SeatKind.Chair);
        }

        /// <summary>Get up and enable navigation.</summary>
        public void Stand()
        {
            if (seat == null) return;

            Vector3 stand = seat.StandPosition;
            if (NavMesh.SamplePosition(stand, out NavMeshHit hit, 2f, NavMesh.AllAreas)) stand = hit.position;

            seat.Occupant = null;
            seat = null;

            transform.position = stand;
            agent.enabled = true;
            if (!agent.isOnNavMesh) agent.Warp(stand);

            HumanoidAnimator anim = GetComponentInChildren<HumanoidAnimator>();
            if (anim != null) anim.SetSeated(false);
        }

        // ---------- vehicles ----------

        /// <summary>
        /// Get on a vehicle or a belt. From then on the vehicle moves the player. lift: seat height above a
        /// regular chair.
        /// </summary>
        public bool Mount(PlayerRide target, float lift, bool handsOnWheel)
        {
            if (target == null || ride != null) return false;
            if (seat != null) Stand();

            pending = Pending.None;
            pendingPickup = null;
            pendingTarget = null;
            if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
            ride = target;

            HumanoidAnimator anim = GetComponentInChildren<HumanoidAnimator>();
            if (anim != null)
            {
                anim.SetSeated(true, handsOnWheel);
                anim.transform.localPosition += Vector3.up * lift;
            }
            return true;
        }

        /// <summary>Get off at a point on the NavMesh.</summary>
        public void Dismount(Vector3 point)
        {
            if (ride == null) return;
            ride = null;

            transform.position = point;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            agent.enabled = true;
            if (!agent.isOnNavMesh) agent.Warp(point);

            HumanoidAnimator anim = GetComponentInChildren<HumanoidAnimator>();
            if (anim != null) anim.SetSeated(false);
        }

        private static string notice;
        private static float noticeUntil;

        /// <summary>
        /// A short message in the middle of the screen (for example, "Someone is using this computer").
        /// </summary>
        public static void Notify(string text)
        {
            notice = Loc.T(text);
            noticeUntil = Time.unscaledTime + 2.4f;
        }

        private void DrawNotice()
        {
            if (string.IsNullOrEmpty(notice) || Time.unscaledTime > noticeUntil) return;

            float H = Screen.height;
            int fs = Mathf.RoundToInt(H * 0.034f);
            Vector2 size = UiKit.Measure(notice, fs);
            float w = size.x + fs * 1.4f;
            float h = fs * 1.7f;
            var r = new Rect((Screen.width - w) * 0.5f, H * 0.2f, w, h);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.9f), new Color(1f, 0.7f, 0.4f, 0.7f), 2f, h * 0.45f);
            UiKit.Text(r, notice, fs, new Color(1f, 0.85f, 0.6f));
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            DrawNotice();
            if (seat == null || HackTerminal.IsOpen) return;

            float H = Screen.height;
            int fs = Mathf.RoundToInt(H * 0.03f);
            string text = Loc.T(NpcController.All.Count > 0
                ? "Sitting: hidden from anyone behind you. Tap the floor to stand up."
                : "Tap the floor to stand up.");
            Vector2 size = UiKit.Measure(text, fs);
            float w = size.x + fs * 1.4f;
            float h = fs * 1.7f;
            var r = new Rect((Screen.width - w) * 0.5f, H * 0.74f, w, h);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(0.45f, 1f, 0.55f, 0.5f), 2f, h * 0.45f);
            UiKit.Text(r, text, fs, new Color(0.7f, 1f, 0.75f));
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
                        // TryUse can reset pendingTarget (for example, the player sat down), so use a local
                        // copy.
                        PrankTarget used = pendingTarget;
                        bool ok = used.TryUse();
                        if (ok && used.NeedsItem && Inventory.Instance != null)
                            Inventory.Instance.ConsumeSelected();

                        if (agent.enabled && agent.isOnNavMesh) agent.ResetPath();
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

            if (ride != null)
            {
                ride.HandleTap(screenPosition);
                return;
            }

            // Sitting player: a tap on their own seat does nothing, any other tap makes them get up first.
            if (seat != null)
            {
                if (cam == null) cam = Camera.main;
                if (cam == null) return;
                if (FindTarget(cam.ScreenPointToRay(screenPosition)) == seat) return;
                Stand();
            }

            if (!agent.enabled || !agent.isOnNavMesh) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPosition);

            // An item in hand.
            if (inventory != null && inventory.HasSelection)
            {
                ItemKind selectedKind = inventory.Selected;

                // An item for an object (salt for the coffee machine): a tap on the object.
                PrankTarget itemTarget = FindTarget(ray, t => t.Accepts(selectedKind));
                if (itemTarget != null)
                {
                    StartUse(itemTarget);
                    return;
                }

                // Traps are put on the floor.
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

                // An item that does not go on the floor: just walk, the selection stays.
                if (TryFloorPoint(ray, out Vector3 walkPoint))
                {
                    pending = Pending.None;
                    pendingTarget = null;
                    agent.SetDestination(walkPoint);
                }
                return;
            }

            // A tap on an item: go and pick it up.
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

            // A tap on an object without an item (server rack).
            PrankTarget target = FindTarget(ray, t => !t.NeedsItem);
            if (target != null)
            {
                StartUse(target);
                return;
            }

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

        // How much further than the nearest object a suitable one can be (boss's chair: the seat and the glue
        // target are close).
        private const float TargetDepth = 1.5f;

        /// <summary>
        /// The nearest object under the finger that meets the condition. Objects far behind it do not count.
        /// </summary>
        private static PrankTarget FindTarget(Ray ray, System.Predicate<PrankTarget> fits = null)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 200f, ~0, QueryTriggerInteraction.Collide);
            PrankTarget best = null;
            float bestDistance = float.MaxValue;
            float nearest = float.MaxValue;

            foreach (RaycastHit h in hits)
            {
                PrankTarget t = h.collider.GetComponentInParent<PrankTarget>();
                if (t == null) continue;

                nearest = Mathf.Min(nearest, h.distance);
                if (h.distance < bestDistance && (fits == null || fits(t)))
                {
                    best = t;
                    bestDistance = h.distance;
                }
            }
            return bestDistance <= nearest + TargetDepth ? best : null;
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
