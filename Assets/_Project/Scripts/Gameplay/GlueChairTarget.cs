using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// The boss's chair. On entering the office the boss sits down at the desk for a while. If the seat has
    /// glue on it, the boss gets up together with the chair and walks slowly with it for some time.
    /// </summary>
    public class GlueChairTarget : PrankTarget
    {
        private const float OfficeRadius = 4.5f;
        private const float SitSeconds = 7f;
        private const float SitCooldown = 30f;

        // The chair is stuck behind: raised and tilted forward, its back stays behind the boss.
        private static readonly Vector3 StuckPosition = new Vector3(0f, 0.37f, -0.5f);
        private static readonly Quaternion StuckRotation = Quaternion.Euler(25f, 0f, 0f);

        [SerializeField] private Seat seat;
        [SerializeField] private Transform chair;
        [SerializeField] private GameObject glueSpot;
        [SerializeField] private float stuckSeconds = 30f;
        [SerializeField] private float slowFactor = 0.45f;
        [SerializeField] private float stockDelta = -4f;

        private NpcController sitter;
        private NpcController stuck;
        private bool glued;
        private float stuckUntil;
        private float nextSit;
        private float nextLine;

        public override bool NeedsItem => true;
        public override ItemKind RequiredItem => ItemKind.Glue;

        public void Configure(Seat bossSeat, Transform chairVisual, GameObject glue)
        {
            seat = bossSeat;
            chair = chairVisual;
            glueSpot = glue;
            reach = 1.4f;
        }

        public override bool TryUse()
        {
            if (glued || stuck != null) return false;
            if (seat.IsOccupied)
            {
                PlayerController.Notify("Someone is sitting here!");
                return false;
            }

            glued = true;
            glueSpot.SetActive(true);
            nextSit = 0f;
            return true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (stuck != null)
            {
                UpdateStuck();
                return;
            }

            if (sitter == null) InviteBoss();
            else WatchSitter();
        }

        private void InviteBoss()
        {
            if (Time.time < nextSit) return;
            foreach (NpcController n in NpcController.All)
            {
                if (n.Role != NpcRole.Boss || n.State != NpcState.Waiting || n.IsBusy) continue;
                Vector3 d = n.transform.position - seat.transform.position;
                d.y = 0f;
                if (d.magnitude > OfficeRadius || !n.SitOn(seat, SitSeconds)) continue;

                nextSit = Time.time + SitCooldown;
                sitter = n;
                return;
            }
        }

        private bool wasSeated;

        private void WatchSitter()
        {
            if (sitter.IsSeated)
            {
                wasSeated = true;
                return;
            }

            if (wasSeated)
            {
                wasSeated = false;
                if (glued) Stick(sitter);
                sitter = null;
            }
            else if (seat.Reservation != sitter)
            {
                sitter = null; // distracted on the way to the chair
            }
        }

        private void Stick(NpcController npc)
        {
            glued = false;
            stuck = npc;
            stuckUntil = Time.time + stuckSeconds;
            nextLine = Time.time + 8f;
            seat.Reservation = npc; // the chair is not there, nowhere to sit

            chair.SetParent(npc.Visual, false);
            chair.localPosition = StuckPosition;
            chair.localRotation = StuckRotation;

            npc.SlowDown(slowFactor, stuckSeconds);
            npc.Say("WHO GLUED MY CHAIR?!", 3f);
            GameEvents.RaisePrankPerformed(PrankIds.Glue);
            GameEvents.RaisePrankScored(stockDelta, "STUCK TO THE CHAIR!");
        }

        private void UpdateStuck()
        {
            if (Time.time < stuckUntil)
            {
                if (Time.time < nextLine) return;
                nextLine = Time.time + 9f;
                stuck.Say(Random.value < 0.5f ? "Stop staring. It's ergonomic." : "Nobody say a word.", 2.6f);
                return;
            }

            stuck.Say("Finally!", 2f);
            if (seat.Reservation == stuck) seat.Reservation = null;
            stuck = null;
            nextSit = Time.time + SitCooldown;

            chair.SetParent(transform, false);
            chair.localPosition = Vector3.zero;
            chair.localRotation = Quaternion.identity;
            glueSpot.SetActive(false);
        }
    }
}
