using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Дверь как в салуне: две лёгкие створки на пружинах. Любой, кто проходит рядом, толкает их в сторону движения,
    /// после этого створки покачиваются и возвращаются на место. Створки не мешают проходу: NavMesh о них не знает.
    /// </summary>
    public class AutoDoor : MonoBehaviour
    {
        /// <summary>Все, кто толкает двери: игрок и NPC регистрируют себя здесь.</summary>
        public static readonly List<Transform> Actors = new List<Transform>();

        [SerializeField] private Transform hingeA;
        [SerializeField] private Transform hingeB;
        [SerializeField] private float pushRadius = 1.4f;
        [SerializeField] private float pushAcceleration = 45f;
        [SerializeField] private float spring = 14f;
        [SerializeField] private float damping = 3.5f;
        [SerializeField] private float maxAngleDegrees = 80f;

        private readonly Dictionary<Transform, float> entrySide = new Dictionary<Transform, float>();
        private readonly List<Transform> toForget = new List<Transform>();

        private float angle;     // радианы, > 0: створки качнулись в сторону -Z
        private float velocity;

        public void Configure(Transform leftHinge, Transform rightHinge)
        {
            hingeA = leftHinge;
            hingeB = rightHinge;
        }

        private void Update()
        {
            if (hingeA == null || hingeB == null) return;

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            Vector3 center = transform.position;
            float push = 0f;

            // Актёры, которые вышли из радиуса, забываем.
            toForget.Clear();
            foreach (var pair in entrySide)
            {
                Transform a = pair.Key;
                if (a == null || FlatDistance(a.position, center) > pushRadius) toForget.Add(a);
            }
            foreach (Transform a in toForget) entrySide.Remove(a);

            for (int i = 0; i < Actors.Count; i++)
            {
                Transform a = Actors[i];
                if (a == null) continue;

                float d = FlatDistance(a.position, center);
                if (d > pushRadius) continue;

                // Сторону запоминаем при входе в радиус: пока человек идёт сквозь дверь, толкаем её в одну сторону.
                if (!entrySide.TryGetValue(a, out float side))
                {
                    float z = transform.InverseTransformPoint(a.position).z;
                    side = z >= 0f ? 1f : -1f;
                    entrySide[a] = side;
                }

                push += side * (1f - d / pushRadius);
            }

            velocity += (push * pushAcceleration - spring * angle) * dt;
            velocity *= Mathf.Exp(-damping * dt);
            angle += velocity * dt;

            float limit = maxAngleDegrees * Mathf.Deg2Rad;
            if (angle > limit) { angle = limit; velocity = Mathf.Min(velocity, 0f); }
            else if (angle < -limit) { angle = -limit; velocity = Mathf.Max(velocity, 0f); }

            float deg = angle * Mathf.Rad2Deg;
            hingeA.localRotation = Quaternion.Euler(0f, deg, 0f);
            hingeB.localRotation = Quaternion.Euler(0f, -deg, 0f);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
