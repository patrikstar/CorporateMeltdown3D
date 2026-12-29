using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Процедурная анимация человека: ходьба (ноги и руки качаются по скорости агента),
    /// стояние и сидение за столом (ноги вперёд, руки на клавиатуре), жесты.
    /// Локти, корпус, стопы и голова необязательны: без них (сцена собрана старым билдером) персонаж просто двигается проще.
    /// </summary>
    public class HumanoidAnimator : MonoBehaviour
    {
        [System.Serializable]
        public struct Joints
        {
            public Transform spine, head, eyes, armL, armR, elbowL, elbowR, hipL, hipR, kneeL, kneeR, footL, footR;
        }

        [SerializeField] private Transform hipL;
        [SerializeField] private Transform hipR;
        [SerializeField] private Transform kneeL;
        [SerializeField] private Transform kneeR;
        [SerializeField] private Transform footL;
        [SerializeField] private Transform footR;
        [SerializeField] private Transform armL;
        [SerializeField] private Transform armR;
        [SerializeField] private Transform elbowL;
        [SerializeField] private Transform elbowR;
        [SerializeField] private Transform spine;
        [SerializeField] private Transform head;
        [SerializeField] private Transform eyes;
        [SerializeField] private Renderer[] skins;
        [SerializeField] private bool seated;

        // Множитель к stepRate: общий «темп» шагов без пересборки сцен (в сценах stepRate уже сериализован).
        private const float StepRateScale = 0.6f;

        // Множитель к legSwing по той же причине: с опорой на пол полный размах даёт слишком широкий шаг.
        private const float LegSwingScale = 0.8f;

        // Насколько таз опускается на широком шаге: 1 = стопы всегда на полу, меньше = походка мягче.
        private const float StepDrop = 0.7f;
        private const float ThighLength = 0.47f;
        private const float ShinLength = 0.48f;

        // От локтя до середины ладони.
        private const float ForearmLength = 0.31f;
        // Свободные руки чуть отведены от корпуса.
        private const float ArmSpread = 5f;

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
        private float bodyPitch, bodyYaw, bodyRoll;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color BlushColor = new Color(1f, 0.38f, 0.32f);
        private float blushStart, blushUntil;
        private bool blushing;
        private MaterialPropertyBlock tint;

        public void Configure(Joints j, Renderer[] bodySkins, bool isSeated)
        {
            skins = bodySkins;
            hipL = j.hipL;
            hipR = j.hipR;
            kneeL = j.kneeL;
            kneeR = j.kneeR;
            footL = j.footL;
            footR = j.footR;
            armL = j.armL;
            armR = j.armR;
            elbowL = j.elbowL;
            elbowR = j.elbowR;
            spine = j.spine;
            head = j.head;
            eyes = j.eyes;
            seated = isSeated;
        }

        /// <summary>Сдвиг модели, при котором таз сидящего оказывается на высоте сиденья при любом росте.</summary>
        public static Vector3 SeatedOffset(float height)
        {
            return new Vector3(0f, 0.53f - 0.95f * height, 0f);
        }

        private Vector3 SeatedPosition => SeatedOffset(transform.localScale.y);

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
            transform.localPosition = seated ? SeatedPosition : Vector3.zero;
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
            transform.localPosition = SeatedPosition;
            agent.transform.rotation = Quaternion.Euler(0f, seatYaw, 0f);
        }

        /// <summary>Сесть или встать по команде (игрок на стуле, диване, кровати). typing: руки на клавиатуре, иначе расслаблены.</summary>
        public void SetSeated(bool value, bool typing = true)
        {
            seated = value;
            typingPose = typing;
            transform.localPosition = value ? SeatedPosition : Vector3.zero;
        }

        /// <summary>Жест поверх позы на seconds секунд. На ходу жесты гаснут, кроме поднятых рук.</summary>
        public void PlayGesture(NpcGesture kind, float seconds)
        {
            gesture = kind;
            gestureStart = Time.time;
            gestureUntil = Time.time + seconds;
        }

        /// <summary>Персонаж краснеет на seconds секунд. Общий материал не меняется, другие NPC остаются прежними.</summary>
        public void Blush(float seconds)
        {
            if (!blushing) blushStart = Time.time;
            blushUntil = Time.time + seconds;
            blushing = true;
        }

        private void UpdateBlush()
        {
            if (!blushing || skins == null) return;

            float left = blushUntil - Time.time;
            blushing = left > 0f;
            float weight = Mathf.Clamp01(Mathf.Min((Time.time - blushStart) / 1.2f, left / 1.5f));
            if (tint == null) tint = new MaterialPropertyBlock();

            foreach (Renderer r in skins)
            {
                if (r == null) continue;
                if (!blushing)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                Color normal = r.sharedMaterial != null ? r.sharedMaterial.GetColor(BaseColorId) : Color.white;
                tint.SetColor(BaseColorId, Color.Lerp(normal, normal * BlushColor, weight));
                r.SetPropertyBlock(tint);
            }
        }

        public void StopGesture()
        {
            gestureUntil = 0f;
        }

        /// <summary>
        /// Поза одной руки: поворот в плече и сгиб в локте.
        /// </summary>
        private struct ArmPose
        {
            public Quaternion shoulder, elbow;
        }

        /// <summary>
        /// Рука базовой позы. swing: угол плеча вперёд-назад (минус вперёд), bend: сгиб локтя,
        /// twist: разворот кисти ладонью вниз. side: -1 левая, 1 правая.
        /// </summary>
        private static ArmPose Relaxed(float side, float swing, float bend, float twist = 0f)
        {
            return new ArmPose
            {
                shoulder = Quaternion.Euler(swing, 0f, side * ArmSpread),
                elbow = Quaternion.Euler(-bend, 0f, 0f) * Quaternion.Euler(0f, -side * twist, 0f)
            };
        }

        /// <summary>
        /// Рука тянется ладонью к точке (в координатах модели: пол 0, плечи около 1.42, лицо 1.67, +Z вперёд).
        /// Локоть уходит в сторону hint. Поза считается от плеча, поэтому подходит людям любой ширины.
        /// </summary>
        private ArmPose Reach(Transform arm, Transform elbow, Vector3 target, Vector3 hint)
        {
            float upper = -elbow.localPosition.y;
            Vector3 shoulder = arm.localPosition;
            if (spine != null) shoulder += spine.localPosition;
            Vector3 d = target - shoulder;
            float dist = Mathf.Clamp(d.magnitude, 0.12f, (upper + ForearmLength) * 0.995f);
            Vector3 dir = d.normalized;

            // Треугольник плечо-локоть-ладонь по теореме косинусов.
            float cos = (upper * upper + dist * dist - ForearmLength * ForearmLength) / (2f * upper * dist);
            float angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            Vector3 side = Vector3.ProjectOnPlane(hint, dir).normalized;
            Vector3 upperDir = dir * Mathf.Cos(angle) + side * Mathf.Sin(angle);

            Vector3 foreDir = (dir * dist - upperDir * upper).normalized;
            float bend = Vector3.Angle(upperDir, foreDir);

            // Рука смотрит вдоль -Y, локоть сгибается в сторону +Z.
            Vector3 forward = Vector3.ProjectOnPlane(foreDir, upperDir);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(-side, upperDir);
            return new ArmPose
            {
                shoulder = Quaternion.LookRotation(forward, -upperDir),
                elbow = Quaternion.Euler(-bend, 0f, 0f)
            };
        }

        private static void Apply(Transform arm, Transform elbow, ArmPose from, ArmPose to, float weight)
        {
            if (arm != null) arm.localRotation = Quaternion.Slerp(from.shoulder, to.shoulder, weight);
            if (elbow != null) elbow.localRotation = Quaternion.Slerp(from.elbow, to.elbow, weight);
        }

        /// <summary>Руки базовой позы с наложенным жестом, наклоном корпуса и головы.</summary>
        private void ApplyArms(ArmPose l, ArmPose r, float speed)
        {
            // Голова живёт сама по себе: медленно поглядывает по сторонам.
            float look = Mathf.Sin(Time.time * 0.7f + seed) * Mathf.Sin(Time.time * 0.31f + seed * 2f) * 14f;
            float nod = Mathf.Sin(Time.time * 1.3f + seed) * 1.5f;

            // Моргание: глаза на миг сплющиваются.
            if (eyes != null) eyes.localScale = new Vector3(1f, (Time.time + seed) % 3.7f < 0.13f ? 0.1f : 1f, 1f);

            bool active = gesture != NpcGesture.None && Time.time < gestureUntil && (speed < 0.3f || gesture == NpcGesture.HandsUp);
            if (elbowL == null || elbowR == null || (!active && gestureWeight <= 0f))
            {
                Apply(armL, elbowL, l, l, 0f);
                Apply(armR, elbowR, r, r, 0f);
                if (head != null) head.localRotation = Quaternion.Euler(nod - bodyPitch, look - bodyYaw, 0f);
                if (spine != null) spine.localRotation = Quaternion.Euler(bodyPitch, bodyYaw, bodyRoll);
                return;
            }

            gestureWeight = Mathf.MoveTowards(gestureWeight, active ? 1f : 0f, Time.deltaTime * 6f);

            ArmPose gl = l;
            ArmPose gr = r;
            float lean = 0f;
            float headPitch = 0f;
            float t = Time.time - gestureStart;

            var outL = new Vector3(-0.6f, -1f, -0.3f);
            var outR = new Vector3(0.6f, -1f, -0.3f);

            // Точки для ладоней: X вправо, Y вверх, Z вперёд, в метрах.
            switch (gesture)
            {
                case NpcGesture.Talk:
                    gl = Reach(armL, elbowL, new Vector3(-0.20f, 1.13f + Mathf.Sin(t * 5f) * 0.05f, 0.34f), outL);
                    gr = Reach(armR, elbowR, new Vector3(0.18f + Mathf.Sin(t * 3f) * 0.05f, 1.22f + Mathf.Sin(t * 6f + 1f) * 0.08f, 0.38f), outR);
                    headPitch = Mathf.Sin(t * 5f) * 4f;
                    break;
                case NpcGesture.Nod:
                    headPitch = Mathf.Max(0f, Mathf.Sin(t * 8f)) * 18f;
                    lean = Mathf.Max(0f, Mathf.Sin(t * 8f)) * 2f;
                    break;
                case NpcGesture.Clap:
                    float open = 0.03f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.12f;
                    gl = Reach(armL, elbowL, new Vector3(-open, 1.24f, 0.36f), outL);
                    gr = Reach(armR, elbowR, new Vector3(open, 1.24f, 0.36f), outR);
                    break;
                case NpcGesture.Point:
                    gr = Reach(armR, elbowR, new Vector3(0.16f, 1.42f + Mathf.Sin(t * 4f) * 0.04f, 0.56f), outR);
                    break;
                case NpcGesture.Facepalm:
                    gr = Reach(armR, elbowR, new Vector3(0.03f, 1.66f, 0.19f), outR);
                    lean = 5f;
                    headPitch = 12f;
                    break;
                case NpcGesture.Laugh:
                    gl = Reach(armL, elbowL, new Vector3(-0.07f, 1.12f, 0.23f), outL);
                    gr = Reach(armR, elbowR, new Vector3(0.07f, 1.15f, 0.23f), outR);
                    lean = -4f + Mathf.Sin(t * 16f) * 3f;
                    headPitch = -12f + Mathf.Sin(t * 16f) * 4f;
                    break;
                case NpcGesture.HandsUp:
                    gl = Reach(armL, elbowL, new Vector3(-0.26f, 1.92f, 0.08f + Mathf.Sin(t * 14f) * 0.08f), new Vector3(-1f, 0f, 0.2f));
                    gr = Reach(armR, elbowR, new Vector3(0.26f, 1.92f, 0.08f - Mathf.Sin(t * 14f) * 0.08f), new Vector3(1f, 0f, 0.2f));
                    break;
                case NpcGesture.Drink:
                    float sip = 0.5f + 0.5f * Mathf.Sin(t * 2.5f);
                    gr = Reach(armR, elbowR, Vector3.Lerp(new Vector3(0.14f, 1.2f, 0.32f), new Vector3(0.04f, 1.55f, 0.19f), sip), outR);
                    headPitch = -8f * sip;
                    break;
            }

            Apply(armL, elbowL, l, gl, gestureWeight);
            Apply(armR, elbowR, r, gr, gestureWeight);
            if (head != null) head.localRotation = Quaternion.Euler(nod - bodyPitch + headPitch * gestureWeight, look * (1f - gestureWeight) - bodyYaw, 0f);
            if (spine != null) spine.localRotation = Quaternion.Euler(bodyPitch + lean * 1.5f * gestureWeight, bodyYaw, bodyRoll);
        }

        /// <summary>На сколько ниже прямой ноги оказывается стопа при таких углах бедра и колена.</summary>
        private static float LegReach(float hip, float knee)
        {
            return ThighLength * Mathf.Cos(hip * Mathf.Deg2Rad) + ShinLength * Mathf.Cos((hip + knee) * Mathf.Deg2Rad);
        }

        /// <summary>Стопа выравнивается к полу: впереди носок приподнят слегка, сзади пятка отрывается сильнее. leg: наклон голени.</summary>
        private static float FootAngle(float leg)
        {
            return leg < 0f ? -leg * 0.6f : -leg * 0.25f;
        }

        private static void Rot(Transform t, float degrees)
        {
            if (t != null) t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        private bool IsVisible()
        {
            if (skins == null || skins.Length == 0) return true;
            foreach (Renderer r in skins)
                if (r != null && r.isVisible) return true;
            return false;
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
            UpdateBlush();

            // За кадром позу не считаем: её никто не увидит. Тень в кадре тоже считается видимой.
            if (!IsVisible()) return;

            if (seated)
            {
                // Сидит: бёдра вперёд, голени вниз, локти согнуты, кисти над клавиатурой чуть «печатают» или лежат на коленях.
                float typing = typingPose ? Mathf.Sin(Time.time * 11f + seed) * 3f : 0f;
                float swing = typingPose ? -46f : -18f;
                float bend = typingPose ? 46f : 50f;
                Rot(hipL, -90f);
                Rot(hipR, -90f);
                Rot(kneeL, 90f);
                Rot(kneeR, 90f);
                Rot(footL, 0f);
                Rot(footR, 0f);
                bodyPitch = typingPose ? 5f : -3f;
                bodyPitch += Mathf.Sin(Time.time * 1.6f + seed) * 0.8f;
                bodyYaw = 0f;
                bodyRoll = 0f;
                ApplyArms(Relaxed(-1f, swing, bend + typing, 70f), Relaxed(1f, swing, bend - typing, 70f), 0f);
                return;
            }

            float speed = 0f;
            if (agent != null && agent.enabled && agent.isOnNavMesh) speed = agent.velocity.magnitude;

            blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 1.2f), Time.deltaTime * 6f);
            phase += speed * stepRate * StepRateScale * Time.deltaTime;

            float s = Mathf.Sin(phase);
            float knee = Mathf.Max(0f, Mathf.Cos(phase)) * 45f * blend;
            float kneeOther = Mathf.Max(0f, -Mathf.Cos(phase)) * 45f * blend;

            float hip = s * legSwing * LegSwingScale * blend;
            Rot(hipL, -hip);
            Rot(hipR, hip);
            Rot(kneeL, knee);
            Rot(kneeR, kneeOther);
            Rot(footL, FootAngle(knee - hip));
            Rot(footR, FootAngle(kneeOther + hip));

            // Плечи идут навстречу тазу. Стоя: дыхание и перенос веса с ноги на ногу.
            float idle = 1f - blend;
            bodyPitch = 3f * blend + Mathf.Sin(Time.time * 1.6f + seed) * 0.8f * idle;
            bodyYaw = -s * 7f * blend;
            bodyRoll = Mathf.Sin(Time.time * 0.6f + seed) * 1.5f * idle;

            // На широком шаге таз опускается, иначе прямые ноги отрываются от пола.
            float reach = Mathf.Max(LegReach(-hip, knee), LegReach(hip, kneeOther));
            transform.localPosition = new Vector3(0f, (reach - ThighLength - ShinLength) * StepDrop * transform.localScale.y, 0f);

            // Рука идёт навстречу ноге. Локоть сгибается сильнее, когда рука впереди.
            float arm = s * armSwing * blend;
            float bendBase = Mathf.Lerp(10f, 24f, blend);
            ArmPose left = Relaxed(-1f, arm, bendBase - arm * 0.5f);
            ArmPose right = Relaxed(1f, -arm, bendBase + arm * 0.5f + 4f * idle);
            if (idle > 0f) StandAtEase(ref left, ref right, idle);
            ApplyArms(left, right, speed);
        }

        /// <summary>
        /// Поза стоящего: вес на одной ноге, вторая чуть согнута. Время от времени рука ложится на пояс
        /// или кисти сходятся спереди. Каждый человек меняет позы в своём ритме.
        /// </summary>
        private void StandAtEase(ref ArmPose left, ref ArmPose right, float weight)
        {
            float shift = Mathf.Sin(Time.time * 0.6f + seed);
            float relaxL = Mathf.Clamp01(shift) * weight;
            float relaxR = Mathf.Clamp01(-shift) * weight;
            if (weight > 0.99f)
            {
                Rot(hipL, -7f * relaxL);
                Rot(kneeL, 14f * relaxL);
                Rot(footL, -7f * relaxL);
                Rot(hipR, -7f * relaxR);
                Rot(kneeR, 14f * relaxR);
                Rot(footR, -7f * relaxR);
            }

            if (elbowL == null || elbowR == null) return;
            const float period = 9f;
            float clock = Time.time + seed * 5f;
            int kind = Mathf.FloorToInt(clock / period) % 4;
            float t = clock % period;
            float w = Mathf.Clamp01(Mathf.Min(t, period - t) / 0.7f);
            w = w * w * (3f - 2f * w) * weight;

            float hipX = armR.localPosition.x;
            if (kind == 1)
            {
                right = Mix(right, Reach(armR, elbowR, new Vector3(hipX * 1.02f, 1.03f, 0.05f), new Vector3(1f, 0f, -0.5f)), w);
            }
            else if (kind == 3)
            {
                left = Mix(left, Reach(armL, elbowL, new Vector3(-0.03f, 1.0f, 0.20f), new Vector3(-1f, -0.4f, -0.3f)), w);
                right = Mix(right, Reach(armR, elbowR, new Vector3(0.03f, 1.02f, 0.22f), new Vector3(1f, -0.4f, -0.3f)), w);
            }
        }

        private static ArmPose Mix(ArmPose a, ArmPose b, float t)
        {
            return new ArmPose { shoulder = Quaternion.Slerp(a.shoulder, b.shoulder, t), elbow = Quaternion.Slerp(a.elbow, b.elbow, t) };
        }
    }
}
