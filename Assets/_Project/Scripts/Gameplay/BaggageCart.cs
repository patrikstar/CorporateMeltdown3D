using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Багажная тележка. Стоит, едет за тягачом или катится сама после расцепки и сбивает всех на пути.
    /// </summary>
    public class BaggageCart : MonoBehaviour
    {
        private enum State { Parked, Hooked, Rolling }

        public static readonly List<BaggageCart> All = new List<BaggageCart>();
        public static readonly Vector2 HalfSize = new Vector2(0.5f, 0.85f);

        private const float HookReach = 1.15f;     // от центра тележки до крюка на любом конце
        private const float AxleBack = 0.5f;       // ось, вокруг которой тележка доворачивает за крюком
        private const float MaxFold = 80f;         // дальше состав не складывается
        private const float RollFriction = 1.2f;
        private const float SlackSpeed = 4f;
        private const float RehookPause = 2f;
        private const float GhostSeconds = 1f;     // сразу после расцепки тележка не цепляется за тягач

        [SerializeField] private NavMeshObstacle obstacle;
        [SerializeField] private Transform cargo;

        private static readonly Collider[] Overlaps = new Collider[16];

        private State state;
        private float rollSpeed;
        private float releasedAt = -100f;
        private float bumpedAt = -100f;
        private Vector3 slack; // на сколько дышло ещё не дотянуло до крюка
        private Vector3 cargoHome;

        public bool CanHook => state == State.Parked && Time.time > releasedAt + RehookPause;
        public bool IsRolling => state == State.Rolling;
        public Vector3 FrontHook => transform.position + transform.forward * HookReach;
        public Vector3 RearHook => transform.position - transform.forward * HookReach;

        public void Configure(NavMeshObstacle parkedObstacle, Transform bags)
        {
            obstacle = parkedObstacle;
            cargo = bags;
        }

        private void Awake()
        {
            if (cargo != null) cargoHome = cargo.localPosition;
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

        public void TurnAround()
        {
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + 180f, 0f);
        }

        /// <summary>Прицепить передним концом к крюку. Тележка подтягивается плавно, а не прыгает.</summary>
        public void Hook(Vector3 hook)
        {
            slack = FrontHook - hook;
            slack.y = 0f;
            state = State.Hooked;
            bumpedAt = Time.time;
            SetObstacle(false);
        }

        /// <summary>Отпустить. Со скоростью тележка катится вперёд, без скорости остаётся на месте.</summary>
        public void Release(float speed)
        {
            releasedAt = Time.time;
            if (speed < 0.5f) Park();
            else Roll(speed);
        }

        /// <summary>Тягач толкнул тележку носом: она укатывается в сторону удара.</summary>
        public void Push(Vector3 velocity)
        {
            velocity.y = 0f;
            if (state == State.Hooked || velocity.magnitude < 0.5f) return;

            // Тележка катится только вдоль себя, поэтому от удара разворачивается по ходу.
            transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            releasedAt = Time.time;
            bumpedAt = Time.time;
            Roll(Mathf.Max(rollSpeed, velocity.magnitude));
        }

        private void Roll(float speed)
        {
            state = State.Rolling;
            rollSpeed = speed;
            SetObstacle(false);
        }

        private void Park()
        {
            state = State.Parked;
            rollSpeed = 0f;
            SetObstacle(true);
        }

        /// <summary>Едет за крюком. leader: направление того, кто впереди. false, если упёрлась в стену.</summary>
        public bool Follow(Vector3 hook, Vector3 leader, Vector3 velocity)
        {
            slack = Vector3.MoveTowards(slack, Vector3.zero, SlackSpeed * Time.deltaTime);
            hook += slack;
            Vector3 axle = transform.position - transform.forward * AxleBack;
            Vector3 dir = hook - axle;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.forward;

            float fold = Vector3.SignedAngle(leader, dir, Vector3.up);
            if (Mathf.Abs(fold) > MaxFold) dir = Quaternion.Euler(0f, Mathf.Sign(fold) * MaxFold, 0f) * leader;

            Vector3 p = hook - dir * HookReach;
            p.y = transform.position.y;
            Quaternion r = Quaternion.LookRotation(dir, Vector3.up);

            // Угол можно немного срезать, застревает только середина тележки.
            if (Blocked(p, r, 0.55f, velocity)) return false;
            transform.SetPositionAndRotation(p, r);
            return true;
        }

        private void Update()
        {
            BounceCargo();
            if (state != State.Rolling) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            rollSpeed = Mathf.MoveTowards(rollSpeed, 0f, RollFriction * dt);
            Vector3 v = transform.forward * rollSpeed;
            Vector3 p = transform.position + v * dt;

            if (Blocked(p, transform.rotation, 0.9f, v))
            {
                if (rollSpeed > 2f)
                {
                    bumpedAt = Time.time;
                    Crash.Noise(transform.position);
                }
                Park();
                return;
            }

            transform.position = p;
            if (rollSpeed >= Crash.MinSpeed) Crash.Knock(transform, HalfSize, PrankIds.Carts, "RUNAWAY CART!");
            if (rollSpeed <= 0.05f) Park();
        }

        private bool Blocked(Vector3 position, Quaternion rotation, float scale, Vector3 velocity)
        {
            var half = new Vector3(HalfSize.x * scale, 0.25f, HalfSize.y * scale);
            int n = Physics.OverlapBoxNonAlloc(position + Vector3.up * 0.55f, half, Overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = Overlaps[i];
                if (c.transform.IsChildOf(transform) || c.GetComponentInParent<AutoDoor>() != null) continue;
                if (c.GetComponentInParent<BaggageCart>() != null) continue;
                if (c.GetComponentInParent<DriveableVehicle>() != null && (state == State.Hooked || Time.time < releasedAt + GhostSeconds)) continue;

                LuggagePile pile = c.GetComponentInParent<LuggagePile>();
                if (pile != null && pile.Hit(velocity)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Чемоданы подпрыгивают при сцепке и ударе.</summary>
        private void BounceCargo()
        {
            if (cargo == null) return;
            float k = (Time.time - bumpedAt) / 0.35f;
            cargo.localPosition = cargoHome + Vector3.up * (k >= 0f && k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.18f : 0f);
        }
    }
}
