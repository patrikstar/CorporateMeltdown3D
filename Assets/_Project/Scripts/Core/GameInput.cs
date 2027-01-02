using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CorporateMeltdown.Core
{
    /// <summary>Слой поверх всей игры. Нажатие, которое началось на нём, до игры не доходит.</summary>
    public interface IInputOverlay
    {
        bool Hit(Vector2 screenPosition);
        void Press(Vector2 screenPosition);
        void Move(Vector2 screenPosition);
        void Release(Vector2 screenPosition);
        void Cancel();
    }

    /// <summary>
    /// Единая точка ввода. Превращает мышь (редактор) и тачскрин (телефон) в три события:
    /// Tapped (короткий тап), Dragged (перетаскивание для панорамы камеры), Zoomed (щипок или колесо мыши).
    /// Остальной код подписывается на эти события и не знает про устройство ввода.
    /// За рулём (StickMode) перетаскивание становится джойстиком: палец задаёт Stick, а камера не двигается.
    /// Второй палец за рулём нажимает кнопки, не отпуская джойстик, поэтому щипка там нет.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static event Action<Vector2> Tapped;   // позиция на экране в пикселях
        public static event Action<Vector2> Dragged;  // сдвиг на экране в пикселях
        public static event Action<float> Zoomed;     // > 0 приблизить, < 0 отдалить

        /// <summary>Слой, который забирает ввод первым (дебаг-панель), или null.</summary>
        public static IInputOverlay Overlay { get; set; }

        private const float StickRadiusFraction = 0.11f; // радиус джойстика в долях высоты экрана

        private static bool stickMode;

        /// <summary>Включает джойстик вместо панорамы камеры. Ставит транспорт, пока игрок за рулём.</summary>
        public static bool StickMode
        {
            get => stickMode;
            set
            {
                stickMode = value;
                ReleaseStick();
            }
        }

        /// <summary>Палец на джойстике. Координаты начала в пикселях экрана.</summary>
        public static bool StickHeld { get; private set; }
        public static Vector2 StickOrigin { get; private set; }

        /// <summary>Отклонение джойстика, длина от 0 до 1. X вправо, Y вверх по экрану.</summary>
        public static Vector2 Stick { get; private set; }

        public static float StickRadius => Screen.height * StickRadiusFraction;

        [SerializeField] private float dragThresholdPixels = 14f;
        [SerializeField] private float maxTapSeconds = 0.5f;

        private bool pressing;
        private bool dragging;
        private bool pinching;
        private Vector2 pressStart;
        private float pressTime;
        private float prevPinchDistance;
        private int mainTouch = -1; // палец, который ведёт нажатие или держит джойстик

        private readonly List<ETouch> gameTouches = new List<ETouch>();
        private readonly HashSet<int> overlayTouches = new HashSet<int>(); // все пальцы, начавшие на слое
        private int overlayTouch = -1;                                     // тот из них, который ведёт нажатие
        private bool overlayMouse;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            StickMode = false;
            CancelOverlay();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            IReadOnlyList<ETouch> touches = ETouch.activeTouches;
            if (touches.Count > 0)
            {
                IReadOnlyList<ETouch> rest = TakeOverlayTouches(touches);
                if (rest.Count > 0) HandleTouches(rest);
                else pinching = false;
                return;
            }

            if (overlayTouches.Count > 0) CancelOverlay();
            pinching = false;
            if (!TakeOverlayMouse()) HandleMouse();
        }

        // ---------- слой поверх игры ----------

        /// <summary>Отдаёт слою его пальцы и возвращает остальные.</summary>
        private IReadOnlyList<ETouch> TakeOverlayTouches(IReadOnlyList<ETouch> touches)
        {
            if (Overlay == null) return touches;

            gameTouches.Clear();
            for (int i = 0; i < touches.Count; i++)
            {
                ETouch touch = touches[i];
                int id = touch.touchId;
                Vector2 position = touch.screenPosition;

                if (touch.phase == TouchPhase.Began && Overlay.Hit(position))
                {
                    overlayTouches.Add(id);
                    if (overlayTouch == -1)
                    {
                        overlayTouch = id;
                        Overlay.Press(position);
                    }
                    continue;
                }

                if (!overlayTouches.Contains(id))
                {
                    gameTouches.Add(touch);
                    continue;
                }

                bool ended = touch.phase == TouchPhase.Ended;
                bool canceled = touch.phase == TouchPhase.Canceled;
                if (id == overlayTouch)
                {
                    if (ended) Overlay.Release(position);
                    else if (canceled) Overlay.Cancel();
                    else Overlay.Move(position);
                    if (ended || canceled) overlayTouch = -1;
                }
                if (ended || canceled) overlayTouches.Remove(id);
            }
            return gameTouches;
        }

        /// <summary>true, пока мышью нажимают на слой.</summary>
        private bool TakeOverlayMouse()
        {
            Mouse mouse = Mouse.current;
            if (Overlay == null || mouse == null) return false;

            Vector2 position = mouse.position.ReadValue();
            if (!overlayMouse)
            {
                if (!mouse.leftButton.wasPressedThisFrame || !Overlay.Hit(position)) return false;
                overlayMouse = true;
                Overlay.Press(position);
            }
            else if (mouse.leftButton.isPressed)
            {
                Overlay.Move(position);
            }

            if (!mouse.leftButton.isPressed)
            {
                overlayMouse = false;
                Overlay.Release(position);
            }
            return true;
        }

        private void CancelOverlay()
        {
            if (Overlay != null && (overlayMouse || overlayTouch != -1)) Overlay.Cancel();
            overlayMouse = false;
            overlayTouch = -1;
            overlayTouches.Clear();
        }

        private static void ReleaseStick()
        {
            StickHeld = false;
            Stick = Vector2.zero;
        }

        private static void HoldStick(Vector2 origin, Vector2 position)
        {
            float radius = StickRadius;
            if (!StickHeld)
            {
                StickHeld = true;
                StickOrigin = origin;
            }

            // Палец ушёл дальше края: джойстик тянется за ним, чтобы обратный поворот не требовал возвращаться к началу.
            Vector2 d = position - StickOrigin;
            if (d.magnitude > radius) StickOrigin = position - d.normalized * radius;
            Stick = Vector2.ClampMagnitude((position - StickOrigin) / radius, 1f);
        }

        private void Drag(Vector2 position, Vector2 delta)
        {
            if (StickMode) HoldStick(pressStart, position);
            else Dragged?.Invoke(delta);
        }

        /// <summary>За рулём: первый палец держит джойстик, касание любым другим сразу считается тапом.</summary>
        private void HandleDrivingTouches(IReadOnlyList<ETouch> touches)
        {
            pinching = false;

            bool held = false;
            for (int i = 0; i < touches.Count; i++) held |= touches[i].touchId == mainTouch;
            if (!held && pressing)
            {
                pressing = false;
                dragging = false;
                ReleaseStick();
            }

            for (int i = 0; i < touches.Count; i++)
            {
                ETouch touch = touches[i];
                bool began = touch.phase == TouchPhase.Began;
                if (began && pressing && touch.touchId != mainTouch) Tapped?.Invoke(touch.screenPosition);
                else if (touch.touchId == mainTouch || (began && !pressing)) HandleFinger(touch);

                if (!StickMode) return; // этим тапом игрок слез
            }
        }

        private void HandleTouches(IReadOnlyList<ETouch> touches)
        {
            if (StickMode)
            {
                HandleDrivingTouches(touches);
                return;
            }

            if (touches.Count >= 2)
            {
                float distance = Vector2.Distance(touches[0].screenPosition, touches[1].screenPosition);
                if (!pinching)
                {
                    pinching = true;
                    pressing = false;
                    dragging = false;
                    ReleaseStick();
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

            HandleFinger(touch);
        }

        private void HandleFinger(ETouch touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    mainTouch = touch.touchId;
                    pressing = true;
                    dragging = false;
                    pressStart = touch.screenPosition;
                    pressTime = Time.unscaledTime;
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (!pressing) break;
                    if (!dragging && (touch.screenPosition - pressStart).magnitude > dragThresholdPixels) dragging = true;
                    if (dragging) Drag(touch.screenPosition, touch.delta);
                    break;

                case TouchPhase.Ended:
                    if (pressing && !dragging && Time.unscaledTime - pressTime <= maxTapSeconds)
                        Tapped?.Invoke(touch.screenPosition);
                    pressing = false;
                    dragging = false;
                    ReleaseStick();
                    break;

                case TouchPhase.Canceled:
                    pressing = false;
                    dragging = false;
                    ReleaseStick();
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
                if (dragging) Drag(position, mouse.delta.ReadValue());
            }

            if (pressing && mouse.leftButton.wasReleasedThisFrame)
            {
                if (!dragging && Time.unscaledTime - pressTime <= maxTapSeconds) Tapped?.Invoke(position);
                pressing = false;
                dragging = false;
                ReleaseStick();
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) Zoomed?.Invoke(Mathf.Clamp(scroll, -10f, 10f) * 0.02f);
        }
    }
}
