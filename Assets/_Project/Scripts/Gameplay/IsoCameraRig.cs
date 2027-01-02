using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Isometric camera: orthographic, turned by 45 degrees and tilted down. It follows the player. A drag
    /// moves it aside, and a couple of seconds later it smoothly returns to the player. A pinch or the mouse
    /// wheel changes the zoom. The camera centre stays inside the level bounds. Hierarchy: IsoCameraRig (its
    /// position is the point we look at) -> Camera.
    /// </summary>
    public class IsoCameraRig : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private Transform followTarget;
        [SerializeField] private float yaw = 45f;
        [SerializeField] private float pitch = 35f;
        [SerializeField] private float distance = 60f;

        [Header("Zoom (orthographic size)")]
        [SerializeField] private float minSize = 3.5f;
        [SerializeField] private float maxSize = 20f;
        [SerializeField] private float startSize = 9f;

        [Header("Follow")]
        [SerializeField] private float recenterDelay = 2.5f;
        [SerializeField] private float recenterSpeed = 2.5f;

        [Header("Limits of the camera center (world X/Z)")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-20f, -14f);
        [SerializeField] private Vector2 boundsMax = new Vector2(20f, 14f);

        [SerializeField] private float smoothing = 14f;

        private Vector3 offset;
        private Vector3 targetPosition;
        private float targetSize;
        private float lastDragTime = -100f;

        public void Configure(Camera camera, Transform target, Vector2 min, Vector2 max)
        {
            cam = camera;
            followTarget = target;
            boundsMin = min;
            boundsMax = max;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = startSize;
            }
        }

        /// <summary>
        /// Sets the camera rotation and position relative to the rig. Also called from the editor.
        /// </summary>
        public void ApplyRig()
        {
            if (cam == null) return;

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Quaternion tilt = Quaternion.Euler(pitch, 0f, 0f);
            cam.transform.localRotation = tilt;
            cam.transform.localPosition = tilt * new Vector3(0f, 0f, -distance);
        }

        private void Awake()
        {
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (cam == null) return;

            cam.orthographic = true;
            ApplyRig();

            if (followTarget != null)
            {
                targetPosition = Flat(followTarget.position);
                transform.position = targetPosition;
            }
            else
            {
                targetPosition = transform.position;
            }

            targetSize = Mathf.Clamp(startSize, minSize, maxSize);
            cam.orthographicSize = targetSize;
        }

        private void OnEnable()
        {
            GameInput.Dragged += OnDragged;
            GameInput.Zoomed += OnZoomed;
        }

        private void OnDisable()
        {
            GameInput.Dragged -= OnDragged;
            GameInput.Zoomed -= OnZoomed;
        }

        private static Vector3 Flat(Vector3 v)
        {
            return new Vector3(v.x, 0f, v.z);
        }

        public void FocusOn(Vector3 worldPoint)
        {
            offset = followTarget != null ? Flat(worldPoint) - Flat(followTarget.position) : Vector3.zero;
            targetPosition = Flat(worldPoint);
            lastDragTime = Time.unscaledTime;
        }

        private void OnDragged(Vector2 deltaPixels)
        {
            if (cam == null) return;

            float unitsPerPixel = 2f * cam.orthographicSize / Screen.height;

            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

            // The camera tilt stretches a vertical screen offset on the ground.
            float verticalScale = 1f / Mathf.Max(0.2f, Mathf.Sin(pitch * Mathf.Deg2Rad));

            Vector3 move = -(right * (deltaPixels.x * unitsPerPixel) + forward * (deltaPixels.y * unitsPerPixel * verticalScale));

            if (followTarget != null) offset += move;
            else targetPosition += move;

            lastDragTime = Time.unscaledTime;
        }

        private void OnZoomed(float amount)
        {
            targetSize = Mathf.Clamp(targetSize * Mathf.Exp(-amount), minSize, maxSize);
        }

        private void LateUpdate()
        {
            if (cam == null) return;

            if (followTarget != null)
            {
                // After a pause without dragging the offset smoothly goes to zero, and the camera is above the
                // player again.
                if (Time.unscaledTime - lastDragTime > recenterDelay)
                    offset = Vector3.Lerp(offset, Vector3.zero, 1f - Mathf.Exp(-recenterSpeed * Time.unscaledDeltaTime));

                targetPosition = Flat(followTarget.position) + offset;
            }

            targetPosition.x = Mathf.Clamp(targetPosition.x, boundsMin.x, boundsMax.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z, boundsMin.y, boundsMax.y);
            targetPosition.y = 0f;

            // At the bounds the offset does not grow any further.
            if (followTarget != null) offset = targetPosition - Flat(followTarget.position);

            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPosition, k);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, k);
        }
    }
}
