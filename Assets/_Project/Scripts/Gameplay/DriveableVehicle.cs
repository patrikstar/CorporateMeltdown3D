using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>Vehicle equipment: a hitch for carts, forklift forks. It is on the same object.</summary>
    public interface IVehicleTool
    {
        /// <summary>Text of the second button, or null if it is not needed now.</summary>
        string ButtonText { get; }

        /// <summary>Speed multiplier: a loaded vehicle is slower.</summary>
        float SpeedFactor { get; }

        /// <summary>
        /// What sticks out in front of the nose (forks, load): x is half the width, y is the length. Zero if
        /// nothing.
        /// </summary>
        Vector2 Front { get; }

        void Press();

        /// <summary>The driver got on (true) or off (false).</summary>
        void OnDriven(bool driven);

        /// <summary>The vehicle moved this frame. velocity in m/s.</summary>
        void AfterMove(Vector3 velocity);

        /// <summary>The vehicle hit something. velocity: the speed before the hit.</summary>
        void OnBump(Vector3 velocity);

        /// <summary>This collider does not stop the vehicle: it is hooked on or lies on the forks.</summary>
        bool Owns(Collider other);
    }

    /// <summary>
    /// A vehicle the player drives. A tap on it: get on. Then the finger works as a joystick: the vehicle turns
    /// where it pulls, and reverses if it pulls straight back. Walls and furniture stop it, people fall. The
    /// engine is heard: guards nearby come to check the noise. It does not depend on the level: the builder
    /// sets the model, size and speed.
    /// </summary>
    public class DriveableVehicle : PlayerRide
    {
        private const float BodyBottom = 0.25f;      // thresholds and floor marking below this do not stop it
        private const float ReverseEnter = 145f;     // angle between the nose and the joystick that turns on reverse
        private const float ReverseExit = 95f;
        private const float DeadZone = 0.15f;
        private const float BumpNoiseSpeed = 3.5f;
        private const float MinGrip = 0.25f;         // fraction of turning available to a standing vehicle
        private const float BackOffSeconds = 0.7f;   // blocked while the way is sideways: it backs up and turns by itself
        private const float BackOffAngle = 12f;

        [Header("Driving")]
        [SerializeField] private float maxSpeed = 5.5f;
        [SerializeField] private float reverseSpeed = 2.4f;
        [SerializeField] private float acceleration = 5f;
        [SerializeField] private float braking = 10f;
        [SerializeField] private float turnRate = 150f;

        [Header("Body")]
        [SerializeField] private Vector2 halfSize = new Vector2(0.55f, 1.05f);
        [SerializeField] private float bodyHeight = 0.85f;
        [SerializeField] private Vector3 seat = new Vector3(0f, 0f, -0.35f);
        [SerializeField] private float seatLift = 0.2f;
        [SerializeField] private Transform steeringWheel;
        [SerializeField] private NavMeshObstacle obstacle;

        [Header("Prank")]
        [SerializeField] private string prankId;
        [SerializeField] private string hitLabel = "ROAD RAGE!";

        [Header("Engine noise")]
        [SerializeField] private float noiseRadius = 11f;
        [SerializeField] private float noiseInterval = 5f;

        private readonly Collider[] overlaps = new Collider[24];
        private IVehicleTool[] tools;
        private PlayerController driver;
        private Camera cam;
        private float speed;
        private bool reversing;
        private float backOffUntil;
        private bool backOffForward;
        private float nextNoise;
        private float mountedAt;

        public bool IsDriven => driver != null;
        public float Speed => speed;
        public Vector3 Velocity => transform.forward * speed;
        public Vector2 HalfSize => halfSize;

        /// <summary>Body size: half the width and half the length. wheel may be null.</summary>
        public void Configure(Vector2 half, Vector3 seatPosition, float lift, Transform wheel, NavMeshObstacle parkedObstacle, string prank, string label)
        {
            halfSize = half;
            seat = seatPosition;
            seatLift = lift;
            steeringWheel = wheel;
            obstacle = parkedObstacle;
            prankId = prank;
            hitLabel = label;
            reach = half.y + 1.1f;
        }

        /// <summary>Its own speed (m/s) instead of the usual one.</summary>
        public void SetSpeed(float forward, float backward)
        {
            maxSpeed = forward;
            reverseSpeed = backward;
        }

        /// <summary>The longest of the things that stick out in front of the nose.</summary>
        private Vector2 Front
        {
            get
            {
                Vector2 front = Vector2.zero;
                foreach (IVehicleTool t in tools)
                    if (t.Front.y > front.y) front = t.Front;
                return front;
            }
        }

        private void Awake()
        {
            tools = GetComponents<IVehicleTool>();
            Crash.Reset();
        }

        private void OnDisable()
        {
            if (driver != null) GameInput.StickMode = false;
        }

        // ---------- sitting ----------

        public override bool TryUse()
        {
            PlayerController player = PlayerController.Instance;
            if (driver != null || player == null || !player.Mount(this, seatLift, true)) return false;

            driver = player;
            speed = 0f;
            reversing = false;
            backOffUntil = 0f;
            mountedAt = Time.time;
            nextNoise = Time.time + noiseInterval;
            if (obstacle != null) obstacle.enabled = false;
            if (Inventory.Instance != null) Inventory.Instance.ClearSelection();
            GameInput.StickMode = true;
            foreach (IVehicleTool t in tools) t.OnDriven(true);
            PlaceDriver();
            return true;
        }

        private void GetOff()
        {
            Vector3 side = transform.right * (halfSize.x + 0.85f);
            Vector3 back = transform.forward * (halfSize.y + 0.85f);
            Vector3 p = transform.position;
            if (!FindExit(p, p - side, out Vector3 exit) && !FindExit(p, p + side, out exit)
                && !FindExit(p, p - back, out exit) && !FindExit(p, p + back + transform.forward * Front.y, out exit))
            {
                PlayerController.Notify("No room to get off here");
                return;
            }

            GameInput.StickMode = false;
            PlayerController leaving = driver;
            driver = null;
            speed = 0f;
            if (obstacle != null) obstacle.enabled = true;
            foreach (IVehicleTool t in tools) t.OnDriven(false);
            leaving.Dismount(exit);
        }

        public override void HandleTap(Vector2 screenPosition)
        {
            if (driver == null) return;
            var gui = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            if (ButtonRect(0).Contains(gui))
            {
                GetOff();
                return;
            }

            IVehicleTool tool = ActiveTool();
            if (tool != null && ButtonRect(1).Contains(gui)) tool.Press();
        }

        private IVehicleTool ActiveTool()
        {
            foreach (IVehicleTool t in tools)
                if (t.ButtonText != null) return t;
            return null;
        }

        private void PlaceDriver()
        {
            driver.transform.SetPositionAndRotation(transform.TransformPoint(seat), transform.rotation);
        }

        // ---------- movement ----------

        private void Update()
        {
            if (driver == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            Steer(HackTerminal.IsOpen ? Vector3.zero : WantedDirection(), dt);
            PlaceDriver();
            foreach (IVehicleTool t in tools) t.AfterMove(Velocity);
            if (Mathf.Abs(speed) >= Crash.MinSpeed) Crash.Knock(transform, halfSize, prankId, hitLabel, Front);
            MakeNoise();
        }

        /// <summary>Where the joystick (or WASD and arrows) pulls, on the floor. Length from 0 to 1.</summary>
        private Vector3 WantedDirection()
        {
            Vector2 stick = GameInput.Stick;
            Keyboard kb = Keyboard.current;
            if (kb != null && stick == Vector2.zero)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) stick.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) stick.x -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) stick.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) stick.y -= 1f;
                stick = Vector2.ClampMagnitude(stick, 1f);
            }
            if (stick.magnitude < DeadZone) return Vector3.zero;

            if (cam == null) cam = Camera.main;
            if (cam == null) return Vector3.zero;

            // The camera tilt squeezes the vertical axis of the screen: stretch it so that the vehicle goes
            // exactly where the finger points.
            Transform view = cam.transform;
            Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
            Vector3 up = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            float squash = Mathf.Max(0.2f, -view.forward.y);
            return (right * stick.x + up * (stick.y / squash)).normalized * stick.magnitude;
        }

        private void Steer(Vector3 want, float dt)
        {
            float power = want.magnitude;
            float targetSpeed = 0f;
            float turn = 0f;

            if (power > 0f)
            {
                float angle = Vector3.SignedAngle(transform.forward, want, Vector3.up);
                reversing = Mathf.Abs(angle) > (reversing ? ReverseExit : ReverseEnter);

                float off = reversing ? Mathf.DeltaAngle(180f, angle) : angle; // how far to turn the nose or the rear
                float factor = 1f;
                foreach (IVehicleTool t in tools) factor *= t.SpeedFactor;
                targetSpeed = (reversing ? -reverseSpeed : maxSpeed * factor) * power * Mathf.Lerp(1f, 0.45f, Mathf.Abs(off) / 90f);

                if (Time.time < backOffUntil) targetSpeed = (backOffForward ? reverseSpeed : -reverseSpeed) * power;

                float grip = Mathf.Clamp(Mathf.Abs(speed) / 1.5f, MinGrip, 1f);
                turn = Mathf.Clamp(off, -turnRate * grip * dt, turnRate * grip * dt);
                if (steeringWheel != null) steeringWheel.localRotation = Quaternion.Euler(0f, Mathf.Clamp(off, -60f, 60f), 0f);
            }
            else
            {
                reversing = false;
                backOffUntil = 0f;
            }

            bool slowing = Mathf.Abs(targetSpeed) < Mathf.Abs(speed) || targetSpeed * speed < 0f;
            speed = Mathf.MoveTowards(speed, targetSpeed, (slowing ? braking : acceleration) * dt);
            float tried = speed;
            if (Move(turn, dt) || power <= 0f) return;

            // Blocked. If the nose does not point the right way yet, back up and turn: otherwise the player
            // would have to turn around by hand in a corner.
            float left = Vector3.SignedAngle(transform.forward, want, Vector3.up);
            if (reversing) left = Mathf.DeltaAngle(180f, left);
            if (Mathf.Abs(left) < BackOffAngle) return;
            backOffForward = tried < 0f;
            backOffUntil = Time.time + BackOffSeconds;
        }

        /// <summary>false if the vehicle hit something.</summary>
        private bool Move(float turn, float dt)
        {
            Quaternion rot = transform.rotation;
            Quaternion turned = Quaternion.Euler(0f, rot.eulerAngles.y + turn, 0f);
            Vector3 p = transform.position;
            Vector3 step = turned * Vector3.forward * (speed * dt);

            if (TryPlace(p + step, turned) || (turn != 0f && TryPlace(p + rot * Vector3.forward * (speed * dt), rot))) return true;

            // Blocked: slide along the wall (walls follow the axes), otherwise bounce back.
            var alongX = new Vector3(step.x, 0f, 0f);
            var alongZ = new Vector3(0f, 0f, step.z);
            bool xFirst = Mathf.Abs(step.x) > Mathf.Abs(step.z);
            Vector3 first = xFirst ? alongX : alongZ;
            Vector3 second = xFirst ? alongZ : alongX;
            foreach (Vector3 slide in new[] { first, second })
            {
                if (slide.magnitude < step.magnitude * 0.3f) continue;
                if (!TryPlace(p + slide, turned) && !TryPlace(p + slide, rot)) continue;
                speed *= Mathf.Exp(-2f * dt);
                return true;
            }

            Vector3 impact = Velocity;
            if (Mathf.Abs(speed) >= BumpNoiseSpeed) Crash.Noise(p);
            foreach (IVehicleTool t in tools) t.OnBump(impact);
            speed *= -0.3f;
            if (Mathf.Abs(speed) < 0.3f) speed = 0f;
            return false;
        }

        private bool TryPlace(Vector3 position, Quaternion rotation)
        {
            if (!IsFree(position, rotation, halfSize)) return false;

            Vector2 front = Front;
            if (front.y > 0f)
            {
                Vector3 center = position + rotation * Vector3.forward * (halfSize.y + front.y * 0.5f);
                if (!IsFree(center, rotation, new Vector2(front.x, front.y * 0.5f))) return false;
            }

            transform.SetPositionAndRotation(position, rotation);
            return true;
        }

        private bool IsFree(Vector3 center, Quaternion rotation, Vector2 size)
        {
            float midY = (BodyBottom + bodyHeight) * 0.5f;
            var half = new Vector3(size.x, (bodyHeight - BodyBottom) * 0.5f, size.y);
            int n = Physics.OverlapBoxNonAlloc(center + Vector3.up * midY, half, overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Blocks(overlaps[i])) return false;
            return true;
        }

        private bool Blocks(Collider c)
        {
            if (c.transform.IsChildOf(transform)) return false;
            if (c.GetComponentInParent<AutoDoor>() != null) return false; // door leaves swing open by themselves
            foreach (IVehicleTool t in tools)
                if (t.Owns(c)) return false;

            LuggagePile pile = c.GetComponentInParent<LuggagePile>();
            if (pile != null) return !pile.Hit(Velocity);

            BaggageCart cart = c.GetComponentInParent<BaggageCart>();
            if (cart != null)
            {
                if (speed > 0f) cart.Push(Velocity * 1.15f);
                return false;
            }
            return true;
        }

        // ---------- noise ----------

        /// <summary>Guards within the radius hear the engine and go where the vehicle was at that moment.</summary>
        private void MakeNoise()
        {
            if (Time.time < nextNoise) return;
            if (Mathf.Abs(speed) < Crash.MinSpeed || !StockTicker.SecurityAlerted) return; // until the first prank the engine surprises nobody
            nextNoise = Time.time + noiseInterval;

            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController npc = NpcController.All[i];
                if (!npc.RespondsToAlarms) continue;
                Vector3 d = npc.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > noiseRadius) continue;
                if (npc.Dispatch(transform.position, -1f)) npc.Say("Who is driving in here?!", 2.2f);
            }
        }

        // ---------- interface ----------

        /// <summary>Buttons at the bottom right: 0 gets off, 1 is the equipment. OnGUI coordinates.</summary>
        public static Rect ButtonRect(int i)
        {
            float H = Screen.height;
            float w = H * 0.26f;
            float h = H * 0.095f;
            return new Rect(Screen.width - w - H * 0.03f, H - (h + H * 0.02f) * (i + 1) - H * 0.01f, w, h);
        }

        private void OnGUI()
        {
            if (driver == null || Event.current.type != EventType.Repaint || HackTerminal.IsOpen) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float H = Screen.height;
            DrawButton(ButtonRect(0), Loc.T("GET OFF"), new Color(0.72f, 0.3f, 0.25f, 0.92f));
            IVehicleTool tool = ActiveTool();
            if (tool != null) DrawButton(ButtonRect(1), Loc.T(tool.ButtonText), new Color(0.85f, 0.55f, 0.15f, 0.92f));

            if (GameInput.StickHeld)
            {
                float r = GameInput.StickRadius;
                var o = new Vector2(GameInput.StickOrigin.x, H - GameInput.StickOrigin.y);
                UiKit.PanelOutlined(new Rect(o.x - r, o.y - r, r * 2f, r * 2f), new Color(0.07f, 0.08f, 0.12f, 0.35f), new Color(1f, 1f, 1f, 0.35f), 3f, r);
                float k = r * 0.42f;
                Vector2 knob = o + new Vector2(GameInput.Stick.x, -GameInput.Stick.y) * r;
                UiKit.Panel(new Rect(knob.x - k, knob.y - k, k * 2f, k * 2f), new Color(1f, 0.85f, 0.25f, 0.85f), k);
            }
            else if (Time.time < mountedAt + 6f)
            {
                string hint = Loc.T("Drag anywhere to drive. Drag straight back to reverse.");
                int size = Mathf.RoundToInt(H * 0.03f);
                float w = UiKit.Measure(hint, size).x + size * 1.4f;
                var pill = new Rect((Screen.width - w) * 0.5f, H * 0.74f, w, size * 1.7f);
                UiKit.PanelOutlined(pill, new Color(0.07f, 0.08f, 0.12f, 0.85f), new Color(1f, 0.85f, 0.25f, 0.6f), 2f, size * 0.75f);
                UiKit.Text(pill, hint, size, new Color(1f, 0.92f, 0.6f));
            }
        }

        private static void DrawButton(Rect r, string text, Color color)
        {
            UiKit.PanelOutlined(r, color, new Color(1f, 1f, 1f, 0.3f), 2f, r.height * 0.3f);
            UiKit.Text(r, text, Mathf.RoundToInt(r.height * 0.34f), Color.white);
        }
    }
}
