using UF.Core;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    public sealed partial class MatchEngine
    {
        private const float MaxShotCharge = 1.15f;
        private const float MinShotPower = 0.34f;

        private bool shotCharging;
        private float shotCharge;
        private float penaltyAimX;
        private float penaltyAimY;

        public float ShotCharge01 => shotCharging ? Mathf.Clamp01(shotCharge / MaxShotCharge) : 0f;
        public bool IsShotCharging => shotCharging;

        private void TickShotCharge(float deltaTime)
        {
            if (!shotCharging)
            {
                return;
            }

            if (BallOwner == null || BallOwner != controlledPlayer)
            {
                shotCharging = false;
                shotCharge = 0f;
                return;
            }

            shotCharge = Mathf.Min(shotCharge + deltaTime, MaxShotCharge);
            controlledPlayer.KickCharge = ShotCharge01;
        }

        /// <summary>Pass button. Falls back to a clearance when no team-mate is available.</summary>
        public void RequestPass(bool throughBall)
        {
            CancelShotCharge();

            if (controlledPlayer == null || BallOwner != controlledPlayer)
            {
                return;
            }

            PlayerAgent target = controlledPlayer.Brain != null
                ? controlledPlayer.Brain.FindBestPassTarget(this, throughBall)
                : null;

            if (target != null && TryPass(controlledPlayer, target, 1f, throughBall))
            {
                return;
            }

            // No usable target or a blocked lane: clear the ball instead of leaving it stuck.
            Vector3 direction = controlledPlayer.transform.forward;
            ReleaseBall(controlledPlayer, direction * 19f + Vector3.up * 2.5f, Vector3.zero);
            controlledPlayer.ActionCooldown = 0.5f;
            controlledPlayer.PlayAction(PlayerAction.Pass, 0.45f);
        }

        public void BeginShotCharge()
        {
            if (controlledPlayer == null || BallOwner != controlledPlayer || controlledPlayer.ActionCooldown > 0f)
            {
                return;
            }

            shotCharging = true;
            shotCharge = 0f;
        }

        public void CancelShotCharge()
        {
            shotCharging = false;
            shotCharge = 0f;
            if (controlledPlayer != null)
            {
                controlledPlayer.KickCharge = 0f;
            }
        }

        /// <summary>Immediate shot used by the touch HUD; power is normalised 0..1.</summary>
        public void RequestShot(float power01)
        {
            if (controlledPlayer == null || BallOwner != controlledPlayer || controlledPlayer.ActionCooldown > 0f)
            {
                return;
            }

            shotCharging = true;
            shotCharge = Mathf.Clamp01(power01) * MaxShotCharge;
            ReleaseShot();
        }

        public void ReleaseShot()
        {
            if (!shotCharging)
            {
                return;
            }

            shotCharging = false;

            if (controlledPlayer == null || BallOwner != controlledPlayer)
            {
                shotCharge = 0f;
                return;
            }

            float power = Mathf.Clamp(MinShotPower + shotCharge / MaxShotCharge * (1f - MinShotPower), MinShotPower, 1f);
            Vector3 aim = AttackGoal(controlledPlayer.TeamIndex);

            Vector3 aimDirection = userInput.sqrMagnitude > 0.04f
                ? userInput.normalized
                : controlledPlayer.transform.forward;

            aim.z = Mathf.Clamp(aimDirection.z * 3.4f, -3.35f, 3.35f);
            aim.y = Mathf.Clamp(Mathf.Abs(aimDirection.y) * 1.4f + 0.2f, 0.15f, 1.95f);

            TryShot(controlledPlayer, aim, power);
            shotCharge = 0f;
            controlledPlayer.KickCharge = 0f;
        }

        public void RequestTackle()
        {
            if (controlledPlayer == null)
            {
                return;
            }

            if (BallOwner != null && BallOwner.TeamIndex != UserTeamIndex)
            {
                if (!TryTackle(controlledPlayer))
                {
                    controlledPlayer.ActionCooldown = 0.55f;
                    controlledPlayer.PlayAction(PlayerAction.Tackle, 0.55f);
                }

                return;
            }

            float distanceToBall = Vector3.Distance(controlledPlayer.Position, Ball.Position);
            controlledPlayer.PlayAction(PlayerAction.Tackle, 0.55f);
            controlledPlayer.ActionCooldown = 0.55f;

            if (BallOwner == null && distanceToBall < 2.4f)
            {
                Vector3 direction = controlledPlayer.transform.forward;
                Ball.ReleasePossession(direction * 7f + Vector3.up * 1.2f, Vector3.zero, controlledPlayer.Rig != null ? controlledPlayer.Rig.BodyCollider : null);
                lastTouchPlayer = controlledPlayer;
                lastTouchTeam = controlledPlayer.TeamIndex;
            }
        }

        /// <summary>Skill move: a burst of acceleration and a longer first touch.</summary>
        public void RequestSkill()
        {
            if (controlledPlayer == null || BallOwner != controlledPlayer)
            {
                return;
            }

            controlledPlayer.SpeedBoost = 0.6f;
            controlledPlayer.SkillTimer = 0.65f;
            RaiseNotice("Skill move");
        }

        public void SetPenaltyAim(float horizontal, float vertical)
        {
            penaltyAimX = Mathf.Clamp(horizontal, -1f, 1f);
            penaltyAimY = Mathf.Clamp(vertical, 0f, 1f);
        }

        public void RequestPenaltyKick()
        {
            if (!IsPenaltyActive)
            {
                return;
            }

            TakePenaltyKick();
        }

        private void TakePenaltyKick()
        {
            if (!IsPenaltyActive || Ball == null)
            {
                return;
            }

            IsPenaltyActive = false;
            penaltyCountdown = 0f;

            PlayerAgent taker = Restarts.PenaltyTaker;
            int attackingTeam = taker != null ? taker.TeamIndex : 0;
            int defendingTeam = 1 - attackingTeam;

            Vector3 spot = PenaltySpot(attackingTeam);
            Vector3 goal = AttackGoal(attackingTeam);

            bool userKick = HasUserTeam && attackingTeam == UserTeamIndex;
            float horizontal = userKick ? penaltyAimX : UnityEngine.Random.Range(-0.85f, 0.85f);
            float height = userKick ? penaltyAimY : UnityEngine.Random.Range(0.1f, 0.75f);

            Vector3 target = new Vector3(goal.x, Mathf.Lerp(0.25f, 2.1f, height), Mathf.Lerp(-3.1f, 3.1f, (horizontal + 1f) * 0.5f));
            Vector3 direction = (target - spot).normalized;

            float accuracy = taker != null ? taker.Definition.ShootingAccuracy : 0.8f;
            float error = (1f - accuracy) * 0.16f * UnityEngine.Random.Range(-1f, 1f);
            direction = Quaternion.Euler(0f, error * Mathf.Rad2Deg, 0f) * direction;

            Vector3 velocity = direction * 24f;
            Ball.StrikeFromRest(spot, velocity, Vector3.up * UnityEngine.Random.Range(-10f, 10f));
            lastTouchTeam = attackingTeam;
            lastTouchPlayer = taker;

            if (taker != null)
            {
                taker.PlayAction(PlayerAction.Shoot, 0.6f);
                taker.ActionCooldown = 1f;
                teams[attackingTeam].Shots++;
            }

            PlayerAgent goalkeeper = teams[defendingTeam].Goalkeeper;
            if (goalkeeper != null)
            {
                goalkeeper.PlayAction(PlayerAction.Dive, 0.9f, Mathf.Sign(target.z));

                Vector3 diveTarget = new Vector3(
                    goal.x - (attackingTeam == 0 ? 1f : -1f) * 0.35f,
                    0f,
                    Mathf.Clamp(target.z, -3.3f, 3.3f));
                savePending[defendingTeam] = true;
                savePoint[defendingTeam] = diveTarget;
                saveTimer[defendingTeam] = 0f;
            }

            if (shootoutMode)
            {
                shootoutKickTimer = 4.5f;
            }

            SetPhase(MatchPhase.InPlay);
        }

        private Vector3 PenaltySpot(int attackingTeam)
        {
            float direction = attackingTeam == 0 ? 1f : -1f;
            return new Vector3((GameConstants.HalfLength - GameConstants.PenaltySpotDistance) * direction, 0f, 0f);
        }

        public Vector3 GetPenaltySpot(int attackingTeam)
        {
            return PenaltySpot(attackingTeam);
        }
    }
}
