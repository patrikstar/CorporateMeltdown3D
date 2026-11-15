using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Изометрическая камера: ортографическая, поворот 45 градусов, наклон вниз.
    /// Перетаскивание панорамирует, щипок (или колесо мыши) зумит, всё в границах уровня.
    /// Иерархия: IsoCameraRig (позиция - точка, куда смотрим) -> Camera.
    /// </summary>
    public class IsoCameraRig : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private float yaw = 45f;
        [SerializeField] private float pitch = 35f;
        [SerializeField] private float distance = 40f;

        [Header("Zoom (orthographic size)")]
        [SerializeField] private float minSize = 3.5f;
        [SerializeField] private float maxSize = 13f;
        [SerializeField] private float startSize = 11f;

        [Header("Pan limits (world X/Z)")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-12f, -8f);
        [SerializeField] private Vector2 boundsMax = new Vector2(12f, 8f);

        [SerializeField] private float smoothing = 14f;

        private Vector3 targetPosition;
        private float targetSize;

        public void Configure(Camera camera)
        {
            cam = camera;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = startSize;
            }
        }

        /// <summary>Выставляет поворот и положение камеры относительно рига. Вызывается и из редактора.</summary>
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

            targetPosition = transform.position;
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

        public void FocusOn(Vector3 worldPoint)
        {
            targetPosition = new Vector3(worldPoint.x, 0f, worldPoint.z);
        }

        private void OnDragged(Vector2 deltaPixels)
        {
            if (cam == null) return;

            float unitsPerPixel = 2f * cam.orthographicSize / Screen.height;

            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

            // Вертикальный сдвиг на экране растянут на земле из-за наклона камеры.
            float verticalScale = 1f / Mathf.Max(0.2f, Mathf.Sin(pitch * Mathf.Deg2Rad));

            Vector3 move = -(right * (deltaPixels.x * unitsPerPixel) + forward * (deltaPixels.y * unitsPerPixel * verticalScale));
            targetPosition += move;
        }

        private void OnZoomed(float amount)
        {
            targetSize = Mathf.Clamp(targetSize * Mathf.Exp(-amount), minSize, maxSize);
        }

        private void LateUpdate()
        {
            if (cam == null) return;

            targetPosition.x = Mathf.Clamp(targetPosition.x, boundsMin.x, boundsMax.x);
            targetPosition.z = Mathf.Clamp(targetPosition.z, boundsMin.y, boundsMax.y);
            targetPosition.y = 0f;

            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPosition, k);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, k);
        }
    }
}
