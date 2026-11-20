using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Процедурная анимация человечка из кубов: ходьба (ноги и руки качаются по скорости агента),
    /// стояние и сидение за столом (ноги вперёд, руки на клавиатуре).
    /// </summary>
    public class HumanoidAnimator : MonoBehaviour
    {
        [SerializeField] private Transform hipL;
        [SerializeField] private Transform hipR;
        [SerializeField] private Transform kneeL;
        [SerializeField] private Transform kneeR;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;
        [SerializeField] private bool seated;

        [SerializeField] private float stepRate = 4.5f;
        [SerializeField] private float legSwing = 35f;
        [SerializeField] private float armSwing = 30f;

        private NavMeshAgent agent;
        private float phase;
        private float blend;
        private float seed;

        public void Configure(Transform hl, Transform hr, Transform kl, Transform kr, Transform al, Transform ar, bool isSeated)
        {
            hipL = hl;
            hipR = hr;
            kneeL = kl;
            kneeR = kr;
            armL = al;
            armR = ar;
            seated = isSeated;
        }

        private void Awake()
        {
            agent = GetComponentInParent<NavMeshAgent>();
            seed = Random.value * 10f;
        }

        private static void Rot(Transform t, float degrees)
        {
            if (t != null) t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        private void Update()
        {
            if (seated)
            {
                // Сидит: бёдра вперёд, голени вниз, руки тянутся к клавиатуре и чуть «печатают».
                float typing = Mathf.Sin(Time.time * 11f + seed) * 4f;
                Rot(hipL, -90f);
                Rot(hipR, -90f);
                Rot(kneeL, 90f);
                Rot(kneeR, 90f);
                Rot(armL, -65f + typing);
                Rot(armR, -65f - typing);
                return;
            }

            float speed = 0f;
            if (agent != null && agent.enabled && agent.isOnNavMesh) speed = agent.velocity.magnitude;

            blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 1.2f), Time.deltaTime * 6f);
            phase += speed * stepRate * Time.deltaTime;

            float s = Mathf.Sin(phase);
            float knee = Mathf.Max(0f, Mathf.Cos(phase)) * 45f * blend;
            float kneeOther = Mathf.Max(0f, -Mathf.Cos(phase)) * 45f * blend;

            Rot(hipL, -s * legSwing * blend);
            Rot(hipR, s * legSwing * blend);
            Rot(kneeL, knee);
            Rot(kneeR, kneeOther);
            Rot(armL, s * armSwing * blend);
            Rot(armR, -s * armSwing * blend);
        }
    }
}
