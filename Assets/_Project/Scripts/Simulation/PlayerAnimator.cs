using UnityEngine;

namespace UF.Simulation
{
    public enum PlayerAction
    {
        None,
        Pass,
        Shoot,
        Header,
        Tackle,
        Dive,
        Celebrate,
        Stunned,
        Save
    }

    /// <summary>
    /// Fully procedural animation layer. Locomotion is a phase-driven gait cycle; actions are
    /// short pose curves blended over the bone rotations, so every player animates without
    /// needing animation clips or an Animator controller.
    /// </summary>
    public sealed class PlayerAnimator
    {
        private const float MaxSpeed = 8.4f;
        private const float StrideFrequency = 1.55f;

        private readonly PlayerRig rig;
        private float phase;
        private float idleTime;
        private PlayerAction action = PlayerAction.None;
        private float actionTime;
        private float actionDuration = 0.4f;
        private float actionDirection;

        public PlayerAnimator(PlayerRig rig)
        {
            this.rig = rig;
        }

        public PlayerAction CurrentAction => action;

        public bool IsBusy => action != PlayerAction.None;

        public void PlayAction(PlayerAction newAction, float duration, float direction = 0f)
        {
            action = newAction;
            actionTime = 0f;
            actionDuration = Mathf.Max(0.15f, duration);
            actionDirection = Mathf.Clamp(direction, -1f, 1f);
        }

        public void CancelAction()
        {
            action = PlayerAction.None;
            actionTime = 0f;
        }

        public void Update(float deltaTime, float speed, float stamina01, bool lookAtBall, Vector3 localBallDirection)
        {
            idleTime += deltaTime;
            float speed01 = Mathf.Clamp01(speed / MaxSpeed);
            phase += speed * deltaTime * StrideFrequency * 6.2831853f * 0.16f;

            rig.ResetPose();

            if (action != PlayerAction.None)
            {
                actionTime += deltaTime;
                if (actionTime >= actionDuration)
                {
                    action = PlayerAction.None;
                }
                else
                {
                    ApplyAction(speed01);
                }
            }

            if (action == PlayerAction.None)
            {
                ApplyLocomotion(speed01);
            }

            ApplyTorsoLean(speed01);
            ApplyHead(lookAtBall, localBallDirection, speed01);
        }

        private void ApplyLocomotion(float speed01)
        {
            if (speed01 < 0.04f)
            {
                // Idle: subtle breathing sway and relaxed arms.
                float breath = Mathf.Sin(idleTime * 1.6f) * 0.03f;
                rig.Spine.localRotation = Quaternion.Euler(breath, 0f, 0f);
                rig.Chest.localRotation = Quaternion.Euler(-breath * 0.6f, 0f, 0f);
                rig.ShoulderLeft.localRotation = Quaternion.Euler(0f, 0f, 0.08f);
                rig.ShoulderRight.localRotation = Quaternion.Euler(0f, 0f, -0.08f);
                rig.ElbowLeft.localRotation = Quaternion.Euler(-0.18f, 0f, 0f);
                rig.ElbowRight.localRotation = Quaternion.Euler(-0.18f, 0f, 0f);
                rig.ThighLeft.localRotation = Quaternion.Euler(0f, 0f, 0.02f);
                rig.ThighRight.localRotation = Quaternion.Euler(0f, 0f, -0.02f);
                rig.SetHipsOffset(Mathf.Sin(idleTime * 1.6f) * 0.006f);
                return;
            }

            float swing = Mathf.Sin(phase);
            float swingOpposite = Mathf.Sin(phase + Mathf.PI);
            float amplitude = 0.55f + speed01 * 0.55f;

            float thighLeft = swing * amplitude * speed01;
            float thighRight = swingOpposite * amplitude * speed01;

            // Knees only fold on the back half of the stride.
            float kneeLeft = Mathf.Max(0f, -swing) * (0.7f + speed01 * 0.9f) * speed01;
            float kneeRight = Mathf.Max(0f, -swingOpposite) * (0.7f + speed01 * 0.9f) * speed01;

            rig.ThighLeft.localRotation = Quaternion.Euler(thighLeft, 0f, 0f);
            rig.ThighRight.localRotation = Quaternion.Euler(thighRight, 0f, 0f);
            rig.ShinLeft.localRotation = Quaternion.Euler(kneeLeft, 0f, 0f);
            rig.ShinRight.localRotation = Quaternion.Euler(kneeRight, 0f, 0f);

            // Arms counter-swing with a fixed elbow bend.
            float armAmplitude = 0.45f + speed01 * 0.65f;
            rig.ShoulderLeft.localRotation = Quaternion.Euler(swingOpposite * armAmplitude * speed01, 0f, 0.09f);
            rig.ShoulderRight.localRotation = Quaternion.Euler(swing * armAmplitude * speed01, 0f, -0.09f);
            rig.ElbowLeft.localRotation = Quaternion.Euler(-0.5f - speed01 * 0.5f, 0f, 0f);
            rig.ElbowRight.localRotation = Quaternion.Euler(-0.5f - speed01 * 0.5f, 0f, 0f);

            rig.SetHipsOffset(Mathf.Abs(Mathf.Sin(phase)) * 0.022f * speed01);
        }

