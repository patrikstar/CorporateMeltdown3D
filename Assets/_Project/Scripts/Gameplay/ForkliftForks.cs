using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Вилы погрузчика. Перед паллетой появляется кнопка LIFT. С грузом: на скорости THROW (коробки летят вперёд),
    /// на месте SET DOWN (паллета перегораживает проход). Поднятый груз закрывает водителя от тех, кто впереди.
    /// Удар о шаткий штабель роняет его.
    /// </summary>
    [RequireComponent(typeof(DriveableVehicle))]
    public class ForkliftForks : MonoBehaviour, IVehicleTool
    {
        public const float LoweredY = -0.1f;

        private const float RaisedY = 0.35f;
        private const float LiftSpeed = 1.1f;
        private const float DeckOnForks = 0.105f;    // на сколько паллета выше каретки
        private const float LoadedSpeed = 0.85f;
        private const float GrabAhead = 2.5f;        // дальше этого от центра машины паллету не достать
        private const float GrabAside = 0.8f;
        private const float StackRamSpeed = 2.5f;

        private static readonly Vector2 EmptyFront = new Vector2(0.35f, 0.2f);
        private static readonly Vector2 LoadedFront = new Vector2(0.6f, 0.7f);
        private static readonly Collider[] Hits = new Collider[24];

        [SerializeField] private Transform carriage;
        [SerializeField] private float loadAhead = 1.22f; // центр груза от центра машины

        private DriveableVehicle vehicle;
        private CargoPallet load;
        private CargoPallet released; // только что поставлена: вилы ещё под ней
        private CargoPallet near;
        private bool noticed;

        public bool IsLoaded => load != null;
        public float SpeedFactor => load != null ? LoadedSpeed : 1f;
        public Vector2 Front => load != null ? LoadedFront : EmptyFront;

        public string ButtonText
        {
            get
            {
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
            p.y = Mathf.MoveTowards(p.y, load != null ? RaisedY : LoweredY, LiftSpeed * Time.deltaTime);
            carriage.localPosition = p;
            if (load != null) load.Carry(LoadPoint);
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
            load = near;
            near = null;
            released = null;
            load.Lift(transform);
        }

        public void AfterMove(Vector3 velocity)
        {
            if (released != null && !Overlaps(released)) released = null;
            near = load == null ? FindPallet() : null;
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

        /// <summary>Поставленная паллета ещё на вилах: назад из-под неё выехать можно, вперёд нельзя.</summary>
        public bool Owns(Collider other)
        {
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
                if (d.z <= 0f || d.z > bestAhead || Mathf.Abs(d.x) > GrabAside) continue;
                best = p;
                bestAhead = d.z;
            }
            return best;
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

        /// <summary>Поднятый груз не должен оказаться в стене: машина не смогла бы сдвинуться.</summary>
        private bool HasRoomFor(CargoPallet pallet)
        {
            Vector2 half = vehicle.HalfSize;
            Vector3 center = transform.position + transform.forward * (half.y + LoadedFront.y * 0.5f) + Vector3.up * 0.55f;
            var size = new Vector3(LoadedFront.x, 0.3f, LoadedFront.y * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(center, size, Hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = Hits[i];
                if (c.transform.IsChildOf(transform) || c.transform.IsChildOf(pallet.transform)) continue;
                if (c.GetComponentInParent<AutoDoor>() == null) return false;
            }
            return true;
        }
    }
}
