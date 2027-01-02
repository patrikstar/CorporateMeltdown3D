using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A pallet with boxes for the forklift. It stands and blocks the way, rides on the forks, or breaks apart
    /// when thrown and knocks people down. Some time after a throw a new one appears in the original place. It
    /// can stand on the top shelf of a rack: the forks rise to it and pull it out into the aisle.
    /// </summary>
    public class CargoPallet : MonoBehaviour
    {
        private enum State { Standing, Carried, Thrown }

        public static readonly List<CargoPallet> All = new List<CargoPallet>();

        private const float SlideSpeed = 3f;        // the pallet is pulled to the mast instead of jumping
        private const float TurnSpeed = 240f;
        private const float DropSpeed = 1.5f;
        private const float FlightSeconds = 0.8f;
        private const float LandAt = 0.6f;          // fraction of the flight during which the boxes already hit people
        private const float HitRadius = 2.1f;
        private const float StunSeconds = 3.5f;
        private const float RestockClearance = 2.5f;

        [SerializeField] private Transform[] boxes = new Transform[0];
        [SerializeField] private Collider solid;
        [SerializeField] private NavMeshObstacle obstacle;
        [SerializeField] private Collider rack;
        [SerializeField] private float restockSeconds = 40f;
        [SerializeField] private float stockDelta = -2f;
        [SerializeField] private float damageShare = 0.5f;

        private State state;
        private bool onRack;
        private Transform homeParent;
        private Vector3 home;
        private Quaternion homeTurn;
        private Vector3[] boxHome;
        private Vector3[] from, to;
        private Quaternion[] fromTurn;
        private float carriedYaw;
        private float thrownAt;
        private bool landed;
        private Vector3 landing;

        public bool CanLift => state == State.Standing;
        public bool IsThrown => state == State.Thrown;

        /// <summary>The rack whose shelf the pallet is on now, or null.</summary>
        public Collider Rack => onRack ? rack : null;

        public void Configure(Transform[] cargo, Collider body, NavMeshObstacle standingObstacle, Collider homeRack)
        {
            rack = homeRack;
            boxes = cargo;
            solid = body;
            obstacle = standingObstacle;
        }

        private void Awake()
        {
            homeParent = transform.parent;
            home = transform.position;
            homeTurn = transform.rotation;
            int n = boxes.Length;
            boxHome = new Vector3[n];
            from = new Vector3[n];
            to = new Vector3[n];
            fromTurn = new Quaternion[n];
            for (int i = 0; i < n; i++) boxHome[i] = boxes[i].localPosition;
            PutHome();
        }

        /// <summary>On a shelf the pallet blocks neither people nor vehicles: the rack itself stops them.</summary>
        private void PutHome()
        {
            state = State.Standing;
            onRack = rack != null;
            solid.enabled = !onRack;
            SetObstacle(!onRack);
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        public void SetObstacle(bool on)
        {
            if (obstacle != null) obstacle.enabled = on;
        }

        // ---------- forks ----------

        public void Lift(Transform vehicle)
        {
            state = State.Carried;
            onRack = false;
            solid.enabled = true;
            SetObstacle(false);
            transform.SetParent(vehicle, true);

            // A square load can be taken from any side: turn to the nearest one.
            carriedYaw = Mathf.Round(transform.localEulerAngles.y / 90f) * 90f;
        }

        /// <summary>
        /// Stay on the forks. point: place of the load in vehicle coordinates. true when the load is at the
        /// mast.
        /// </summary>
        public bool Carry(Vector3 point)
        {
            Vector3 p = transform.localPosition;
            Vector3 flat = Vector3.MoveTowards(new Vector3(p.x, 0f, p.z), new Vector3(point.x, 0f, point.z), SlideSpeed * Time.deltaTime);
            transform.localPosition = new Vector3(flat.x, point.y, flat.z);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.Euler(0f, carriedYaw, 0f), TurnSpeed * Time.deltaTime);
            return Mathf.Abs(flat.x - point.x) + Mathf.Abs(flat.z - point.z) < 0.01f;
        }

        public void SetDown()
        {
            state = State.Standing;
            transform.SetParent(homeParent, true);
            SetObstacle(true);
        }

        /// <summary>Throw on the move: the boxes fly in the direction of the vehicle.</summary>
        public void Throw(Vector3 velocity)
        {
            state = State.Thrown;
            thrownAt = Time.time;
            landed = false;
            solid.enabled = false;
            SetObstacle(false);
            transform.SetParent(homeParent, true);

            velocity.y = 0f;
            Vector3 dir = velocity.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Vector3 origin = transform.position;
            origin.y = 0f;
            float range = 1.2f + velocity.magnitude * 0.45f;
            landing = ClampToWall(origin, origin + dir * range);
            for (int i = 0; i < boxes.Length; i++)
            {
                from[i] = boxes[i].position;
                fromTurn[i] = boxes[i].rotation;
                Vector3 p = ClampToWall(origin, origin + dir * (range + Random.Range(-1.3f, 1.3f)) + side * Random.Range(-1.4f, 1.4f));
                p.y = boxes[i].lossyScale.y * 0.5f;
                to[i] = p;
            }
        }

        /// <summary>A box does not fly past a wall: it lands in front of it.</summary>
        private static Vector3 ClampToWall(Vector3 origin, Vector3 target)
        {
            Vector3 start = origin + Vector3.up * 0.4f;
            Vector3 d = target - origin;
            d.y = 0f;
            if (Physics.Raycast(start, d.normalized, out RaycastHit wall, d.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore))
                return origin + d.normalized * Mathf.Max(0f, wall.distance - 0.3f);
            return target;
        }

        // ---------- flight and the new pallet ----------

        private void Update()
        {
            if (state == State.Standing)
            {
                // Set down from the height of the forks: it lowers to the floor.
                Vector3 p = transform.position;
                if (onRack || p.y <= 0f) return;
                p.y = Mathf.MoveTowards(p.y, 0f, DropSpeed * Time.deltaTime);
                transform.position = p;
                return;
            }
            if (state != State.Thrown) return;

            float t = Time.time - thrownAt;
            if (t >= restockSeconds)
            {
                if (landed && IsHomeClear()) Restock();
                return;
            }

            float k = Mathf.Clamp01(t / FlightSeconds);
            Vector3 body = transform.position;
            body.y = Mathf.MoveTowards(body.y, 0f, DropSpeed * Time.deltaTime);
            transform.position = body;
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].position = Vector3.Lerp(from[i], to[i], k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (0.5f + 0.2f * (i % 3)));
                boxes[i].rotation = Quaternion.Slerp(fromTurn[i], Quaternion.Euler(0f, i * 53f, 0f), k) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 140f, 0f, 0f);
            }
            if (!landed && k >= LandAt) Land();
        }

        private void Land()
        {
            landed = true;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float delta = stockDelta;
            int victims = 0;
            foreach (NpcController npc in new List<NpcController>(NpcController.All))
            {
                if (npc.State == NpcState.Stunned || npc.State == NpcState.Alerted) continue;
                if (Flat(npc.transform.position, landing) > HitRadius) continue;

                npc.Slip(StunSeconds);
                if (npc.State != NpcState.Stunned) continue; // not ready to fall yet
                delta += npc.SlipStockDelta * damageShare;
                victims++;
            }

            GameEvents.RaisePrankPerformed(PrankIds.Cargo);
            Crash.Noise(landing);
            GameEvents.RaisePrankScored(delta, victims > 0 ? "SPECIAL DELIVERY!" : "GOODS DAMAGED!");
        }

        /// <summary>Nobody is in the original place who would get stuck in the new pallet.</summary>
        private bool IsHomeClear()
        {
            foreach (Collider c in Physics.OverlapSphere(home, RestockClearance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<DriveableVehicle>() != null) return false;
                CargoPallet other = c.GetComponentInParent<CargoPallet>();
                if (other != null && other != this && Flat(other.transform.position, home) < 1.6f) return false;
            }

            PlayerController player = PlayerController.Instance;
            return player == null || Flat(player.transform.position, home) > RestockClearance;
        }

        private void Restock()
        {
            transform.SetPositionAndRotation(home, homeTurn);
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].localPosition = boxHome[i];
                boxes[i].localRotation = Quaternion.identity;
            }
            PutHome();
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }
    }
}
