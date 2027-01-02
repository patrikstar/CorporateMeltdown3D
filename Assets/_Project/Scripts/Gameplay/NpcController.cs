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
    /// Поведение NPC: патруль по точкам через NavMesh, зрение, падение от пранков,
    /// реакция на тревогу. Реплики вынесены в NpcDialogue, поза падения в StunPose,
    /// все числа роли приходят из NpcProfile.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(NpcDialogue))]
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
        [SerializeField] private float viewDistance = 6f;
        [SerializeField] private float viewAngle = 70f;
        [SerializeField] private float targetHeight = 1f;
        [SerializeField] private LayerMask sightBlockers = ~0;
        [SerializeField] private float arriveDistance = 0.3f;
        [SerializeField] private float turnSpeed = 360f;

        [Header("Role (from NpcProfile)")]
        [SerializeField] private NpcRole role;
        [SerializeField] private bool canSeePlayer = true;
        [SerializeField] private bool dormantUntilPrank;
        [SerializeField] private float slipStockDelta = -1f;
        [SerializeField] private string slipLabel = "OOPS!";

        [Header("Scolding: speaks instead of catching")]
        [SerializeField] private bool scoldsInsteadOfCatching;
        [SerializeField] private float scoldCooldown = 8f;
        [SerializeField] private float scoldDuration = 2.2f;

        [Header("Alarm")]
        [SerializeField] private bool respondsToAlarms;
        [SerializeField] private float alarmSpeedMultiplier = 1.8f;
        [SerializeField] private float investigateWait = 3f;

        [Header("Scanning while waiting (0 = off)")]
        [SerializeField] private float scanAngle;
        [SerializeField] private float scanSpeed = 1.5f;

        [Header("Fall animation")]
        [SerializeField] private float fallDuration = 0.35f;
        [SerializeField] private float getUpDuration = 0.8f;
        [SerializeField] private float lieAngle = 85f;

        public static readonly List<NpcController> All = new List<NpcController>();

        private NavMeshAgent agent;
        private NpcDialogue dialogue;
        private Transform visual;
        private float stunStart;
        private float stunTotal;
        private float stunUntil;
        private int index;
        private float waitUntil;
        private float waitStart;
        private float scanBaseYaw;
        private bool dormant;
        private float nextScoldTime;
        private float scoldUntil;
        private float baseSpeed;
        private float arriveWait = -1f;
        private bool ready;
        private Vector3 spawnPos;
        private float spawnYaw;
        private bool leaving;
        private bool pendingHome;
        private Vector3 homePoint;
        private bool nightBoost;
        private HumanoidAnimator animator;
        private Seat currentSeat;
        private bool inEvent;            // идёт на событие компании или стоит на нём
        private bool urgent;             // эвакуация, вызов, уход домой: на событие не зовём
        private bool crowd;              // пришёл по письму и стоит в толпе (Summon)
        private Vector3 eventLook;
        private float eventStillSince;
        private bool reacting;
        private float reactUntil;
        private Vector3 reactPoint;
        private bool faceBase;           // довернуться к scanBaseYaw
        private float hopStart = -1f;
        private float slowUntil;
        private float slowFactor = 1f;
        private float blindUntil;

        public NpcState State { get; private set; } = NpcState.Patrol;
        public float SlipStockDelta => slipStockDelta;
        public string SlipLabel => slipLabel;
        public bool RespondsToAlarms => respondsToAlarms;
        public NpcRole Role => role;
        public bool InEvent => inEvent;
        public bool AtEvent => inEvent && State == NpcState.Waiting;
        public bool IsReacting => reacting;
        public bool IsSeated => animator != null && animator.IsSeated;
        public Transform Visual => visual;
        public bool IsInCrowd => crowd && State == NpcState.Waiting;
        public bool IsBusy => inEvent || urgent || reacting;
        public bool CanReact => ready && !dormant && !urgent && !leaving && !reacting && isActiveAndEnabled
            && (State == NpcState.Waiting || State == NpcState.Patrol || State == NpcState.Investigating);

        // ---------- настройка ----------

        /// <summary>Применяет данные роли из ассета. Реплики передаются в NpcDialogue.</summary>
        public void ApplyProfile(NpcProfile p)
        {
            role = p.role;
            canSeePlayer = p.canSeePlayer;
            viewDistance = p.viewDistance;
            viewAngle = p.viewAngle;
            scanAngle = p.scanAngle;
            scanSpeed = p.scanSpeed;
            dormantUntilPrank = p.dormantUntilPrank;
            respondsToAlarms = p.respondsToAlarms;
            alarmSpeedMultiplier = p.alarmSpeedMultiplier;
            investigateWait = p.investigateWait;
            slipStockDelta = p.slipStockDelta;
            slipLabel = p.slipLabel;
            scoldsInsteadOfCatching = p.scoldsInsteadOfCatching;
            scoldCooldown = p.scoldCooldown;
            scoldDuration = p.scoldDuration;

            NpcDialogue d = GetComponent<NpcDialogue>();
            if (d != null) d.Configure(p);
        }

        public void Configure(List<PatrolStep> steps, Transform player, LayerMask blockers)
        {
            route = steps;
            target = player;
            sightBlockers = blockers;
        }

        // ---------- жизненный цикл ----------

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            dialogue = GetComponent<NpcDialogue>();
            baseSpeed = agent.speed;
            spawnPos = transform.position;
            spawnYaw = transform.eulerAngles.y;

            // Всю графику переносим в дочерний объект: его можно наклонять и подбрасывать,
            // не трогая сам объект с NavMeshAgent.
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            var kids = new List<Transform>();
            foreach (Transform child in transform)
                if (child != visual) kids.Add(child);
            foreach (Transform child in kids) child.SetParent(visual, true);

            animator = GetComponentInChildren<HumanoidAnimator>();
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
            ReleaseSeat();
            All.Remove(this);
            AutoDoor.Actors.Remove(transform);
            GameEvents.PrankScored -= OnPrankScored;
            GameEvents.AlarmRaised -= OnAlarm;
        }

        private void Start()
        {
            ready = AgentUtil.Activate(agent);

            if (ready && dormantUntilPrank)
            {
                dormant = true;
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

        // ---------- события ----------

        /// <summary>Первый пранк будит охрану: она начинает патрулировать маршрут с начала.</summary>
        private void OnPrankScored(float delta, string label)
        {
            if (!dormant) return;
            dormant = false;

            if (State == NpcState.Waiting && route.Count > 0)
            {
                index = route.Count - 1;
                waitUntil = 0f;
            }
        }

        /// <summary>Тревога: охранник просыпается и бежит к месту крика, потом осматривается и возвращается к патрулю.</summary>
        private void OnAlarm(Vector3 position)
        {
            if (!respondsToAlarms) return;

            if (ready && dormant && State != NpcState.Stunned && State != NpcState.Alerted && State != NpcState.Scolding)
            {
                dormant = false;
            }

            SendTo(position, alarmSpeedMultiplier, -1f);
        }

        // ---------- публичные команды ----------

        /// <summary>NPC падает и теряет управление на заданное время.</summary>
        public void Slip(float seconds)
        {
            if (!ready || State == NpcState.Stunned || State == NpcState.Alerted) return;

            dialogue.Hide();
            if (animator != null) animator.StopGesture();
            inEvent = false;
            urgent = false;
            crowd = false;
            reacting = false;
            faceBase = false;

            stunTotal = Mathf.Max(seconds, fallDuration + getUpDuration + 0.5f);
            hopStart = -1f;
            stunStart = Time.time;
            stunUntil = stunStart + stunTotal;
            State = NpcState.Stunned;
            agent.isStopped = true;
            agent.ResetPath();
            GameEvents.RaiseNpcSlipped(this);
        }

        /// <summary>Сказать фразу в облачке над головой.</summary>
        public void Say(string line, float seconds)
        {
            dialogue.Say(line, seconds);
        }

        /// <summary>Жест поверх текущей позы.</summary>
        public void Gesture(NpcGesture kind, float seconds)
        {
            if (animator != null && State != NpcState.Stunned) animator.PlayGesture(kind, seconds);
        }

        // ---------- события компании ----------

        /// <summary>
        /// Позвать на событие: бросает личные дела, идёт на место и стоит, пока не вызовут LeaveEvent.
        /// false, если сейчас занят (упал, эвакуация, ругается): EventGathering позовёт ещё раз.
        /// </summary>
        public bool JoinEvent(Vector3 spot, Vector3 lookAt)
        {
            if (!CanReact || pendingHome) return false;

            ReleaseSeat();
            if (animator != null) animator.StandUp();
            if (!SendTo(spot, 1f, float.MaxValue)) return false;

            inEvent = true;
            eventLook = lookAt;
            eventStillSince = Time.time;
            return true;
        }

        /// <summary>
        /// Позвать письмом: бросает дела, идёт в толпу, стоит stay секунд лицом к lookAt и возвращается к своим делам.
        /// false, если сейчас занят.
        /// </summary>
        public bool Summon(Vector3 spot, Vector3 lookAt, float stay)
        {
            return CanReact && !pendingHome && Rush(spot, lookAt, stay, 1.25f);
        }

        /// <summary>То же, но срочно: прерывает и другой вызов. false, если лежит, ругается или уходит домой.</summary>
        public bool Rush(Vector3 spot, Vector3 lookAt, float stay, float speedMultiplier)
        {
            if (!isActiveAndEnabled || dormant || leaving) return false;
            if (!SendTo(spot, speedMultiplier, stay)) return false;

            ReleaseSeat();
            if (animator != null) animator.StandUp();

            urgent = true;
            crowd = true;
            eventLook = lookAt;
            eventStillSince = Time.time;
            return true;
        }

        /// <summary>Отправить охранника в точку и задержать там. Спящий просыпается.</summary>
        public bool Dispatch(Vector3 position, float wait)
        {
            if (!SendTo(position, alarmSpeedMultiplier, wait)) return false;
            dormant = false;
            return true;
        }

        /// <summary>Подпрыгнуть от испуга.</summary>
        public void Hop()
        {
            if (State != NpcState.Stunned) hopStart = Time.time;
        }

        /// <summary>Не видит игрока seconds секунд: ослеплён прожекторами.</summary>
        public void Blind(float seconds)
        {
            blindUntil = Time.time + seconds;
        }

        /// <summary>Идти медленнее на seconds секунд. factor меньше 1.</summary>
        public void SlowDown(float factor, float seconds)
        {
            EndSlow();
            slowFactor = factor;
            slowUntil = Time.time + seconds;
            baseSpeed *= factor;
            agent.speed *= factor;
        }

        private void EndSlow()
        {
            if (slowFactor >= 1f) return;
            baseSpeed /= slowFactor;
            agent.speed /= slowFactor;
            slowFactor = 1f;
        }

        private void UpdateHop()
        {
            const float duration = 0.5f;
            if (hopStart < 0f || State == NpcState.Stunned) return;

            float k = (Time.time - hopStart) / duration;
            visual.localPosition = k < 1f ? Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.4f) : Vector3.zero;
            if (k >= 1f) hopStart = -1f;
        }

        /// <summary>Лицо и костюм на время наливаются краской: босс в ярости.</summary>
        public void Blush(float seconds)
        {
            if (animator != null) animator.Blush(seconds);
        }

        /// <summary>Куда смотреть, стоя на событии (на говорящего или в центр).</summary>
        public void LookInEvent(Vector3 point)
        {
            eventLook = point;
        }

        /// <summary>Событие закончилось: возвращается к маршруту или за стол.</summary>
        public void LeaveEvent()
        {
            if (!inEvent) return;
            inEvent = false;
            if (State != NpcState.Waiting && State != NpcState.Investigating) return;

            EndReaction();
            GoToCurrent();
        }

        /// <summary>Свидетель пранка: останавливается, поворачивается к точке и жестикулирует. Сидящие не поворачиваются.</summary>
        public bool ReactTo(Vector3 point, NpcGesture kind, float seconds)
        {
            if (!CanReact) return false;

            reacting = true;
            reactUntil = Time.time + seconds;
            reactPoint = point;
            agent.isStopped = true;
            Gesture(kind, seconds);
            return true;
        }

        private void EndReaction()
        {
            if (!reacting) return;
            reacting = false;
            if (State == NpcState.Waiting) faceBase = true;
            else if (State == NpcState.Patrol || State == NpcState.Investigating) agent.isStopped = false;
        }

        /// <summary>Отправляет NPC проверить точку (например, пранк с сервером). Работает независимо от respondsToAlarms.</summary>
        public void CallTo(Vector3 position, float speedMultiplier = 1.4f, float waitAfter = -1f)
        {
            if (SendTo(position, speedMultiplier, waitAfter)) urgent = true;
        }

        /// <summary>Сходить по делам (кулер, кофемашина, туалет): встаёт, идёт, ждёт и возвращается к маршруту.</summary>
        public void GoOnErrand(Vector3 position, float waitSeconds, float speedMultiplier = 1f)
        {
            if (!ready || dormant) return;
            if (State != NpcState.Waiting && State != NpcState.Patrol) return;

            ReleaseSeat();
            if (animator != null) animator.StandUp();
            SendTo(position, speedMultiplier, waitSeconds);
        }

        /// <summary>Присесть на свободное место на время: идёт к месту, садится и через seconds идёт дальше по маршруту.</summary>
        public bool SitOn(Seat seat, float seconds)
        {
            if (!ready || dormant || seat == null || animator == null || seat.IsOccupied) return false;
            if (State != NpcState.Waiting && State != NpcState.Patrol) return false;

            ReleaseSeat();
            currentSeat = seat;
            seat.Reservation = this;
            animator.SitAt(seat.transform.position, seat.Yaw);
            SendTo(seat.transform.position, 1f, seconds);
            return true;
        }

        private void ReleaseSeat()
        {
            if (currentSeat == null) return;
            if (currentSeat.Reservation == this) currentSeat.Reservation = null;
            currentSeat = null;
        }

        // ---------- смена дня и события ----------

        /// <summary>Конец рабочего дня: идёт к выходу и исчезает. Если занят, уйдёт, как освободится.</summary>
        public void GoHome(Vector3 exitPosition)
        {
            if (!ready || leaving) return;

            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding)
            {
                pendingHome = true;
                homePoint = exitPosition;
                return;
            }

            leaving = true;
            homePoint = exitPosition;
            dormant = false;
            ReleaseSeat();
            if (animator != null) animator.StandUp();
            dialogue.Say("Time to go home!", 2f);
            if (SendTo(exitPosition, 1.15f, 0.01f)) urgent = true;
        }

        /// <summary>Ушедший домой раньше времени возвращается: заходит через выход и идёт на своё место.</summary>
        public void ComeBack()
        {
            pendingHome = false;
            if (!leaving) return;

            leaving = false;
            urgent = false;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (!ready || State == NpcState.Stunned) return; // упавший сам пойдёт к себе, когда встанет

            index = 0;
            GoToCurrent();
        }

        private void Vanish()
        {
            dialogue.Hide();
            gameObject.SetActive(false);
        }

        /// <summary>Утро: возвращается на своё место и к своему маршруту.</summary>
        public void ReturnToWork()
        {
            pendingHome = false;

            if (!leaving && gameObject.activeInHierarchy) return; // и не уходил

            leaving = false;
            urgent = false;
            gameObject.SetActive(true);
            if (!ready) return;

            agent.Warp(spawnPos);
            transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            index = 0;
            State = NpcState.Patrol;
            if (animator != null) animator.ResetSeat();
            GoToCurrent();
        }

        /// <summary>Ночью охранник просыпается и патрулирует быстрее; утром всё возвращается.</summary>
        public void SetNight(bool night)
        {
            if (role != NpcRole.Guard || !ready) return;

            if (night)
            {
                if (dormant)
                {
                    dormant = false;
                    if (State == NpcState.Waiting && route.Count > 0)
                    {
                        index = route.Count - 1;
                        waitUntil = 0f;
                    }
                }
                if (!nightBoost)
                {
                    nightBoost = true;
                    baseSpeed *= 1.2f;
                }
            }
            else if (nightBoost)
            {
                nightBoost = false;
                baseSpeed /= 1.2f;
            }
        }

        /// <summary>Эвакуация: встаёт из-за стола, бежит в точку сбора, ждёт и возвращается к своему маршруту.</summary>
        public void Evacuate(Vector3 assemblyPoint, float waitSeconds)
        {
            if (!ready) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;

            if (animator != null) animator.StandUp();
            if (!SendTo(assemblyPoint, 1.7f, waitSeconds)) return;
            urgent = true;
            Gesture(NpcGesture.HandsUp, 4f);
        }

        /// <summary>false, если NPC сейчас не может идти или рядом с точкой нет NavMesh.</summary>
        private bool SendTo(Vector3 position, float speedMultiplier, float waitAfter)
        {
            if (!ready) return false;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return false;
            if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) return false;

            inEvent = false;
            urgent = false;
            crowd = false;
            reacting = false;
            faceBase = false;
            arriveWait = waitAfter;
            agent.speed = baseSpeed * speedMultiplier;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
            State = NpcState.Investigating;
            return true;
        }

        /// <summary>На событии тесно: если место занято соседом, NPC останавливается рядом, а не толкается вечно.</summary>
        private bool StuckNearEventSpot()
        {
            if ((!inEvent && !crowd) || reacting || agent.velocity.sqrMagnitude > 0.04f)
            {
                eventStillSince = Time.time;
                return false;
            }
            return agent.remainingDistance < 2.5f && Time.time - eventStillSince > 1.5f;
        }

        // ---------- поведение ----------

        private void GoToCurrent()
        {
            if (route.Count == 0 || route[index].point == null) return;

            inEvent = false;
            urgent = false;
            crowd = false;
            reacting = false;
            faceBase = false;

            // Если идти далеко, встаём и отпускаем временное место. Рабочий за своим столом (цель рядом) остаётся сидеть.
            Vector3 toPoint = route[index].point.position - transform.position;
            toPoint.y = 0f;
            if (toPoint.magnitude > 0.8f)
            {
                ReleaseSeat();
                if (animator != null) animator.StandUp();
            }

            agent.isStopped = false;
            agent.speed = baseSpeed;
            agent.SetDestination(route[index].point.position);
            State = NpcState.Patrol;
        }

        private void StartScold()
        {
            State = NpcState.Scolding;
            inEvent = false;
            reacting = false;
            faceBase = false;
            agent.isStopped = true;
            scoldUntil = Time.time + scoldDuration;
            nextScoldTime = Time.time + scoldCooldown;
            dialogue.SayScold(role, scoldDuration);
        }

        private void BeginWait(float seconds)
        {
            waitUntil = Time.time + seconds;
            waitStart = Time.time;
            scanBaseYaw = transform.eulerAngles.y;
            agent.isStopped = true;
            State = NpcState.Waiting;
        }

        private void Update()
        {
            if (!ready) return;

            bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            if (!playing)
            {
                agent.isStopped = true;
                return;
            }

            if (reacting && Time.time >= reactUntil) EndReaction();
            if (slowFactor < 1f && Time.time >= slowUntil) EndSlow();
            UpdateHop();

            switch (State)
            {
                case NpcState.Patrol:
                    if (route.Count > 0 && !agent.pathPending && agent.remainingDistance <= arriveDistance)
                    {
                        BeginWait(route[index].waitSeconds);
                        if (route.Count == 1)
                        {
                            // Вернулся на постоянный пост: смотрит туда же, куда в начале уровня.
                            scanBaseYaw = spawnYaw;
                            faceBase = true;
                        }
                    }
                    break;

                case NpcState.Stunned:
                    UpdateStun();
                    break;

                case NpcState.Investigating:
                    if (!agent.pathPending && (agent.remainingDistance <= (currentSeat != null ? arriveDistance : arriveDistance + 0.4f) || StuckNearEventSpot()))
                    {
                        if (leaving)
                        {
                            Vanish();
                            return;
                        }

                        // Добежал до места: осматривается, потом идёт дальше по патрулю.
                        agent.speed = baseSpeed;
                        BeginWait(arriveWait > 0f ? arriveWait : investigateWait);
                        arriveWait = -1f;
                    }
                    break;

                case NpcState.Scolding:
                    UpdateScolding();
                    break;

                case NpcState.Waiting:
                    if (!dormant && !reacting && Time.time >= waitUntil)
                    {
                        index = (index + 1) % route.Count;
                        GoToCurrent();
                    }
                    break;
            }

            bool free = State != NpcState.Stunned && State != NpcState.Alerted && State != NpcState.Scolding;

            // Конец рабочего дня: если в момент команды NPC был занят (падал), уходим домой, как только освободится.
            if (pendingHome && free && State != NpcState.Investigating)
            {
                pendingHome = false;
                GoHome(homePoint);
                return;
            }

            dialogue.TryChatter(role, target, free && !IsBusy);

            if (canSeePlayer && (scoldsInsteadOfCatching || !DebugOptions.NoCatching) && Time.time >= blindUntil && !dormant && free && CanSeeTarget())
            {
                if (scoldsInsteadOfCatching)
                {
                    if (Time.time >= nextScoldTime) StartScold();
                }
                else if (StockTicker.SecurityAlerted)
                {
                    State = NpcState.Alerted;
                    agent.isStopped = true;
                    GameEvents.RaisePlayerSpotted(this);
                }
            }
        }

        private void UpdateStun()
        {
            StunPose.Apply(visual, Time.time - stunStart, stunTotal, fallDuration, getUpDuration, lieAngle);
            if (Time.time < stunUntil) return;

            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            agent.isStopped = false;

            if (dormant)
            {
                State = NpcState.Waiting;
                agent.isStopped = true;
                waitStart = Time.time;
                scanBaseYaw = transform.eulerAngles.y;
            }
            else if (leaving)
            {
                // Упал по дороге домой: встаёт и идёт к выходу дальше.
                State = NpcState.Waiting;
                leaving = false;
                GoHome(homePoint);
            }
            else
            {
                GoToCurrent();
            }
        }

        private void UpdateScolding()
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
                GoToCurrent();
            }
        }

        private void LateUpdate()
        {
            if (!ready || State == NpcState.Stunned) return;

            if (reacting)
            {
                if (animator == null || !animator.IsSeated) TurnTo(reactPoint);
                return;
            }

            // Поворачиваем NPC по направлению движения.
            Vector3 v = agent.velocity;
            v.y = 0f;
            if (v.sqrMagnitude > 0.05f)
            {
                Quaternion want = Quaternion.LookRotation(v.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }
            else if (AtEvent || IsInCrowd)
            {
                TurnTo(eventLook);
            }
            else if (State == NpcState.Waiting && scanAngle > 0f && !dormant)
            {
                // Стоит на месте и водит взглядом из стороны в сторону.
                float yaw = scanBaseYaw + Mathf.Sin((Time.time - waitStart) * scanSpeed) * scanAngle;
                TurnToYaw(yaw);
            }
            else if (faceBase && State == NpcState.Waiting)
            {
                if ((animator != null && animator.IsSeated) || TurnToYaw(scanBaseYaw)) faceBase = false;
            }
        }

        private void TurnTo(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.01f) TurnToYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        }

        /// <summary>Плавный поворот. true, когда довернулся.</summary>
        private bool TurnToYaw(float yaw)
        {
            Quaternion want = Quaternion.Euler(0f, yaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            return Quaternion.Angle(transform.rotation, want) < 0.5f;
        }

        private void UpdateCone()
        {
        }

        private bool CanSeeTarget()
        {
            if (target == null) return false;

            // Луч идёт горизонтально на высоте груди игрока. С высоты глаз (1.4) он проходил поверх перегородок (1.2),
            // если NPC стоял к стене ближе, чем игрок.
            Vector3 eye = transform.position + Vector3.up * targetHeight;
            Vector3 aim = target.position + Vector3.up * targetHeight;
            Vector3 flat = target.position - transform.position;
            flat.y = 0f;

            if (flat.magnitude > viewDistance * Disguise.SightFactor) return false;
            if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

            // Сидящего игрока не замечают те, кто смотрит ему в спину.
            PlayerController pc = PlayerController.Instance;
            if (pc != null && pc.IsHidden && target == pc.transform) return false;
            if (pc != null && pc.IsSeated && target == pc.transform)
            {
                Vector3 toNpc = -flat;
                if (toNpc.sqrMagnitude > 0.01f && Vector3.Dot(target.forward, toNpc.normalized) < -0.25f) return false;
            }

            return !Physics.Linecast(eye, aim, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, viewDistance);
        }
    }
}
