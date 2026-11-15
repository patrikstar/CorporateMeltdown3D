using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CorporateMeltdown.Core
{
    /// <summary>
    /// Единая точка ввода. Превращает мышь (редактор) и тачскрин (телефон) в три события:
    /// Tapped (короткий тап), Dragged (перетаскивание для панорамы камеры), Zoomed (щипок или колесо мыши).
    /// Остальной код подписывается на эти события и не знает про устройство ввода.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static event Action<Vector2> Tapped;   // позиция на экране в пикселях
        public static event Action<Vector2> Dragged;  // сдвиг на экране в пикселях
        public static event Action<float> Zoomed;     // > 0 приблизить, < 0 отдалить

        [SerializeField] private float dragThresholdPixels = 14f;
        [SerializeField] private float maxTapSeconds = 0.5f;

        private bool pressing;
        private bool dragging;
        private bool pinching;
        private Vector2 pressStart;
        private float pressTime;
        private float prevPinchDistance;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            IReadOnlyList<ETouch> touches = ETouch.activeTouches;
            if (touches.Count > 0)
            {
                HandleTouches(touches);
                return;
            }

            pinching = false;
            HandleMouse();
        }

        private void HandleTouches(IReadOnlyList<ETouch> touches)
        {
            if (touches.Count >= 2)
            {
                float distance = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (!pinching)
                {
                    pinching = true;
                    pressing = false;
                    dragging = false;
                    prevPinchDistance = distance;
                }
                else
                {
                    float delta = distance - prevPinchDistance;
                    prevPinchDistance = distance;
                    if (Mathf.Abs(delta) > 0.01f) Zoomed?.Invoke(delta / Screen.height * 2.5f);
                }
                return;
            }

            ETouch touch = touches[0];

            if (pinching)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) pinching = false;
                return;
            }

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    pressing = true;
                    dragging = false;
                    pressStart = touch.screenPosition;
                    pressTime = Time.unscaledTime;
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (!pressing) break;
                    if (!dragging && (touch.screenPosition - pressStart).magnitude > dragThresholdPixels) dragging = true;
                    if (dragging) Dragged?.Invoke(touch.delta);
                    break;

                case TouchPhase.Ended:
                    if (pressing && !dragging && Time.unscaledTime - pressTime <= maxTapSeconds)
                        Tapped?.Invoke(touch.screenPosition);
                    pressing = false;
                    dragging = false;
                    break;

                case TouchPhase.Canceled:
                    pressing = false;
                    dragging = false;
                    break;
            }
        }

        private void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 position = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressing = true;
                dragging = false;
                pressStart = position;
                pressTime = Time.unscaledTime;
            }
            else if (pressing && mouse.leftButton.isPressed)
            {
                if (!dragging && (position - pressStart).magnitude > dragThresholdPixels) dragging = true;
                if (dragging) Dragged?.Invoke(mouse.delta.ReadValue());
            }

            if (pressing && mouse.leftButton.wasReleasedThisFrame)
            {
                if (!dragging && Time.unscaledTime - pressTime <= maxTapSeconds) Tapped?.Invoke(position);
                pressing = false;
                dragging = false;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) Zoomed?.Invoke(Mathf.Clamp(scroll, -10f, 10f) * 0.02f);
        }
    }
}
