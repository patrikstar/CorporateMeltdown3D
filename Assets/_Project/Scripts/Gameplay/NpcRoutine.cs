using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    public enum NpcRoutineKind { None, Worker, Walker }

    /// <summary>
    /// Everyday errands of NPCs. Worker: sits at the desk, gets up from time to time, goes to the cooler, the
    /// coffee machine or the toilet and returns. Walker: follows a route and sometimes sits down on a free
    /// chair or sofa nearby. Decisions are rare (once a second), NpcController keeps the movement state.
    /// </summary>
    [RequireComponent(typeof(NpcController))]
    public class NpcRoutine : MonoBehaviour
    {
        [SerializeField] private NpcRoutineKind kind = NpcRoutineKind.Worker;
        [SerializeField] private float minInterval = 25f;
        [SerializeField] private float maxInterval = 60f;
        [SerializeField] private float seatSearchRadius = 7f;

        private NpcController npc;
        private float nextDecision;
        private float nextCheck;
        private RoutinePoint errand;

        public void Configure(NpcRoutineKind routineKind, float min, float max)
        {
            kind = routineKind;
            minInterval = min;
            maxInterval = max;
        }

        private void Awake()
        {
            npc = GetComponent<NpcController>();
        }

        private void Start()
        {
            ScheduleNext(0.4f);
        }

        private void ScheduleNext(float scale = 1f)
        {
            nextDecision = Time.time + Random.Range(minInterval, maxInterval) * scale;
        }

        private void Update()
        {
            if (kind == NpcRoutineKind.None || Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;

            if (GameManager_NotPlaying()) return;

            // Errands wait during an event, an evacuation or a reaction.
            if (npc.IsBusy)
            {
                errand = null;
                if (Time.time >= nextDecision) ScheduleNext(0.3f);
                return;
            }

            // A line at the cooler or coffee machine on arrival.
            if (errand != null && npc.State == NpcState.Waiting)
            {
                Vector3 d = errand.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < 1.6f)
                {
                    string line = errand.RandomLine;
                    if (line != null && Random.value < 0.6f) npc.Say(line, 2.2f);
                    if (errand.Kind != RoutineKind.Restroom) npc.Gesture(NpcGesture.Drink, 3.5f);
                    errand = null;
                }
            }

            if (Time.time < nextDecision) return;
            if (npc.State != NpcState.Waiting && !(kind == NpcRoutineKind.Walker && npc.State == NpcState.Patrol))
            {
                nextDecision = Time.time + 3f;
                return;
            }

            if (kind == NpcRoutineKind.Worker) TakeBreak();
            else TrySit();
        }

        private static bool GameManager_NotPlaying()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && !gm.IsPlaying;
        }

        private void TakeBreak()
        {
            RoutinePoint best = null;
            float bestScore = float.MaxValue;

            foreach (RoutinePoint p in RoutinePoint.All)
            {
                if (Time.time < p.BusyUntil) continue;
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                // Prefer near points, but with noise, so that not everyone goes to the same one.
                float score = d.magnitude + Random.value * 12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            if (best == null)
            {
                ScheduleNext(0.5f);
                return;
            }

            float wait = best.RandomWait;
            best.BusyUntil = Time.time + wait + 8f;
            errand = best;
            npc.GoOnErrand(best.transform.position, wait, 1f);
            ScheduleNext();
        }

        private void TrySit()
        {
            Seat best = null;
            float bestScore = float.MaxValue;

            foreach (Seat s in Seat.All)
            {
                if (s.IsOccupied) continue;
                Vector3 d = s.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > seatSearchRadius) continue;

                float score = d.magnitude + Random.value * 4f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }

            if (best != null && Random.value < 0.7f) npc.SitOn(best, Random.Range(8f, 16f));
            ScheduleNext();
        }
    }
}
