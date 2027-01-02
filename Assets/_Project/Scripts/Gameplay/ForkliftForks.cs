using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Forklift forks. The LIFT button appears in front of a pallet. With a load: THROW at speed (the boxes fly
    /// forward), SET DOWN when standing (the pallet blocks the way). A raised load hides the driver from those
    /// in front. The forks take a pallet from a rack shelf by themselves: they rise to it and pull it in, then
    /// the player has to back up. Hitting a loose stack knocks it over.
    /// </summary>
    [RequireComponent(typeof(DriveableVehicle))]
    public class ForkliftForks : MonoBehaviour, IVehicleTool
    {
        public const float LoweredY = -0.1f;

        private const float RaisedY = 0.35f;
        private const float LiftSpeed = 1.1f;
        private const float DeckOnForks = 0.105f;    // how much higher the pallet is than the carriage
        private const float LoadedSpeed = 0.85f;
        private const float GrabAhead = 2.5f;        // a pallet further than this from the vehicle centre is out of reach
        private const float GrabAside = 0.8f;
        private const float ShelfAside = 1.2f;       // there is one pallet per rack shelf, it cannot be missed
        private const float RackAngle = 30f;         // the vehicle must face the rack almost straight
        private const float ReachSlack = 0.3f;       // the vehicle moved further than this while the forks were rising: cancel
        private const float StackRamSpeed = 2.5f;

        private static readonly Vector2 EmptyFront = new Vector2(0.35f, 0.2f);
        private static readonly Vector2 LoadedFront = new Vector2(0.6f, 0.7f);
        private static readonly Collider[] Hits = new Collider[24];

        [SerializeField] private Transform carriage;
        [SerializeField] private float loadAhead = 1.22f; // centre of the load from the centre of the vehicle

        private DriveableVehicle vehicle;
        private CargoPallet load;
        private CargoPallet released; // just set down: the forks are still under it
        private CargoPallet near;
        private CargoPallet reaching; // on a shelf, the forks are rising to it
        private Vector3 reachFrom;
        private Collider openRack;    // the rack the load has not left yet
        private bool settled = true;  // the load is at the mast, the forks may go down
        private bool noticed;

        public bool IsLoaded => load != null;
        public float SpeedFactor => load != null ? LoadedSpeed : 1f;
        public Vector2 Front => load != null ? LoadedFront : EmptyFront;

        public string ButtonText
        {
            get
            {
                if (reaching != null || openRack != null) return null;
                if (load != null) return CanThrow ? "THROW" : "SET DOWN";
                return near != null ? "LIFT" : null;
            }
        }

        private bool CanThrow => vehicle.Speed >= Crash.MinSpeed;
        private Vector3 LoadPoint => new Vector3(0f, carriage.localPosition.y + DeckOnForks, loadAhead);

        public void Configure(Transform forks)
        {
            carriage = forks;
        }

        private void Awake()
        {
            vehicle = GetComponent<DriveableVehicle>();
        }

        private void Update()
        {
            Vector3 p = carriage.localPosition;
            float y = LoweredY;
            if (reaching != null) y = reaching.transform.position.y - DeckOnForks;
            else if (load != null) y = settled && openRack == null ? RaisedY : Mathf.Max(p.y, RaisedY);
            p.y = Mathf.MoveTowards(p.y, y, LiftSpeed * Time.deltaTime);
            carriage.localPosition = p;

            if (reaching != null) UpdateReach(Mathf.Approximately(p.y, y));
            if (load != null) settled = load.Carry(LoadPoint);
        }

        private void UpdateReach(bool atShelf)
        {
            if (!vehicle.IsDriven || Vector3.Distance(transform.position, reachFrom) > ReachSlack)
            {
                reaching = null;
                return;
            }
            if (!atShelf) return;

            openRack = reaching.Rack;
            Take(reaching);
            reaching = null;
            PlayerController.Notify("Got it! Now back out");
        }

        private void Take(CargoPallet pallet)
        {
            load = pallet;
            near = null;
            released = null;
            settled = false;
            load.Lift(transform);
        }

        public void OnDriven(bool driven)
        {
            near = null;
            if (load != null) load.SetObstacle(!driven);
            if (!driven || noticed) return;

            noticed = true;
            foreach (NpcController npc in NpcController.All)
            {
                if (npc.Role != NpcRole.Driver || npc.State == NpcState.Stunned) continue;
                npc.Say("Hey! You need a license for that!", 2.8f);
                break;
            }
        }

        public void Press()
        {
            if (reaching != null || openRack != null) return;
            if (load != null)
            {
                CargoPallet cargo = load;
                load = null;
                released = cargo;
                if (CanThrow) cargo.Throw(vehicle.Velocity);
                else cargo.SetDown();
                return;
            }

            if (near == null) return;
            if (!HasRoomFor(near))
            {
                PlayerController.Notify("No room to lift it from here");
                return;
            }
            if (near.Rack == null)
            {
                Take(near);
                return;
            }
            reaching = near;
            reachFrom = transform.position;
            near = null;
        }

        public void AfterMove(Vector3 velocity)
        {
            if (released != null && !Overlaps(released)) released = null;
            if (openRack != null && !TouchesRack()) openRack = null;
            near = load == null && reaching == null ? FindPallet() : null;
        }

        public void OnBump(Vector3 velocity)
        {
            if (velocity.magnitude < StackRamSpeed || Vector3.Dot(velocity, transform.forward) <= 0f) return;

            Vector3 nose = transform.position + transform.forward * (vehicle.HalfSize.y + Front.y) + Vector3.up * 0.6f;
            int n = Physics.OverlapSphereNonAlloc(nose, 0.7f, Hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                LooseStackTarget stack = Hits[i].GetComponentInParent<LooseStackTarget>();
                if (stack == null || !stack.IsStanding) continue;
                stack.TryUse();
                return;
            }
        }

        /// <summary>
        /// A pallet that was set down is still on the forks: the vehicle can back out from under it but not go
        /// forward. The same with a rack until the load has left it.
        /// </summary>
        public bool Owns(Collider other)
        {
            if (openRack != null && other == openRack) return vehicle.Speed <= 0f;
            CargoPallet pallet = other.GetComponentInParent<CargoPallet>();
            return pallet != null && (pallet == load || (pallet == released && vehicle.Speed <= 0f));
        }

        private CargoPallet FindPallet()
        {
            CargoPallet best = null;
            float bestAhead = GrabAhead;
            foreach (CargoPallet p in CargoPallet.All)
            {
                if (!p.CanLift) continue;
                Vector3 d = Local(p);
                if (d.z <= 0f || d.z > bestAhead || Mathf.Abs(d.x) > (p.Rack != null ? ShelfAside : GrabAside)) continue;
                if (p.Rack != null && !FacesShelf(p)) continue;
                best = p;
                bestAhead = d.z;
            }
            return best;
        }

        private bool FacesShelf(CargoPallet p)
        {
            return Mathf.Abs(Vector3.Dot(transform.forward, p.transform.forward)) >= Mathf.Cos(RackAngle * Mathf.Deg2Rad);
        }

        private bool Overlaps(CargoPallet p)
        {
            Vector3 d = Local(p);
            return p.CanLift && Mathf.Abs(d.x) < 1.2f && d.z > 0f && d.z < vehicle.HalfSize.y + EmptyFront.y + 0.8f;
        }

        private Vector3 Local(CargoPallet p)
        {
            return Quaternion.Inverse(transform.rotation) * (p.transform.position - transform.position);
        }

        /// <summary>A raised load must not end up inside a wall: the vehicle could not move.</summary>
        private bool HasRoomFor(CargoPallet pallet)
        {
            int n = FindAroundLoad();
            for (int i = 0; i < n; i++)
            {
                Collider c = Hits[i];
                if (c == pallet.Rack || c.transform.IsChildOf(transform) || c.transform.IsChildOf(pallet.transform)) continue;
                if (c.GetComponentInParent<AutoDoor>() == null) return false;
            }
            return true;
        }

        private bool TouchesRack()
        {
            int n = FindAroundLoad();
            for (int i = 0; i < n; i++)
                if (Hits[i] == openRack) return true;
            return false;
        }

        /// <summary>What is in the way of the load. Puts it into Hits.</summary>
        private int FindAroundLoad()
        {
            Vector3 center = transform.position + transform.forward * (vehicle.HalfSize.y + LoadedFront.y * 0.5f) + Vector3.up * 0.55f;
            var size = new Vector3(LoadedFront.x, 0.3f, LoadedFront.y * 0.5f);
            return Physics.OverlapBoxNonAlloc(center, size, Hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
