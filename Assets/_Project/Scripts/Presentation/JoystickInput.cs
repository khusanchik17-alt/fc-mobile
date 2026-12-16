using System.Collections.Generic;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Engine-neutral touch snapshot used by the virtual joystick. UnityEngine.Touch cannot be
    /// constructed by game code, so the legacy input provider converts engine touches into this
    /// struct and tests feed the same struct through MockJoystickInputProvider.
    /// </summary>
    public struct JoystickTouch
    {
        public int fingerId;
        public Vector2 position;
        public JoystickTouchPhase phase;

        public static JoystickTouch FromTouch(Touch touch)
        {
            return new JoystickTouch
            {
                fingerId = touch.fingerId,
                position = touch.position,
                phase = (JoystickTouchPhase)(int)touch.phase
            };
        }
    }

    public enum JoystickTouchPhase
    {
        Began = 0,
        Moved = 1,
        Stationary = 2,
        Ended = 3,
        Canceled = 4
    }

    /// <summary>
    /// Input boundary for the virtual joystick. The runtime uses the legacy Input Manager; tests
    /// replace it with a mock so no engine input simulation is required.
    /// </summary>
    public interface IJoystickInputProvider
    {
        int TouchCount { get; }
        JoystickTouch GetTouch(int index);
        Vector3 MousePosition { get; }
        bool PrimaryMouseDown { get; }
    }

    /// <summary>Reads the legacy UnityEngine.Input API used by the shipped project.</summary>
    public sealed class LegacyJoystickInputProvider : IJoystickInputProvider
    {
        public int TouchCount => Input.touchCount;

        public JoystickTouch GetTouch(int index)
        {
            return JoystickTouch.FromTouch(Input.GetTouch(index));
        }

        public Vector3 MousePosition => Input.mousePosition;

        public bool PrimaryMouseDown => Input.GetMouseButton(0);
    }

    /// <summary>
    /// Deterministic touch/mouse source for EditMode, PlayMode and headless checks. It mirrors the
    /// engine contract: one entry per finger, ended touches remain readable until Clear.
    /// </summary>
    public sealed class MockJoystickInputProvider : IJoystickInputProvider
    {
        private readonly List<JoystickTouch> touches = new List<JoystickTouch>(4);

        public int TouchCount => touches.Count;

        public JoystickTouch GetTouch(int index)
        {
            return touches[index];
        }

        public Vector3 MousePosition { get; private set; }

        public bool PrimaryMouseDown { get; private set; }

        public void BeginTouch(int fingerId, Vector2 position)
        {
            SetTouch(fingerId, position, JoystickTouchPhase.Began);
        }

        public void MoveTouch(int fingerId, Vector2 position)
        {
            SetTouch(fingerId, position, JoystickTouchPhase.Moved);
        }

        public void HoldTouch(int fingerId, Vector2 position)
        {
            SetTouch(fingerId, position, JoystickTouchPhase.Stationary);
        }

        public void EndTouch(int fingerId, Vector2 position)
        {
            SetTouch(fingerId, position, JoystickTouchPhase.Ended);
        }

        public void CancelTouch(int fingerId, Vector2 position)
        {
            SetTouch(fingerId, position, JoystickTouchPhase.Canceled);
        }

        public void SetMouse(Vector3 position, bool pressed)
        {
            MousePosition = position;
            PrimaryMouseDown = pressed;
        }

        public void Clear()
        {
            touches.Clear();
            MousePosition = Vector3.zero;
            PrimaryMouseDown = false;
        }

        private void SetTouch(int fingerId, Vector2 position, JoystickTouchPhase phase)
        {
            for (int i = touches.Count - 1; i >= 0; i--)
            {
                if (touches[i].fingerId == fingerId)
                {
                    touches.RemoveAt(i);
                }
            }

            touches.Add(new JoystickTouch
            {
                fingerId = fingerId,
                position = position,
                phase = phase
            });
        }
    }
}
