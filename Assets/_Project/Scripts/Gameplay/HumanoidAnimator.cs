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

        // Множитель к stepRate: общий «темп» шагов без пересборки сцен (в сценах stepRate уже сериализован).
        private const float StepRateScale = 0.6f;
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
        private bool typingPose = true;
        private bool awayFromSeat = true;
        private bool baseHomeSeated;
        private Vector3 baseSeatPos;
        private float baseSeatYaw;
        private NpcGesture gesture;
        private float gestureStart;
        private float gestureUntil;
        private float gestureWeight;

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
            baseHomeSeated = homeSeated;
            baseSeatPos = seatPos;
            baseSeatYaw = seatYaw;
        }

        public bool IsSeated => seated;

        /// <summary>Вернуть позу «дома» после телепорта на место: сидит, если у человека есть своё рабочее место.</summary>
        public void ResetSeat()
        {
            seatPos = baseSeatPos;
            seatYaw = baseSeatYaw;
            homeSeated = baseHomeSeated;
            awayFromSeat = true;
            seated = baseHomeSeated;
            transform.localPosition = seated ? new Vector3(0f, -0.42f, 0f) : Vector3.zero;
        }

        /// <summary>Временное место (стул, диван): NPC сядет, когда дойдёт и остановится рядом.</summary>
        public void SitAt(Vector3 position, float yaw)
        {
            seatPos = position;
            seatYaw = yaw;
            homeSeated = true;
            awayFromSeat = true;
        }

        /// <summary>Встать из-за стола (эвакуация). Вернётся и сядет сам, когда придёт обратно на своё место.</summary>
        public void StandUp()
        {
            if (!homeSeated) return;

            // Временное место отпускаем: дальше «домом» снова считается своё базовое место (если оно есть).
            if (!baseHomeSeated || seatPos != baseSeatPos)
            {
                homeSeated = baseHomeSeated;
                seatPos = baseSeatPos;
                seatYaw = baseSeatYaw;
            }

            if (!seated) return;
            seated = false;
            awayFromSeat = false;
            transform.localPosition = Vector3.zero;
        }

        private void SitBackIfHome()
        {
            if (!homeSeated || seated || agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            Vector3 d = agent.transform.position - seatPos;
            d.y = 0f;

            // Сразу после вставания не садимся обратно: сначала нужно отойти от места.
            if (!awayFromSeat)
            {
                if (d.magnitude > 0.8f) awayFromSeat = true;
                return;
            }

            if (d.magnitude > 0.5f || agent.velocity.magnitude > 0.1f) return;

            seated = true;
            transform.localPosition = new Vector3(0f, -0.42f, 0f);
            agent.transform.rotation = Quaternion.Euler(0f, seatYaw, 0f);
        }

        /// <summary>Сесть или встать по команде (игрок на стуле, диване, кровати). typing: руки на клавиатуре, иначе расслаблены.</summary>
        public void SetSeated(bool value, bool typing = true)
        {
            seated = value;
            typingPose = typing;
            transform.localPosition = value ? new Vector3(0f, -0.42f, 0f) : Vector3.zero;
        }

        /// <summary>Жест поверх позы на seconds секунд. На ходу жесты гаснут, кроме поднятых рук.</summary>
        public void PlayGesture(NpcGesture kind, float seconds)
        {
            gesture = kind;
            gestureStart = Time.time;
            gestureUntil = Time.time + seconds;
        }

        public void StopGesture()
        {
            gestureUntil = 0f;
        }

        /// <summary>Руки базовой позы (углы вперёд-назад) с наложенным жестом и лёгким наклоном корпуса.</summary>
        private void ApplyArms(float left, float right, float speed)
        {
            bool active = gesture != NpcGesture.None && Time.time < gestureUntil && (speed < 0.3f || gesture == NpcGesture.HandsUp);
            if (!active && gestureWeight <= 0f)
            {
                Rot(armL, left);
                Rot(armR, right);
                return;
            }

            gestureWeight = Mathf.MoveTowards(gestureWeight, active ? 1f : 0f, Time.deltaTime * 6f);

            Quaternion l = Quaternion.Euler(left, 0f, 0f);
            Quaternion r = Quaternion.Euler(right, 0f, 0f);
            Quaternion gl = l;
            Quaternion gr = r;
            float lean = 0f;
            float t = Time.time - gestureStart;

            // X: минус поднимает руку вперёд (-90 горизонтально, -180 вверх). Y: сводит руки к центру.
            switch (gesture)
            {
                case NpcGesture.Talk:
                    gl = Quaternion.Euler(-35f + Mathf.Sin(t * 5f) * 15f, 12f, 0f);
                    gr = Quaternion.Euler(-50f + Mathf.Sin(t * 6f + 1f) * 20f, -10f, 0f);
                    break;
                case NpcGesture.Nod:
                    lean = Mathf.Max(0f, Mathf.Sin(t * 8f)) * 6f;
                    break;
                case NpcGesture.Clap:
                    float open = Mathf.Abs(Mathf.Sin(t * 9f)) * 20f;
                    gl = Quaternion.Euler(-70f, 26f - open, 0f);
                    gr = Quaternion.Euler(-70f, -26f + open, 0f);
                    break;
                case NpcGesture.Point:
                    gr = Quaternion.Euler(-85f + Mathf.Sin(t * 4f) * 6f, 0f, 0f);
                    break;
                case NpcGesture.Facepalm:
                    gr = Quaternion.Euler(-125f, -35f, 0f);
                    lean = 8f;
                    break;
                case NpcGesture.Laugh:
                    gl = Quaternion.Euler(-40f, 35f, 0f);
                    gr = Quaternion.Euler(-40f, -35f, 0f);
                    lean = -4f + Mathf.Sin(t * 16f) * 3f;
                    break;
                case NpcGesture.HandsUp:
                    gl = Quaternion.Euler(-165f + Mathf.Sin(t * 14f) * 12f, 0f, 0f);
                    gr = Quaternion.Euler(-165f - Mathf.Sin(t * 14f) * 12f, 0f, 0f);
                    break;
                case NpcGesture.Drink:
                    gr = Quaternion.Euler(Mathf.Lerp(-60f, -115f, 0.5f + 0.5f * Mathf.Sin(t * 2.5f)), -25f, 0f);
                    break;
            }

            if (armL != null) armL.localRotation = Quaternion.Slerp(l, gl, gestureWeight);
            if (armR != null) armR.localRotation = Quaternion.Slerp(r, gr, gestureWeight);
            transform.localRotation = Quaternion.Euler(seated ? 0f : lean * gestureWeight, 0f, 0f);
        }

        private static void Rot(Transform t, float degrees)
        {
            if (t != null) t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        private void Update()
        {
            // Страховка: если агент поехал (любая команда идти), а поза сидячая, встаём, чтобы NPC не ехал сидя.
            // Игрок управляется отдельно: у него агент выключен.
            if (seated && agent != null && agent.enabled && agent.isOnNavMesh
                && (agent.velocity.magnitude > 0.35f || (agent.hasPath && !agent.isStopped && agent.desiredVelocity.magnitude > 0.35f)))
            {
                seated = false;
                awayFromSeat = false;
                transform.localPosition = Vector3.zero;
            }

            SitBackIfHome();

            if (seated)
            {
                // Сидит: бёдра вперёд, голени вниз, руки тянутся к клавиатуре и чуть «печатают».
                float typing = typingPose ? Mathf.Sin(Time.time * 11f + seed) * 4f : 0f;
                float arms = typingPose ? -65f : -20f;
                Rot(hipL, -90f);
                Rot(hipR, -90f);
                Rot(kneeL, 90f);
                Rot(kneeR, 90f);
                ApplyArms(arms + typing, arms - typing, 0f);
                return;
            }

            float speed = 0f;
            if (agent != null && agent.enabled && agent.isOnNavMesh) speed = agent.velocity.magnitude;

            blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 1.2f), Time.deltaTime * 6f);
            phase += speed * stepRate * StepRateScale * Time.deltaTime;

            float s = Mathf.Sin(phase);
            float knee = Mathf.Max(0f, Mathf.Cos(phase)) * 45f * blend;
            float kneeOther = Mathf.Max(0f, -Mathf.Cos(phase)) * 45f * blend;

            Rot(hipL, -s * legSwing * blend);
            Rot(hipR, s * legSwing * blend);
            Rot(kneeL, knee);
            Rot(kneeR, kneeOther);
            ApplyArms(s * armSwing * blend, -s * armSwing * blend, speed);
        }
    }
}
