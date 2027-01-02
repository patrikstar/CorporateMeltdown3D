using UnityEngine;
using UnityEngine.AI;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Procedural human animation: walking (legs and arms swing with the agent's speed), standing and sitting
    /// at a desk (legs forward, hands on the keyboard), gestures. Elbows, torso, feet and head are optional:
    /// without them (a scene built by an old builder) the character just moves in a simpler way.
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

        // Multiplier for stepRate: the overall step tempo without rebuilding scenes (stepRate is already
        // serialized there).
        private const float StepRateScale = 0.6f;

        // Multiplier for legSwing for the same reason: with feet on the floor the full swing makes the step too
        // wide.
        private const float LegSwingScale = 0.8f;

        // How much the pelvis drops on a wide step: 1 keeps the feet on the floor, less makes the walk softer.
        private const float StepDrop = 0.7f;
        private const float ThighLength = 0.47f;
        private const float ShinLength = 0.48f;

        // From the elbow to the middle of the palm.
        private const float ForearmLength = 0.31f;
        // Free arms are slightly away from the torso.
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

        /// <summary>Model offset that puts a sitting person's pelvis at seat height for any body height.</summary>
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

        /// <summary>
        /// Restores the "home" pose after a teleport: sits if the person has their own workplace.
        /// </summary>
        public void ResetSeat()
        {
            seatPos = baseSeatPos;
            seatYaw = baseSeatYaw;
            homeSeated = baseHomeSeated;
            awayFromSeat = true;
            seated = baseHomeSeated;
            transform.localPosition = seated ? SeatedPosition : Vector3.zero;
        }

        /// <summary>A temporary seat (chair, sofa): the NPC sits down after coming up to it and stopping.</summary>
        public void SitAt(Vector3 position, float yaw)
        {
            seatPos = position;
            seatYaw = yaw;
            homeSeated = true;
            awayFromSeat = true;
        }

        /// <summary>
        /// Get up from the desk (evacuation). The NPC sits down again after returning to their own place.
        /// </summary>
        public void StandUp()
        {
            if (!homeSeated) return;

            // Release the temporary seat: the base seat, if there is one, is "home" again.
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

            // Do not sit back right after getting up: first the NPC has to move away from the seat.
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

        /// <summary>
        /// Sit down or get up on command (the player on a chair, sofa or bed). typing: hands on the keyboard,
        /// otherwise relaxed.
        /// </summary>
        public void SetSeated(bool value, bool typing = true)
        {
            seated = value;
            typingPose = typing;
            transform.localPosition = value ? SeatedPosition : Vector3.zero;
        }

        /// <summary>
        /// A gesture over the pose for the given number of seconds. Gestures fade while walking, except raised
        /// arms.
        /// </summary>
        public void PlayGesture(NpcGesture kind, float seconds)
        {
            gesture = kind;
            gestureStart = Time.time;
            gestureUntil = Time.time + seconds;
        }

        /// <summary>
        /// The character turns red for the given number of seconds. The shared material does not change, so
        /// other NPCs stay the same.
        /// </summary>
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

        /// <summary>Pose of one arm: shoulder rotation and elbow bend.</summary>
        private struct ArmPose
        {
            public Quaternion shoulder, elbow;
        }

        /// <summary>
        /// An arm of the base pose. swing: shoulder angle forward and back (minus is forward), bend: elbow
        /// bend, twist: turns the palm down. side: -1 left, 1 right.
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
        /// The palm reaches for a point (in model coordinates: floor 0, shoulders about 1.42, face 1.67, +Z
        /// forward). The elbow goes towards hint. The pose is computed from the shoulder, so it fits people of
        /// any width.
        /// </summary>
        private ArmPose Reach(Transform arm, Transform elbow, Vector3 target, Vector3 hint)
        {
            float upper = -elbow.localPosition.y;
            Vector3 shoulder = arm.localPosition;
            if (spine != null) shoulder += spine.localPosition;
            Vector3 d = target - shoulder;
            float dist = Mathf.Clamp(d.magnitude, 0.12f, (upper + ForearmLength) * 0.995f);
            Vector3 dir = d.normalized;

            // The shoulder-elbow-palm triangle by the law of cosines.
            float cos = (upper * upper + dist * dist - ForearmLength * ForearmLength) / (2f * upper * dist);
            float angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            Vector3 side = Vector3.ProjectOnPlane(hint, dir).normalized;
            Vector3 upperDir = dir * Mathf.Cos(angle) + side * Mathf.Sin(angle);

            Vector3 foreDir = (dir * dist - upperDir * upper).normalized;
            float bend = Vector3.Angle(upperDir, foreDir);

            // The arm points along -Y, the elbow bends towards +Z.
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

        /// <summary>
        /// Arms of the base pose with the gesture applied, plus the tilt of the torso and the head.
        /// </summary>
        private void ApplyArms(ArmPose l, ArmPose r, float speed)
        {
            // The head lives on its own: it slowly looks around.
            float look = Mathf.Sin(Time.time * 0.7f + seed) * Mathf.Sin(Time.time * 0.31f + seed * 2f) * 14f;
            float nod = Mathf.Sin(Time.time * 1.3f + seed) * 1.5f;

            // Blinking: the eyes flatten for a moment.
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

            // Points for the palms: X right, Y up, Z forward, in metres.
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

        /// <summary>How much higher than a straight leg the foot is at these hip and knee angles.</summary>
        private static float LegReach(float hip, float knee)
        {
            return ThighLength * Mathf.Cos(hip * Mathf.Deg2Rad) + ShinLength * Mathf.Cos((hip + knee) * Mathf.Deg2Rad);
        }

        /// <summary>
        /// The foot is levelled to the floor: in front the toe is slightly raised, behind the heel lifts more.
        /// leg: tilt of the shin.
        /// </summary>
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
            // Safety net: if the agent has started to move (any walk command) in a sitting pose, get up, so
            // that the NPC does not slide while sitting. The player is controlled separately: their agent is
            // disabled.
            if (seated && agent != null && agent.enabled && agent.isOnNavMesh
                && (agent.velocity.magnitude > 0.35f || (agent.hasPath && !agent.isStopped && agent.desiredVelocity.magnitude > 0.35f)))
            {
                seated = false;
                awayFromSeat = false;
                transform.localPosition = Vector3.zero;
            }

            SitBackIfHome();
            UpdateBlush();

            // The pose is not computed off screen, nobody sees it. A shadow in the frame counts as visible too.
            if (!IsVisible()) return;

            if (seated)
            {
                // Sitting: thighs forward, shins down, elbows bent, hands "type" slightly above the keyboard or
                // lie on the knees.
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

            // Shoulders move against the pelvis. Standing: breathing and shifting weight from foot to foot.
            float idle = 1f - blend;
            bodyPitch = 3f * blend + Mathf.Sin(Time.time * 1.6f + seed) * 0.8f * idle;
            bodyYaw = -s * 7f * blend;
            bodyRoll = Mathf.Sin(Time.time * 0.6f + seed) * 1.5f * idle;

            // On a wide step the pelvis drops, otherwise straight legs leave the floor.
            float reach = Mathf.Max(LegReach(-hip, knee), LegReach(hip, kneeOther));
            transform.localPosition = new Vector3(0f, (reach - ThighLength - ShinLength) * StepDrop * transform.localScale.y, 0f);

            // The arm moves against the leg. The elbow bends more when the arm is in front.
            float arm = s * armSwing * blend;
            float bendBase = Mathf.Lerp(10f, 24f, blend);
            ArmPose left = Relaxed(-1f, arm, bendBase - arm * 0.5f);
            ArmPose right = Relaxed(1f, -arm, bendBase + arm * 0.5f + 4f * idle);
            if (idle > 0f) StandAtEase(ref left, ref right, idle);
            ApplyArms(left, right, speed);
        }

        /// <summary>
        /// Standing pose: the weight is on one leg, the other is slightly bent. From time to time a hand goes
        /// to the waist or the hands meet in front. Everyone changes poses at their own pace.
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
