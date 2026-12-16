using System;
using UF.Core;
using UF.Match;
using UF.Network;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Maps keyboard, gamepad and touch input onto the match engine. Space is context sensitive:
    /// a short tap passes, holding it charges a shot. Penalties switch to an aim-and-kick scheme.
    /// </summary>
    public sealed class MatchInput : MonoBehaviour
    {
        private const float TapThreshold = 0.22f;

        private MatchEngine engine;
        private VirtualJoystick joystick;
        private bool chargeHeld;
        private float chargeTime;
        private float inputLock;
        private bool sprintHeld;
        private Action<NetworkAction> networkAction;
        private bool networkMode;

        public bool SprintHeld => sprintHeld;
        public bool HasJoystick => joystick != null;
        public Vector3 NetworkMovement { get; private set; }
        public bool NetworkSprint { get; private set; }
        public int CommandCount { get; private set; }
        public string LastCommand { get; private set; }

        public void Bind(MatchEngine match)
        {
            engine = match;
            chargeHeld = false;
            chargeTime = 0f;
            inputLock = 0.35f;
            sprintHeld = false;
            enabled = true;
        }

        public void BindJoystick(VirtualJoystick touchJoystick)
        {
            joystick = touchJoystick;
        }

        public void BindNetwork(Action<NetworkAction> actionSink)
        {
            networkAction = actionSink;
            networkMode = actionSink != null;
            NetworkMovement = Vector3.zero;
            NetworkSprint = false;
        }

        private void Update()
        {
            if (engine == null || engine.Config == null)
            {
                return;
            }

            if (inputLock > 0f)
            {
                inputLock -= Time.deltaTime;
                engine.SetUserInput(Vector3.zero, false);
                NetworkMovement = Vector3.zero;
                NetworkSprint = false;
                return;
            }

            Vector3 move = ReadMovement();
            if (networkMode)
            {
                HandleNetworkInput(move);
                return;
            }

            if (engine.IsPenaltyActive)
            {
                engine.SetUserInput(Vector3.zero, false);
                engine.SetPenaltyAim(move.x, Mathf.Clamp01((move.z + 1f) * 0.5f));
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))
                {
                    engine.RequestPenaltyKick();
                }

                return;
            }

            engine.SetUserInput(move.sqrMagnitude > 0.01f ? move.normalized : Vector3.zero, IsSprint());

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton5))
            {
                engine.BeginShotCharge();
                chargeHeld = true;
                chargeTime = 0f;
            }

            if (chargeHeld)
            {
                chargeTime += Time.deltaTime;
                if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.JoystickButton5))
                {
                    chargeHeld = false;
                    if (chargeTime < TapThreshold)
                    {
                        engine.RequestPass(false);
                    }
                    else
                    {
                        engine.ReleaseShot();
                    }

                    chargeTime = 0f;
                }
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton3))
            {
                engine.RequestPass(true);
            }

            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                engine.RequestTackle();
            }

            if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.JoystickButton2))
            {
                engine.RequestSkill();
            }

            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton4))
            {
                engine.SwitchPlayer();
            }

            if (Input.GetKeyDown(KeyCode.V))
            {
                engine.RequestSubstitution();
            }
        }

        private void HandleNetworkInput(Vector3 move)
        {
            NetworkMovement = move.sqrMagnitude > 0.01f ? move.normalized : Vector3.zero;
            NetworkSprint = IsSprint();

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton5))
            {
                chargeHeld = true;
                chargeTime = 0f;
            }

            if (chargeHeld)
            {
                chargeTime += Time.deltaTime;
                if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.JoystickButton5))
                {
                    chargeHeld = false;
                    SendNetworkAction(chargeTime < TapThreshold ? NetworkAction.Pass : NetworkAction.Shot);
                    chargeTime = 0f;
                }
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton3))
            {
                SendNetworkAction(NetworkAction.ThroughBall);
            }

            if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                SendNetworkAction(NetworkAction.Tackle);
            }

            if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.JoystickButton2))
            {
                SendNetworkAction(NetworkAction.Skill);
            }

            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton4))
            {
                SendNetworkAction(NetworkAction.Switch);
            }

            if (Input.GetKeyDown(KeyCode.V))
            {
                SendNetworkAction(NetworkAction.Substitute);
            }
        }

        private void SendNetworkAction(NetworkAction action)
        {
            if (networkAction != null)
            {
                networkAction(action);
            }
        }

        private Vector3 ReadMovement()
        {
            if (joystick != null && joystick.Output.sqrMagnitude > 0.0025f)
            {
                return new Vector3(joystick.Output.x, 0f, joystick.Output.y);
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            return new Vector3(horizontal, 0f, vertical);
        }

        private bool IsSprint()
        {
            return sprintHeld || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton8);
        }

        public void SetSprint(bool held)
        {
            sprintHeld = held;
        }

        public void ToggleSprint()
        {
            sprintHeld = !sprintHeld;
            Record("Sprint");
        }

        public void PressPass()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestPass(false);
            Record("Pass");
        }

        public void PressThroughBall()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestPass(true);
            Record("Through");
        }

        public void PressShot()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestShot(0.72f);
            Record("Shot");
        }

        public void PressTackle()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestTackle();
            Record("Tackle");
        }

        public void PressSkill()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestSkill();
            Record("Skill");
        }

        public void PressSwitch()
        {
            if (engine == null)
            {
                return;
            }

            engine.SwitchPlayer();
            Record("Switch");
        }

        public void PressSubstitute()
        {
            if (engine == null)
            {
                return;
            }

            engine.RequestSubstitution();
            Record("Substitute");
        }

        private void Record(string command)
        {
            CommandCount++;
            LastCommand = command;
        }
    }
}
