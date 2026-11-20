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
        private bool homeSeated;
        private Vector3 seatPos;
        private float seatYaw;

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
            homeSeated = seated;
            Transform body = agent != null ? agent.transform : transform.root;
            seatPos = body.position;
            seatYaw = body.eulerAngles.y;
        }

        /// <summary>Встать из-за стола (эвакуация). Вернётся и сядет сам, когда придёт обратно на своё место.</summary>
        public void StandUp()
        {
            if (!homeSeated || !seated) return;
            seated = false;
            transform.localPosition = Vector3.zero;
        }

        private void SitBackIfHome()
        {
            if (!homeSeated || seated || agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            Vector3 d = agent.transform.position - seatPos;
            d.y = 0f;
            if (d.magnitude > 0.5f || agent.velocity.magnitude > 0.1f) return;

            seated = true;
            transform.localPosition = new Vector3(0f, -0.42f, 0f);
            agent.transform.rotation = Quaternion.Euler(0f, seatYaw, 0f);
        }

        private static void Rot(Transform t, float degrees)
        {
            if (t != null) t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        private void Update()
        {
            SitBackIfHome();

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
