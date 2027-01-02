using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// A baggage belt the player can ride. The player lies down between suitcases and nobody sees them. A tap
    /// on the screen jumps off, and at the end of the belt the player gets off automatically.
    /// </summary>
    public class BaggageBelt : PlayerRide
    {
        [SerializeField] private Transform[] parcels = new Transform[0];
        [SerializeField] private Transform cover;      // suitcases the player hides behind
        [SerializeField] private Vector3 beltStart;
        [SerializeField] private Vector3 beltEnd;
        [SerializeField] private Vector3 exitSide = Vector3.forward;
        [SerializeField] private float speed = 1.7f;

        private const float EndMargin = 1f;            // there are housings with curtains at the start and the end

        private PlayerController rider;
        private float[] along;
        private float riderAlong;
        private float mountedAt;

        public override bool HidesPlayer => rider != null;

        /// <summary>start and end: the top of the belt. side: where to get off.</summary>
        public void Configure(Transform[] beltParcels, Transform hidingBags, Vector3 start, Vector3 end, Vector3 side)
        {
            parcels = beltParcels;
            cover = hidingBags;
            beltStart = start;
            beltEnd = end;
            exitSide = side;
            reach = 1.9f;
        }

        private float Length => Vector3.Distance(beltStart, beltEnd);
        private Vector3 Direction => (beltEnd - beltStart).normalized;

        private void Start()
        {
            along = new float[parcels.Length];
            for (int i = 0; i < parcels.Length; i++) along[i] = Length * i / parcels.Length;
            if (cover != null) cover.gameObject.SetActive(false);
        }

        public override bool TryUse()
        {
            PlayerController player = PlayerController.Instance;
            if (rider != null || player == null) return false;

            float at = Vector3.Dot(player.transform.position - beltStart, Direction);
            if (!player.Mount(this, 0f, false)) return false;

            rider = player;
            riderAlong = Mathf.Clamp(at, EndMargin, Length - EndMargin);
            mountedAt = Time.time;
            if (cover != null) cover.gameObject.SetActive(true);
            PlaceRider();
            return true;
        }

        public override void HandleTap(Vector2 screenPosition)
        {
            if (rider == null || Time.time < mountedAt + 0.5f) return;
            if (!TryLeave()) PlayerController.Notify("Can't jump off here");
        }

        private bool TryLeave()
        {
            Vector3 p = rider.transform.position;
            if (!FindExit(p, p + exitSide * 1.3f, out Vector3 exit)) return false;

            PlayerController leaving = rider;
            rider = null;
            if (cover != null) cover.gameObject.SetActive(false);
            leaving.Dismount(exit);
            return true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float length = Length;
            float step = speed * Time.deltaTime;
            for (int i = 0; i < parcels.Length; i++)
            {
                along[i] = Mathf.Repeat(along[i] + step, length);
                parcels[i].position = beltStart + Direction * along[i] + Vector3.up * (parcels[i].lossyScale.y * 0.5f);

                // A suitcase does not pass through the player.
                bool visible = rider == null || Mathf.Abs(along[i] - riderAlong) > 1.1f;
                if (parcels[i].gameObject.activeSelf != visible) parcels[i].gameObject.SetActive(visible);
            }

            if (rider == null) return;
            riderAlong = Mathf.Min(riderAlong + step, length - EndMargin);
            PlaceRider();
            if (riderAlong >= length - EndMargin - 0.01f) TryLeave();
        }

        private void PlaceRider()
        {
            Vector3 p = beltStart + Direction * riderAlong;
            // A sitting player's pelvis is 0.53 above the root, so the root is sunk: the player sits on the
            // belt itself.
            rider.transform.SetPositionAndRotation(p + Vector3.down * 0.35f, Quaternion.LookRotation(Direction, Vector3.up));
            if (cover != null) cover.SetPositionAndRotation(p, Quaternion.LookRotation(Direction, Vector3.up));
        }

        private void OnGUI()
        {
            if (rider == null || Event.current.type != EventType.Repaint || HackTerminal.IsOpen) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            string text = Loc.T("Hidden among the bags. Tap to jump off.");
            float H = Screen.height;
            int size = Mathf.RoundToInt(H * 0.03f);
            float w = UiKit.Measure(text, size).x + size * 1.4f;
            var r = new Rect((Screen.width - w) * 0.5f, H * 0.74f, w, size * 1.7f);
            UiKit.PanelOutlined(r, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(0.45f, 1f, 0.55f, 0.5f), 2f, size * 0.75f);
            UiKit.Text(r, text, size, new Color(0.7f, 1f, 0.75f));
        }
    }
}
