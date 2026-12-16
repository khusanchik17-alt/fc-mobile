using UF.Core;
using UF.Match;
using UnityEngine;

namespace UF.Presentation
{
    /// <summary>
    /// Maps keyboard and gamepad input onto the match engine. Space is context sensitive: a short
    /// tap passes, holding it charges a shot. Penalties switch to an aim-and-kick scheme.
    /// </summary>
    public sealed class MatchInput : MonoBehaviour
    {
        private const float TapThreshold = 0.22f;

        private MatchEngine engine;
        private bool chargeHeld;
        private float chargeTime;
        private float inputLock;

        public void Bind(MatchEngine match)
        {
            engine = match;
            chargeHeld = false;
            chargeTime = 0f;
            inputLock = 0.35f;
            enabled = true;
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
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            if (engine.IsPenaltyActive)
            {
                engine.SetUserInput(Vector3.zero, false);
                engine.SetPenaltyAim(horizontal, Mathf.Clamp01((vertical + 1f) * 0.5f));
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))
                {
                    engine.RequestPenaltyKick();
                }

                return;
            }

            Vector3 move = new Vector3(horizontal, 0f, vertical);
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

        private static bool IsSprint()
        {
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton8);
        }
    }
}
