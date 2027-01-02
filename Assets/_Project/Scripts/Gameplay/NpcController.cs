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
    /// NPC behaviour: patrol through NavMesh points, sight, falls from pranks, reaction to alarms. Lines are in
    /// NpcDialogue, the falling pose is in StunPose, and all role numbers come from NpcProfile.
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
        private bool inEvent;            // goes to a company event or stands at it
        private bool urgent;             // evacuation, a call, going home: not called to events
        private bool crowd;              // came because of an email and stands in the crowd (Summon)
        private Vector3 eventLook;
        private float eventStillSince;
        private bool reacting;
        private float reactUntil;
        private Vector3 reactPoint;
        private bool faceBase;           // turn to scanBaseYaw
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

        // ---------- setup ----------

        /// <summary>Applies the role data from the asset. Lines go to NpcDialogue.</summary>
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

        // ---------- lifecycle ----------

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            dialogue = GetComponent<NpcDialogue>();
            baseSpeed = agent.speed;
            spawnPos = transform.position;
            spawnYaw = transform.eulerAngles.y;

            // Move all graphics into a child object: it can be tilted and bounced without touching the object
            // with the NavMeshAgent.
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

        // ---------- events ----------

        /// <summary>The first prank wakes the guards: they start patrolling the route from its beginning.</summary>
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

        /// <summary>
        /// Alarm: the guard wakes up and runs to the scream, then looks around and returns to the patrol.
        /// </summary>
        private void OnAlarm(Vector3 position)
        {
            if (!respondsToAlarms) return;

            if (ready && dormant && State != NpcState.Stunned && State != NpcState.Alerted && State != NpcState.Scolding)
            {
                dormant = false;
            }

            SendTo(position, alarmSpeedMultiplier, -1f);
        }

        // ---------- public commands ----------

        /// <summary>The NPC falls and loses control for the given time.</summary>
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

        /// <summary>Says a line in the bubble above the head.</summary>
        public void Say(string line, float seconds)
        {
            dialogue.Say(line, seconds);
        }

        /// <summary>A gesture over the current pose.</summary>
        public void Gesture(NpcGesture kind, float seconds)
        {
            if (animator != null && State != NpcState.Stunned) animator.PlayGesture(kind, seconds);
        }

        // ---------- company events ----------

        /// <summary>
        /// Calls to an event: drops personal business, goes to the spot and stands there until LeaveEvent is
        /// called. false if busy now (fallen, evacuating, scolding): EventGathering will call again.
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
        /// Calls by email: drops everything, goes to the crowd, stands for stay seconds facing lookAt and
        /// returns to their own business. false if busy now.
        /// </summary>
        public bool Summon(Vector3 spot, Vector3 lookAt, float stay)
        {
            return CanReact && !pendingHome && Rush(spot, lookAt, stay, 1.25f);
        }

        /// <summary>
        /// The same but urgent: also interrupts another call. false if the NPC is lying, scolding or going
        /// home.
        /// </summary>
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

        /// <summary>Sends a guard to a point and keeps them there. A sleeping guard wakes up.</summary>
        public bool Dispatch(Vector3 position, float wait)
        {
            if (!SendTo(position, alarmSpeedMultiplier, wait)) return false;
            dormant = false;
            return true;
        }

        /// <summary>Jumps from fright.</summary>
        public void Hop()
        {
            if (State != NpcState.Stunned) hopStart = Time.time;
        }

        /// <summary>Does not see the player for the given number of seconds: blinded by spotlights.</summary>
        public void Blind(float seconds)
        {
            blindUntil = Time.time + seconds;
        }

        /// <summary>Walks slower for the given number of seconds. factor is less than 1.</summary>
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

        /// <summary>The face and the suit turn red for a while: the boss is furious.</summary>
        public void Blush(float seconds)
        {
            if (animator != null) animator.Blush(seconds);
        }

        /// <summary>Where to look while standing at an event (at the speaker or at the centre).</summary>
        public void LookInEvent(Vector3 point)
        {
            eventLook = point;
        }

        /// <summary>The event is over: returns to the route or to the desk.</summary>
        public void LeaveEvent()
        {
            if (!inEvent) return;
            inEvent = false;
            if (State != NpcState.Waiting && State != NpcState.Investigating) return;

            EndReaction();
            GoToCurrent();
        }

        /// <summary>
        /// Witness of a prank: stops, turns to the point and gestures. Those who sit do not turn.
        /// </summary>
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

        /// <summary>
        /// Sends the NPC to check a point (for example, the server prank). Works regardless of
        /// respondsToAlarms.
        /// </summary>
        public void CallTo(Vector3 position, float speedMultiplier = 1.4f, float waitAfter = -1f)
        {
            if (SendTo(position, speedMultiplier, waitAfter)) urgent = true;
        }

        /// <summary>
        /// Goes on an errand (cooler, coffee machine, toilet): gets up, walks, waits and returns to the route.
        /// </summary>
        public void GoOnErrand(Vector3 position, float waitSeconds, float speedMultiplier = 1f)
        {
            if (!ready || dormant) return;
            if (State != NpcState.Waiting && State != NpcState.Patrol) return;

            ReleaseSeat();
            if (animator != null) animator.StandUp();
            SendTo(position, speedMultiplier, waitSeconds);
        }

        /// <summary>
        /// Sits on a free seat for a while: walks to it, sits down and goes on along the route after the given
        /// number of seconds.
        /// </summary>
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

        // ---------- change of day and events ----------

        /// <summary>
        /// End of the working day: goes to the exit and disappears. If busy, leaves as soon as free.
        /// </summary>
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

        /// <summary>
        /// An NPC who went home early returns: comes in through the exit and goes to their place.
        /// </summary>
        public void ComeBack()
        {
            pendingHome = false;
            if (!leaving) return;

            leaving = false;
            urgent = false;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (!ready || State == NpcState.Stunned) return; // a fallen one will go to their place after getting up

            index = 0;
            GoToCurrent();
        }

        private void Vanish()
        {
            dialogue.Hide();
            gameObject.SetActive(false);
        }

        /// <summary>Morning: returns to their place and their route.</summary>
        public void ReturnToWork()
        {
            pendingHome = false;

            if (!leaving && gameObject.activeInHierarchy) return; // never left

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

        /// <summary>
        /// At night the guard wakes up and patrols faster; in the morning everything returns to normal.
        /// </summary>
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

        /// <summary>
        /// Evacuation: gets up from the desk, runs to the assembly point, waits and returns to the route.
        /// </summary>
        public void Evacuate(Vector3 assemblyPoint, float waitSeconds)
        {
            if (!ready) return;
            if (State == NpcState.Stunned || State == NpcState.Alerted || State == NpcState.Scolding) return;

            if (animator != null) animator.StandUp();
            if (!SendTo(assemblyPoint, 1.7f, waitSeconds)) return;
            urgent = true;
            Gesture(NpcGesture.HandsUp, 4f);
        }

        /// <summary>false if the NPC cannot walk now or there is no NavMesh near the point.</summary>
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

        /// <summary>
        /// Events are crowded: if the spot is taken by a neighbour, the NPC stops next to it instead of pushing
        /// forever.
        /// </summary>
        private bool StuckNearEventSpot()
        {
            if ((!inEvent && !crowd) || reacting || agent.velocity.sqrMagnitude > 0.04f)
            {
                eventStillSince = Time.time;
                return false;
            }
            return agent.remainingDistance < 2.5f && Time.time - eventStillSince > 1.5f;
        }

        // ---------- behaviour ----------

        private void GoToCurrent()
        {
            if (route.Count == 0 || route[index].point == null) return;

            inEvent = false;
            urgent = false;
            crowd = false;
            reacting = false;
            faceBase = false;

            // For a long way, get up and release the temporary seat. A worker at their own desk (the target is
            // near) stays seated.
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
                            // Back at the permanent post: looks the same way as at the start of the level.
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

                        // Reached the place: looks around, then goes on with the patrol.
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

            // End of the working day: if the NPC was busy (falling) when the command came, go home as soon as
            // free.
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
                // Fell on the way home: gets up and goes on to the exit.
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
            // Turns to the player, scolds, then goes on.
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

            // Turn the NPC in the direction of movement.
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
                // Stands still and looks from side to side.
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

        /// <summary>A smooth turn. true when it is finished.</summary>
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

            // The ray goes horizontally at the height of the player's chest. From eye height (1.4) it passed
            // above the partitions (1.2) when the NPC stood closer to the wall than the player.
            Vector3 eye = transform.position + Vector3.up * targetHeight;
            Vector3 aim = target.position + Vector3.up * targetHeight;
            Vector3 flat = target.position - transform.position;
            flat.y = 0f;

            if (flat.magnitude > viewDistance * Disguise.SightFactor) return false;
            if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

            // A sitting player is not noticed by those who look at their back.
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
