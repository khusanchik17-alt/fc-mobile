using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Screen-space joystick used by the touch HUD. It tracks one finger at a time so a second
    /// thumb can press action buttons without disturbing movement, with a mouse fallback for
    /// the editor and desktop builds.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour
    {
        private RectTransform background;
        private RectTransform knob;
        private float radius = 70f;
        private Vector2 output;
        private int activeFingerId = -1;
        private bool mouseCaptured;
        private IJoystickInputProvider inputProvider = new LegacyJoystickInputProvider();

        public RectTransform Background => background;
        public RectTransform Knob => knob;
        public Vector2 Output => output;
        public bool IsPressed { get; private set; }
        public float Radius => radius;
        public float CaptureRadius => radius * 2.6f;
        public int ActiveFingerId => activeFingerId;
        public bool IsTrackingTouch => activeFingerId >= 0;
        public IJoystickInputProvider InputProvider => inputProvider;

        public void Setup(RectTransform joystickBackground, RectTransform joystickKnob, float knobRadius)
        {
            background = joystickBackground;
            knob = joystickKnob;
            radius = Mathf.Max(12f, knobRadius);
            ResetJoystick();
        }

        /// <summary>Replaces the input source. Passing null restores the legacy Input provider.</summary>
        public void SetInputProvider(IJoystickInputProvider provider)
        {
            inputProvider = provider ?? new LegacyJoystickInputProvider();
            ResetJoystick();
        }

        private void Update()
        {
            if (background == null || knob == null)
            {
                return;
            }

            if (inputProvider.TouchCount > 0)
            {
                UpdateTouch();
                return;
            }

            UpdateMouse();
        }

        private void UpdateTouch()
        {
            if (activeFingerId >= 0)
            {
                bool found = false;
                for (int i = 0; i < inputProvider.TouchCount; i++)
                {
                    JoystickTouch touch = inputProvider.GetTouch(i);
                    if (touch.fingerId != activeFingerId)
                    {
                        continue;
                    }

                    found = true;
                    TrackTouch(touch.fingerId, touch.position, touch.phase);
                    break;
                }

                if (!found)
                {
                    ResetJoystick();
                }

                return;
            }

            for (int i = 0; i < inputProvider.TouchCount; i++)
            {
                JoystickTouch touch = inputProvider.GetTouch(i);
                TrackTouch(touch.fingerId, touch.position, touch.phase);
            }
        }

        /// <summary>
        /// Feeds one touch through the same tracking path as Update. Used by automated tests on
        /// platforms where the legacy Input simulation API is not available.
        /// </summary>
        public void SimulateTouch(int fingerId, Vector2 screenPosition, TouchPhase phase)
        {
            TrackTouch(fingerId, screenPosition, (JoystickTouchPhase)(int)phase);
        }

        private void TrackTouch(int fingerId, Vector2 screenPosition, JoystickTouchPhase phase)
        {
            if (background == null || knob == null)
            {
                return;
            }

            if (activeFingerId >= 0)
            {
                if (fingerId != activeFingerId)
                {
                    return;
                }

                if (phase == JoystickTouchPhase.Ended || phase == JoystickTouchPhase.Canceled)
                {
                    ResetJoystick();
                    return;
                }

                ApplyPointer(screenPosition);
                return;
            }

            if (phase != JoystickTouchPhase.Began && phase != JoystickTouchPhase.Stationary)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, screenPosition, null, out Vector2 delta) ||
                delta.magnitude > CaptureRadius)
            {
                return;
            }

            activeFingerId = fingerId;
            mouseCaptured = false;
            ApplyPointer(screenPosition);
        }

        private void UpdateMouse()
        {
            if (!inputProvider.PrimaryMouseDown)
            {
                ResetJoystick();
                return;
            }

            if (!mouseCaptured)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, inputProvider.MousePosition, null, out Vector2 delta) ||
                    delta.magnitude > CaptureRadius)
                {
                    return;
                }

                mouseCaptured = true;
            }

            ApplyPointer(inputProvider.MousePosition);
        }

        private void ApplyPointer(Vector2 screenPosition)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(background, screenPosition, null, out Vector2 delta))
            {
                ResetJoystick();
                return;
            }

            output = Vector2.ClampMagnitude(delta / radius, 1f);
            IsPressed = output.sqrMagnitude > 0.0025f;
            knob.anchoredPosition = output * radius;
        }

        public void ResetJoystick()
        {
            output = Vector2.zero;
            IsPressed = false;
            activeFingerId = -1;
            mouseCaptured = false;
            if (knob != null)
            {
                knob.anchoredPosition = Vector2.zero;
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }
    }
}
