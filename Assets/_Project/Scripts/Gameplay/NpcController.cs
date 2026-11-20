using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    public enum NpcState
    {
        Patrol,
        Waiting,
        Alerted,
        Stunned,
        Scolding,
        Investigating
    }

    /// <summary>
    /// Охранник: ходит по точкам патруля через NavMesh, ждёт на каждой точке,
    /// видит игрока в конусе (угол, дальность, стены не мешают линии взгляда).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcController : MonoBehaviour
    {
        [System.Serializable]
        public struct PatrolStep
        {
            public Transform point;
            public float waitSeconds;
        }

        [SerializeField] private List<PatrolStep> route = new List<PatrolStep>();
        [SerializeField] private Transform target;
        [SerializeField] private VisionConeMesh cone;
        [SerializeField] private float viewDistance = 6f;
        [SerializeField] private float viewAngle = 70f;
        [SerializeField] private float eyeHeight = 1.4f;
        [SerializeField] private float targetHeight = 1f;
        [SerializeField] private LayerMask sightBlockers = ~0;
        [SerializeField] private float arriveDistance = 0.3f;
        [SerializeField] private float turnSpeed = 360f;

        [Header("Role")]
        [SerializeField] private bool canSeePlayer = true;
        [SerializeField] private bool dormantUntilPrank;
        [SerializeField] private float slipStockDelta = -1f;
        [SerializeField] private string slipLabel = "OOPS!";

        [Header("Scolding (boss): speaks instead of catching")]
        [SerializeField] private bool scoldsInsteadOfCatching;
        [SerializeField] private string[] scoldPhrases;
        [SerializeField] private float scoldCooldown = 8f;
        [SerializeField] private float scoldDuration = 2.2f;

        [Header("Chatter: random phrases when the player walks by")]
        [SerializeField] private string[] chatterPhrases;
        [SerializeField] private float chatterRadius = 2.6f;
        [SerializeField] private float chatterCooldown = 14f;

        [Header("Alarm (security)")]
        [SerializeField] private bool respondsToAlarms;
        [SerializeField] private float alarmSpeedMultiplier = 1.8f;
        [SerializeField] private float investigateWait = 3f;

        [Header("Scanning while waiting (0 = off)")]
        [SerializeField] private float scanAngle;
        [SerializeField] private float scanSpeed = 1.5f;

        public static readonly List<NpcController> All = new List<NpcController>();

        private NavMeshAgent agent;
        [Header("Fall animation")]
        [SerializeField] private float fallDuration = 0.35f;
        [SerializeField] private float getUpDuration = 0.8f;
        [SerializeField] private float lieAngle = 85f;

        private Transform visual;
        private float stunStart;
        private float stunTotal;
        private float stunUntil;
        private int index;
        private float waitUntil;
        private float waitStart;
        private float scanBaseYaw;
        private bool dormant;
        private SpeechBubble speech;
        private float nextScoldTime;
        private float scoldUntil;
        private float baseSpeed;
        private float nextChatter;
        private bool ready;

        public NpcState State { get; private set; } = NpcState.Patrol;
        public float SlipStockDelta => slipStockDelta;
        public string SlipLabel => slipLabel;

        /// <summary>Роль NPC: видит ли игрока, сколько акций теряет компания при его падении, ждёт ли первого пранка.</summary>
        public void SetProfile(bool canSee, float stockDelta, string label, bool waitForPrank)
        {
            canSeePlayer = canSee;
            slipStockDelta = stockDelta;
            slipLabel = label;
            dormantUntilPrank = waitForPrank;
        }

        public void Configure(List<PatrolStep> steps, Transform player, VisionConeMesh visionCone, LayerMask blockers,
            float distance = 6f, float angle = 70f, float scanSweep = 0f, float scanRate = 1.5f)
        {
            viewDistance = distance;
            viewAngle = angle;
            scanAngle = scanSweep;
            scanSpeed = scanRate;
            route = steps;
            target = player;
            cone = visionCone;
            sightBlockers = blockers;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            speech = GetComponent<SpeechBubble>();
            if (speech == null) speech = gameObject.AddComponent<SpeechBubble>();
            baseSpeed = agent.speed;
            nextChatter = Time.time + Random.Range(1f, 6f);

            // Всю графику переносим в дочерний объект: его можно наклонять и подбрасывать,
            // не трогая сам объект с NavMeshAgent.
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            var kids = new List<Transform>();
            foreach (Transform child in transform)
                if (child != visual) kids.Add(child);
            foreach (Transform child in kids) child.SetParent(visual, true);
        }

        private void OnEnable()
        {
            All.Add(this);
            AutoDoor.Actors.Add(transform);
            GameEvents.PrankScored += OnPrankScored;
            GameEvents.AlarmRaised += OnAlarm;
        }

        private void OnDisable()
        {
            All.Remove(this);
            AutoDoor.Actors.Remove(transform);
            GameEvents.PrankScored -= OnPrankScored;
            GameEvents.AlarmRaised -= OnAlarm;
        }

        /// <summary>Первый пранк будит охрану: она начинает патрулировать маршрут с начала.</summary>
        private void OnPrankScored(float delta, string label)
        {
            if (!dormant) return;
            dormant = false;

            // Охранник «просыпается»: снова виден конус зрения, он начинает видеть и ловить игрока.
            if (cone != null && State != NpcState.Stunned) cone.SetVisible(true);

            if (State == NpcState.Waiting && route.Count > 0)
            {
                index = route.Count - 1;
                waitUntil = 0f;
            }
        }

        /// <summary>Охранник падает и теряет управление на заданное время.</summary>
        public void Slip(float seconds)
        {
            if (!ready || State == NpcState.Stunned || State == NpcState.Alerted) return;

            if (speech != null) speech.Hide();
            if (cone != null) cone.SetAlert(false);

            stunTotal = Mathf.Max(seconds, fallDuration + getUpDuration + 0.5f);
            stunStart = Time.time;
            stunUntil = stunStart + stunTotal;
            State = NpcState.Stunned;
            agent.isStopped = true;
            agent.ResetPath();
            if (cone != null) cone.SetVisible(false);
        }

        public void SetChatter(string[] phrases)
        {
            chatterPhrases = phrases;
        }

        public bool RespondsToAlarms => respondsToAlarms;

        /// <summary>Эвакуация: встаёт из-за стола, бежит в точку сбора, ждёт и возвращается к своему маршруту.</summary>
        public void Evacuate(Vector3 assemblyPoint, float waitSeconds)
        {
            if (!ready) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;

            HumanoidAnimator animator = GetComponentInChildren<HumanoidAnimator>();
            if (animator != null) animator.StandUp();
            CallTo(assemblyPoint, 1.7f, waitSeconds);
        }

        public void SetRespondsToAlarms(bool value)
        {
            respondsToAlarms = value;
        }

        /// <summary>Сказать фразу в облачке над головой.</summary>
        public void Say(string line, float seconds)
        {
            if (speech != null) speech.Say(line, seconds);
        }

        /// <summary>Тревога: охранник просыпается и бежит к месту крика, потом осматривается и возвращается к патрулю.</summary>
        private float arriveWait = -1f;

        private void OnAlarm(Vector3 position)
        {
            if (!ready || !respondsToAlarms) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;

            if (dormant)
            {
                dormant = false;
                if (cone != null) cone.SetVisible(true);
            }

            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return;

            arriveWait = -1f;
            agent.speed = baseSpeed * alarmSpeedMultiplier;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            State = NpcState.Investigating;
        }

        /// <summary>Отправляет NPC проверить точку (например, пранк с сервером). Работает независимо от respondsToAlarms.</summary>
        public void CallTo(Vector3 position, float speedMultiplier = 1.4f, float waitAfter = -1f)
        {
            if (!ready) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return;

            arriveWait = waitAfter;
            agent.speed = baseSpeed * speedMultiplier;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            State = NpcState.Investigating;
        }

        /// <summary>Если игрок рядом, иногда говорит случайную фразу.</summary>
        private void TryChatter()
        {
            if (chatterPhrases == null || chatterPhrases.Length == 0 || target == null || speech == null) return;
            if (Time.time < nextChatter) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;
            if (speech.IsSpeaking) return;

            Vector3 d = target.position - transform.position;
            d.y = 0f;
            if (d.magnitude > chatterRadius) return;

            speech.Say(chatterPhrases[Random.Range(0, chatterPhrases.Length)], 2.2f);
            nextChatter = Time.time + Random.Range(chatterCooldown * 0.7f, chatterCooldown * 1.4f);
        }

        /// <summary>Вместо поимки игрока NPC останавливается и ругается одной из фраз (с паузой между репликами).</summary>
        public void SetScolding(string[] phrases)
        {
            scoldsInsteadOfCatching = true;
            scoldPhrases = phrases;
        }

        private void StartScold()
        {
            State = NpcState.Scolding;
            agent.isStopped = true;
            scoldUntil = Time.time + scoldDuration;
            nextScoldTime = Time.time + scoldCooldown;
            if (cone != null) cone.SetAlert(true);

            if (scoldPhrases != null && scoldPhrases.Length > 0)
                speech.Say(scoldPhrases[Random.Range(0, scoldPhrases.Length)], scoldDuration);
        }

        private void Start()
        {
            ready = AgentUtil.Activate(agent);
            if (cone != null) cone.Initialize(sightBlockers);

            if (ready && dormantUntilPrank)
            {
                dormant = true;
                if (cone != null) cone.SetVisible(false);
                State = NpcState.Waiting;
                agent.isStopped = true;
                waitStart = Time.time;
                waitUntil = float.MaxValue;
                scanBaseYaw = transform.eulerAngles.y;
            }
            else if (ready && route.Count > 0)
            {
                GoToCurrent();
            }
        }

        private void GoToCurrent()
        {
            if (route.Count == 0 || route[index].point == null) return;
            agent.isStopped = false;
            agent.speed = baseSpeed;
            agent.SetDestination(route[index].point.position);
            State = NpcState.Patrol;
        }

        private void Update()
        {
            if (!ready) return;

            bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            if (!playing)
            {
                agent.isStopped = true;
                UpdateCone();
                return;
            }

            switch (State)
            {
                case NpcState.Patrol:
                    if (route.Count > 0 && !agent.pathPending && agent.remainingDistance <= arriveDistance)
                    {
                        waitUntil = Time.time + route[index].waitSeconds;
                        waitStart = Time.time;
                        scanBaseYaw = transform.eulerAngles.y;
                        agent.isStopped = true;
                        State = NpcState.Waiting;
                    }
                    break;

                case NpcState.Stunned:
                    AnimateStun();
                    if (Time.time >= stunUntil)
                    {
                        visual.localPosition = Vector3.zero;
                        visual.localRotation = Quaternion.identity;
                        agent.isStopped = false;
                        if (cone != null) cone.SetVisible(true);

                        if (dormant)
                        {
                            State = NpcState.Waiting;
                            agent.isStopped = true;
                            waitStart = Time.time;
                            scanBaseYaw = transform.eulerAngles.y;
                        }
                        else
                        {
                            GoToCurrent();
                        }
                    }
                    break;

                case NpcState.Investigating:
                    if (!agent.pathPending && agent.remainingDistance <= arriveDistance + 0.4f)
                    {
                        // Добежал до места крика: осматривается, потом идёт дальше по патрулю.
                        agent.speed = baseSpeed;
                        agent.isStopped = true;
                        waitStart = Time.time;
                        waitUntil = Time.time + (arriveWait > 0f ? arriveWait : investigateWait);
                        arriveWait = -1f;
                        scanBaseYaw = transform.eulerAngles.y;
                        State = NpcState.Waiting;
                    }
                    break;

                case NpcState.Scolding:
                {
                    // Поворачивается к игроку, ругается, потом продолжает путь.
                    if (target != null)
                    {
                        Vector3 dir = target.position - transform.position;
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f)
                            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                                Quaternion.LookRotation(dir.normalized, Vector3.up), 540f * Time.deltaTime);
                    }

                    if (Time.time >= scoldUntil)
                    {
                        if (cone != null) cone.SetAlert(false);
                        GoToCurrent();
                    }
                    break;
                }

                case NpcState.Waiting:
                    if (!dormant && Time.time >= waitUntil)
                    {
                        index = (index + 1) % route.Count;
                        GoToCurrent();
                    }
                    break;
            }

            TryChatter();

            if (canSeePlayer && !dormant && State != NpcState.Alerted && State != NpcState.Stunned && State != NpcState.Scolding && CanSeeTarget())
            {
                if (scoldsInsteadOfCatching)
                {
                    if (Time.time >= nextScoldTime) StartScold();
                }
                else
                {
                    State = NpcState.Alerted;
                    agent.isStopped = true;
                    if (cone != null) cone.SetAlert(true);
                    GameEvents.RaisePlayerSpotted(this);
                }
            }

            UpdateCone();
        }

        /// <summary>
        /// Падение: быстро назад с подскоком, лежит и слегка дрожит, потом встаёт с перелётом вперёд.
        /// </summary>
        private void AnimateStun()
        {
            float t = Time.time - stunStart;
            float getUpStart = stunTotal - getUpDuration;

            float angle;
            float hop = 0f;
            float wobble = 0f;

            if (t < fallDuration)
            {
                float k = t / fallDuration;
                angle = -lieAngle * k * k;
                hop = Mathf.Sin(k * Mathf.PI) * 0.5f;
            }
            else if (t < getUpStart)
            {
                angle = -lieAngle;
                wobble = Mathf.Sin(t * 14f) * 2f * Mathf.Clamp01(getUpStart - t);
            }
            else
            {
                float k = Mathf.Clamp01((t - getUpStart) / getUpDuration);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float e = 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
                angle = -lieAngle * (1f - e);
            }

            float lift = 0.15f * Mathf.Sin(Mathf.Abs(angle) * Mathf.Deg2Rad);
            visual.localRotation = Quaternion.Euler(angle, 0f, wobble);
            visual.localPosition = new Vector3(0f, hop + lift, 0f);
        }

        private Vector3 Facing
        {
            get
            {
                Vector3 v = agent.velocity;
                v.y = 0f;
                if (v.sqrMagnitude > 0.05f) return v.normalized;
                Vector3 f = transform.forward;
                f.y = 0f;
                return f.normalized;
            }
        }

        private void LateUpdate()
        {
            if (!ready || State == NpcState.Stunned) return;

            // Поворачиваем охранника по направлению движения.
            Vector3 v = agent.velocity;
            v.y = 0f;
            if (v.sqrMagnitude > 0.05f)
            {
                Quaternion want = Quaternion.LookRotation(v.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }
            else if (State == NpcState.Waiting && scanAngle > 0f && !dormant)
            {
                // Стоит на месте и водит взглядом из стороны в сторону.
                float yaw = scanBaseYaw + Mathf.Sin((Time.time - waitStart) * scanSpeed) * scanAngle;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private void UpdateCone()
        {
            if (cone != null && State != NpcState.Stunned) cone.Rebuild(transform.position, transform.forward, viewDistance, viewAngle);
        }

        private bool CanSeeTarget()
        {
            if (target == null) return false;

            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 aim = target.position + Vector3.up * targetHeight;
            Vector3 flat = target.position - transform.position;
            flat.y = 0f;

            if (flat.magnitude > viewDistance) return false;
            if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

            return !Physics.Linecast(eye, aim, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 p = transform.position;
            Gizmos.DrawWireSphere(p, viewDistance);
        }
    }
}