        private void ApplyAction(float speed01)
        {
            float t = Mathf.Clamp01(actionTime / actionDuration);

            switch (action)
            {
                case PlayerAction.Pass:
                case PlayerAction.Shoot:
                {
                    bool isShot = action == PlayerAction.Shoot;
                    float back = isShot ? 1.0f : 0.7f;
                    float through = isShot ? -1.45f : -1.05f;
                    float thighAngle;

                    if (t < 0.35f)
                    {
                        thighAngle = Mathf.Lerp(0f, back, t / 0.35f);
                    }
                    else if (t < 0.62f)
                    {
                        thighAngle = Mathf.Lerp(back, through, (t - 0.35f) / 0.27f);
                    }
                    else
                    {
                        thighAngle = Mathf.Lerp(through, 0f, (t - 0.62f) / 0.38f);
                    }

                    rig.ThighRight.localRotation = Quaternion.Euler(thighAngle, 0f, 0f);
                    rig.ShinRight.localRotation = Quaternion.Euler(t < 0.35f ? 0.9f : Mathf.Lerp(0.9f, 0.05f, (t - 0.35f) / 0.3f), 0f, 0f);
                    rig.ThighLeft.localRotation = Quaternion.Euler(-0.25f, 0f, 0f);
                    rig.ShinLeft.localRotation = Quaternion.Euler(0.35f, 0f, 0f);

                    rig.Spine.localRotation = Quaternion.Euler(t < 0.4f ? -0.12f : 0.22f, 0f, 0f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(-0.6f, 0f, 0.5f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(0.5f, 0f, -0.4f);
                    rig.ElbowLeft.localRotation = Quaternion.Euler(-0.9f, 0f, 0f);
                    rig.ElbowRight.localRotation = Quaternion.Euler(-0.9f, 0f, 0f);
                    break;
                }

                case PlayerAction.Header:
                {
                    float lean = Mathf.Sin(t * Mathf.PI) * 0.55f;
                    rig.Spine.localRotation = Quaternion.Euler(-lean, 0f, 0f);
                    rig.Chest.localRotation = Quaternion.Euler(-lean * 0.7f, 0f, 0f);
                    rig.Head.localRotation = Quaternion.Euler(lean * 0.9f, 0f, 0f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(-0.4f, 0f, 0.9f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(-0.4f, 0f, -0.9f);
                    rig.SetHipsOffset(Mathf.Sin(t * Mathf.PI) * 0.05f);
                    break;
                }

                case PlayerAction.Tackle:
                {
                    rig.SetHipsOffset(-0.18f * Mathf.Sin(t * Mathf.PI));
                    rig.ThighRight.localRotation = Quaternion.Euler(-1.15f, 0f, 0f);
                    rig.ShinRight.localRotation = Quaternion.Euler(0.15f, 0f, 0f);
                    rig.ThighLeft.localRotation = Quaternion.Euler(0.55f, 0f, 0f);
                    rig.ShinLeft.localRotation = Quaternion.Euler(1.1f, 0f, 0f);
                    rig.Spine.localRotation = Quaternion.Euler(0.45f, 0f, 0.25f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(-0.5f, 0f, 1.1f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(-0.5f, 0f, -1.1f);
                    break;
                }

                case PlayerAction.Dive:
                {
                    float dive = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI * 0.5f);
                    rig.Root.localPosition = new Vector3(actionDirection * dive * 1.25f, dive * 0.45f, 0f);
                    rig.Hips.localRotation = Quaternion.Euler(0f, 0f, -actionDirection * dive * 1.35f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(0f, 0f, -actionDirection * 2.4f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(0f, 0f, -actionDirection * 2.4f);
                    rig.ThighLeft.localRotation = Quaternion.Euler(0.25f, 0f, 0f);
                    rig.ThighRight.localRotation = Quaternion.Euler(-0.25f, 0f, 0f);
                    break;
                }

                case PlayerAction.Save:
                {
                    rig.SetHipsOffset(-0.12f);
                    rig.Spine.localRotation = Quaternion.Euler(0.35f, 0f, 0f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(-1.6f, 0f, 0.4f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(-1.6f, 0f, -0.4f);
                    rig.ElbowLeft.localRotation = Quaternion.Euler(-0.3f, 0f, 0f);
                    rig.ElbowRight.localRotation = Quaternion.Euler(-0.3f, 0f, 0f);
                    rig.ThighLeft.localRotation = Quaternion.Euler(0.3f, 0f, 0f);
                    rig.ThighRight.localRotation = Quaternion.Euler(0.3f, 0f, 0f);
                    break;
                }

                case PlayerAction.Celebrate:
                {
                    float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f));
                    rig.Root.localPosition = new Vector3(0f, bounce * 0.16f, 0f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(0f, 0f, 2.6f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(0f, 0f, -2.6f);
                    rig.ElbowLeft.localRotation = Quaternion.Euler(-0.2f, 0f, 0f);
                    rig.ElbowRight.localRotation = Quaternion.Euler(-0.2f, 0f, 0f);
                    rig.Head.localRotation = Quaternion.Euler(-0.25f, 0f, 0f);
                    rig.Spine.localRotation = Quaternion.Euler(-0.15f, 0f, 0f);
                    break;
                }

                case PlayerAction.Stunned:
                {
                    rig.Spine.localRotation = Quaternion.Euler(-0.2f, 0f, 0f);
                    rig.Head.localRotation = Quaternion.Euler(-0.3f, 0f, 0f);
                    rig.ShoulderLeft.localRotation = Quaternion.Euler(0f, 0f, 0.35f);
                    rig.ShoulderRight.localRotation = Quaternion.Euler(0f, 0f, -0.35f);
                    break;
                }
            }
        }

        private void ApplyTorsoLean(float speed01)
        {
            if (action != PlayerAction.None)
            {
                return;
            }

            rig.Spine.localRotation = Quaternion.Euler(speed01 * 0.16f, 0f, 0f);
            rig.Chest.localRotation = Quaternion.Euler(speed01 * 0.08f, 0f, 0f);
        }

        private void ApplyHead(bool lookAtBall, Vector3 localBallDirection, float speed01)
        {
            if (!lookAtBall || localBallDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector3 flat = new Vector3(localBallDirection.x, 0f, localBallDirection.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            yaw = Mathf.Clamp(Mathf.DeltaAngle(0f, yaw), -70f, 70f) * 0.7f;
            float pitch = Mathf.Clamp(-localBallDirection.y * 35f, -25f, 25f);

            rig.Head.localRotation = Quaternion.Euler(pitch + speed01 * 0.05f, yaw, 0f);
        }
    }
}
