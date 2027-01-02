using System.Collections.Generic;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Сцепка багажного тягача. Тележка цепляется сама, когда к ней подъезжает крюк. Кнопка UNHOOK отпускает весь состав,
    /// и тележки катятся дальше по прямой, сбивая людей.
    /// </summary>
    [RequireComponent(typeof(DriveableVehicle))]
    public class BaggageTrain : MonoBehaviour, IVehicleTool
    {
        private const int MaxCarts = 3;
        private const float HookDistance = 1.25f; // хватает, чтобы зацепить тележку, просто проехав мимо её дышла
        private const float CartDrag = 0.07f; // каждая тележка отнимает часть скорости

        [SerializeField] private float hitch = 1.2f; // крюк сзади тягача

        private readonly List<BaggageCart> carts = new List<BaggageCart>();
        private DriveableVehicle vehicle;

        public int Count => carts.Count;
        public string ButtonText => carts.Count == 0 ? null : Loc.F("UNHOOK x{0}", carts.Count);
        public float SpeedFactor => 1f - CartDrag * carts.Count;
        public Vector2 Front => Vector2.zero;

        private void Awake()
        {
            vehicle = GetComponent<DriveableVehicle>();
        }

        public bool Owns(Collider other)
        {
            BaggageCart cart = other.GetComponentInParent<BaggageCart>();
            return cart != null && carts.Contains(cart);
        }

        public void OnBump(Vector3 velocity)
        {
        }

        public void OnDriven(bool driven)
        {
            foreach (BaggageCart c in carts) c.SetObstacle(!driven);
        }

        public void Press()
        {
            Vector3 v = vehicle.Velocity;
            foreach (BaggageCart c in carts) c.Release(Mathf.Max(0f, vehicle.Speed) * 1.15f);
            carts.Clear();
            if (v.magnitude < Crash.MinSpeed) PlayerController.Notify("Speed up before you unhook, and the carts will roll");
        }

        private Vector3 TailHook
        {
            get
            {
                if (carts.Count > 0) return carts[carts.Count - 1].RearHook;
                return transform.position - transform.forward * hitch;
            }
        }

        public void AfterMove(Vector3 velocity)
        {
            Vector3 hook = transform.position - transform.forward * hitch;
            Vector3 leader = transform.forward;
            bool fast = velocity.magnitude >= Crash.MinSpeed;

            for (int i = 0; i < carts.Count; i++)
            {
                BaggageCart c = carts[i];
                if (!c.Follow(hook, leader, velocity))
                {
                    // Зацепилась за угол: отцепляется вместе со всеми, кто ехал за ней.
                    for (int k = i; k < carts.Count; k++) carts[k].Release(0f);
                    carts.RemoveRange(i, carts.Count - i);
                    PlayerController.Notify("The carts got stuck on a corner");
                    break;
                }
                if (fast) Crash.Knock(c.transform, BaggageCart.HalfSize, PrankIds.Tug, "CART TO THE KNEES!");
                hook = c.RearHook;
                leader = c.transform.forward;
            }

            TryHook();
        }

        private void TryHook()
        {
            if (carts.Count >= MaxCarts) return;

            Vector3 tail = TailHook;
            foreach (BaggageCart c in BaggageCart.All)
            {
                if (!c.CanHook || carts.Contains(c)) continue;
                float front = Flat(c.FrontHook, tail);
                float rear = Flat(c.RearHook, tail);
                if (Mathf.Min(front, rear) > HookDistance) continue;

                if (rear < front) c.TurnAround(); // тележка симметричная: цепляем за ближний конец
                c.Hook(tail);
                carts.Add(c);
                return;
            }
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }
    }
}
