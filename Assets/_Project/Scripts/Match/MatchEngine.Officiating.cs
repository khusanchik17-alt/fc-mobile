using System;
using UF.AI;
using UF.Core;
using UF.Data;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    public sealed partial class MatchEngine
    {
        private readonly bool[] savePending = new bool[2];
        private readonly Vector3[] savePoint = new Vector3[2];
        private readonly float[] saveTimer = new float[2];
        private float goalkeeperDistributionTimer;

        /// <summary>
        /// Places a pass into space for the receiver. Through balls lead the runner into the area
        /// behind the defensive line; normal passes go to feet.
        /// </summary>
        public bool TryPass(PlayerAgent passer, PlayerAgent receiver, float power, bool throughBall)
        {
            if (passer == null || receiver == null || Ball == null || BallOwner != passer || passer.IsStunned)
            {
                return false;
            }

            if (passer.ActionCooldown > 0f)
            {
                return false;
            }

            Vector3 start = Ball.Position;
            Vector3 target = receiver.Position + receiver.Velocity * 0.35f;

            if (throughBall)
            {
                Vector3 direction = receiver.Position - passer.Position;
                direction.y = 0f;
                target += direction.sqrMagnitude > 0.1f ? direction.normalized * 7.5f : passer.transform.forward * 7.5f;
            }

            target.y = 0f;

            float pressure = PressureFactor(passer);
            float accuracy = Mathf.Clamp01(passer.Definition.PassingAccuracy * (1f - pressure * 0.35f) + AiAccuracyBonus(passer.TeamIndex));
            float errorDegrees = (1f - accuracy) * 16f * UnityEngine.Random.Range(-1f, 1f);
            Vector3 directionToTarget = target - start;
            directionToTarget.y = 0f;

            if (directionToTarget.sqrMagnitude < 0.2f)
            {
                return false;
            }

            directionToTarget = Quaternion.Euler(0f, errorDegrees, 0f) * directionToTarget.normalized;

            float distance = Vector3.Distance(start, target);
            float speed = Mathf.Clamp(7f + distance * 0.62f, 9f, 27f) * Mathf.Clamp(power, 0.4f, 1.2f);
            float loft = distance > 22f ? 0.17f : distance > 11f ? 0.055f : 0f;
            Vector3 velocity = directionToTarget * speed + Vector3.up * (speed * loft);

            RecordOffsideSnapshot(passer.TeamIndex);

            passer.ActionCooldown = 0.45f;
            passer.PlayAction(PlayerAction.Pass, 0.42f);
            ReleaseBall(passer, velocity, Vector3.zero);
            teams[passer.TeamIndex].Passes++;

            return true;
        }

        public bool TryShot(PlayerAgent shooter, Vector3 targetPoint, float power)
        {
            if (shooter == null || Ball == null || BallOwner != shooter || shooter.IsStunned || shooter.ActionCooldown > 0f)
            {
                return false;
            }

            Vector3 start = Ball.Position;
            Vector3 direction = targetPoint - start;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.4f)
            {
                return false;
            }

            direction.Normalize();

            float distance = Vector3.Distance(start, targetPoint);
            float accuracy = Mathf.Clamp01(shooter.Definition.ShootingAccuracy * (1f - Mathf.Clamp01(distance / 48f) * 0.3f) + AiAccuracyBonus(shooter.TeamIndex));
            float errorRadians = (1f - accuracy) * 0.26f * UnityEngine.Random.Range(-1f, 1f);
            direction = Quaternion.Euler(0f, errorRadians * Mathf.Rad2Deg, 0f) * direction;

            float clampedPower = Mathf.Clamp01(power);
            float speed = Mathf.Lerp(15f, 31f, clampedPower);
            float elevation = Mathf.Lerp(0.05f, 0.2f, clampedPower);
            if (targetPoint.y > 0.8f)
            {
                elevation += 0.06f;
            }

            Vector3 velocity = direction * speed + Vector3.up * (speed * elevation);
            Vector3 spin = Vector3.zero;

            if (clampedPower > 0.72f && UnityEngine.Random.value < 0.3f)
            {
                spin = Vector3.up * UnityEngine.Random.Range(-16f, 16f);
            }

            shooter.ActionCooldown = 0.85f;
            shooter.PlayAction(PlayerAction.Shoot, 0.6f);
            ReleaseBall(shooter, velocity, spin);

            TeamState attackingTeam = teams[shooter.TeamIndex];
            attackingTeam.Shots++;
            RegisterShot(shooter, velocity, targetPoint);
            return true;
        }

        public bool TryTackle(PlayerAgent tackler)
        {
            if (tackler == null || BallOwner == null || BallOwner.TeamIndex == tackler.TeamIndex || tackler.IsStunned)
            {
                return false;
            }

            if (tackler.ActionCooldown > 0f)
            {
                return false;
            }

            PlayerAgent victim = BallOwner;
            float distance = Vector3.Distance(tackler.Position, victim.Position);
            if (distance > GameConstants.TackleRadius)
            {
                return false;
            }

            tackler.ActionCooldown = 0.95f;
            tackler.PlayAction(PlayerAction.Tackle, 0.7f);
            teams[tackler.TeamIndex].Tackles++;

            Vector3 toVictim = victim.Position - tackler.Position;
            toVictim.y = 0f;
            bool fromBehind = toVictim.sqrMagnitude > 0.01f && Vector3.Dot(victim.transform.forward, toVictim.normalized) > 0.25f;

            float chance = 0.38f + (tackler.Definition.TackleSkill - victim.Definition.ControlSkill) * 1.7f + AiAccuracyBonus(tackler.TeamIndex) * 0.6f;
            if (fromBehind)
            {
                chance -= 0.28f;
            }

            chance = Mathf.Clamp01(chance);

            if (UnityEngine.Random.value < chance)
            {
                Vector3 direction = toVictim.sqrMagnitude > 0.01f ? toVictim.normalized : tackler.transform.forward;
                Vector3 velocity = direction * 2.5f + Vector3.up * 0.35f;
                ReleaseBall(victim, velocity, Vector3.zero);
                lastTouchPlayer = tackler;
                lastTouchTeam = tackler.TeamIndex;
                tackler.ActionCooldown = 0.3f;
                return true;
            }

            CommitFoul(tackler, victim, fromBehind);
            return false;
        }

        private void CommitFoul(PlayerAgent offender, PlayerAgent victim, bool fromBehind)
        {
            teams[offender.TeamIndex].Fouls++;
            victim.Stun(0.75f);
            ReleaseBall(victim, Vector3.zero, Vector3.zero);

            float cardChance = fromBehind ? 0.5f : 0.18f;
            if (UnityEngine.Random.value < cardChance)
            {
                offender.GiveCard(CardType.Yellow);
                teams[offender.TeamIndex].YellowCards++;
                CardIssued?.Invoke(offender, CardType.Yellow);
                RaiseNotice("Yellow card - " + offender.Definition.playerName);
            }

            if (fromBehind && UnityEngine.Random.value < 0.1f)
            {
                offender.GiveCard(CardType.Red);
                teams[offender.TeamIndex].RedCards++;
                offender.SetActive(false);
                CardIssued?.Invoke(offender, CardType.Red);
                RaiseNotice("Red card - " + offender.Definition.playerName);
            }

            bool penalty = IsInsidePenaltyArea(victim.Position, offender.TeamIndex);
            if (penalty)
            {
                Restarts.RequestPenalty(victim.TeamIndex);
                RaiseNotice("Penalty!");
            }
            else
            {
                Restarts.RequestFreeKick(victim.Position, victim.TeamIndex);
                RaiseNotice("Free kick - " + teams[victim.TeamIndex].Name);
            }
        }

        private void CommitOffside(PlayerAgent offender)
        {
            teams[offender.TeamIndex].Offsides++;
            offender.OffsideFlag = false;
            offender.Stun(0.4f);
            RaiseNotice("Offside - " + offender.Definition.playerName);
            SetPhase(MatchPhase.OutOfPlay);
            Restarts.RequestFreeKick(offender.Position, 1 - offender.TeamIndex);
        }

        private void RecordOffsideSnapshot(int teamIndex)
        {
            float line = OffsideLine(teamIndex);
            float direction = teamIndex == 0 ? 1f : -1f;
            float ballDepth = Ball.Position.x * direction;

            TeamState team = teams[teamIndex];
            for (int i = 0; i < team.Players.Count; i++)
            {
                PlayerAgent agent = team.Players[i];
                if (!agent.IsActive || agent.IsGoalkeeper)
                {
                    agent.OffsideFlag = false;
                    continue;
                }

                float depth = agent.Position.x * direction;
                agent.OffsideFlag = depth > 0.5f && depth > line && depth > ballDepth + 0.2f;
            }
        }

        public void ClearOffsideFlags()
        {
            for (int side = 0; side < 2; side++)
            {
                TeamState team = teams[side];
                for (int i = 0; i < team.Players.Count; i++)
                {
                    team.Players[i].OffsideFlag = false;
                }
            }
        }

        private float PressureFactor(PlayerAgent agent)
        {
            PlayerAgent opponent = NearestOpponent(agent.Position, agent.TeamIndex);
            if (opponent == null)
            {
                return 0f;
            }

            float distance = Vector3.Distance(opponent.Position, agent.Position);
            return Mathf.Clamp01(1f - distance / 6f);
        }

        private void RegisterShot(PlayerAgent shooter, Vector3 velocity, Vector3 aimPoint)
        {
            int attackingTeam = shooter.TeamIndex;
            float direction = attackingTeam == 0 ? 1f : -1f;
            float goalLine = AttackGoal(attackingTeam).x;
            float horizontalSpeed = velocity.x * direction;

            if (horizontalSpeed < 2f)
            {
                return;
            }

            float distanceToLine = Mathf.Abs(goalLine - Ball.Position.x);
            float timeToLine = distanceToLine / horizontalSpeed;
            if (timeToLine > 2.6f)
            {
                return;
            }

            Vector3 predicted = Ball.Position + velocity * timeToLine;
            predicted.y -= 0.5f * 9.81f * timeToLine * timeToLine;
            predicted.z = Mathf.Clamp(predicted.z, -GameConstants.GoalHalfWidth * 1.5f, GameConstants.GoalHalfWidth * 1.5f);

            bool onTarget = Mathf.Abs(predicted.z) < GameConstants.GoalHalfWidth - 0.06f &&
                            predicted.y > 0.05f && predicted.y < GameConstants.GoalHeight - 0.04f;

            if (onTarget)
            {
                teams[attackingTeam].ShotsOnTarget++;
            }

            PlayerAgent goalkeeper = teams[1 - attackingTeam].Goalkeeper;
            if (goalkeeper == null || !goalkeeper.IsActive)
            {
                return;
            }

            float lateral = Mathf.Abs(predicted.z - goalkeeper.Position.z);
            float reach = 3.0f * Mathf.Lerp(0.78f, 1.16f, goalkeeper.Definition.NormalizedRating);

            if (IsUserTeam(attackingTeam))
            {
                float difficulty = IsOneVsOne
                    ? (float)Config.Settings.oneVsOneDifficulty * 2f
                    : (float)Config.Settings.difficulty;
                reach *= 1f + difficulty * 0.035f;
            }

            bool reachable = onTarget && lateral < reach && predicted.y < 2.3f && UnityEngine.Random.value < 0.86f;

            Vector3 diveTarget = new Vector3(goalLine - direction * 0.35f, 0f, Mathf.Clamp(predicted.z, -3.3f, 3.3f));

            if (reachable)
            {
                savePending[1 - attackingTeam] = true;
                savePoint[1 - attackingTeam] = diveTarget;
                saveTimer[1 - attackingTeam] = 0f;
            }
        }

        public bool TryGetSavePoint(int teamIndex, out Vector3 point)
        {
            point = savePoint[teamIndex];
            return savePending[teamIndex];
        }

        private void UpdateShotResolution(float deltaTime)
        {
            for (int side = 0; side < 2; side++)
            {
                if (!savePending[side])
                {
                    continue;
                }

                saveTimer[side] += deltaTime;
                PlayerAgent goalkeeper = teams[side].Goalkeeper;

                if (goalkeeper == null || !goalkeeper.IsActive || BallOwner != null || Ball.IsHeld)
                {
                    savePending[side] = false;
                    continue;
                }

                Vector3 ballPosition = Ball.Position;
                float lateral = Mathf.Abs(ballPosition.z - goalkeeper.Position.z);
                float depth = Mathf.Abs(ballPosition.x - goalkeeper.Position.x);

                if (lateral < 2.6f && depth < 2.4f)
                {
                    savePending[side] = false;
                    ResolveSave(goalkeeper);
                }
                else if (saveTimer[side] > 2.2f)
                {
                    savePending[side] = false;
                }
            }
        }

        private void ResolveSave(PlayerAgent goalkeeper)
        {
            bool parry = Ball.Speed > 21f && UnityEngine.Random.value < 0.42f;
            goalkeeper.PlayAction(PlayerAction.Save, 0.9f);

            if (shootoutMode)
            {
                ResolveShootoutKick(false);
            }

            if (parry)
            {
                Vector3 velocity = Ball.Velocity;
                Vector3 deflected = new Vector3(
                    -velocity.x * 0.22f,
                    Mathf.Max(2.5f, Mathf.Abs(velocity.y) * 0.2f + 3.5f),
                    velocity.z * 0.22f + UnityEngine.Random.Range(-5f, 5f));

                Ball.ReleasePossession(deflected, Vector3.zero, goalkeeper.Rig != null ? goalkeeper.Rig.BodyCollider : null);
                lastTouchPlayer = goalkeeper;
                lastTouchTeam = goalkeeper.TeamIndex;
                RaiseNotice("What a save!");
            }
            else
            {
                TakePossession(goalkeeper);
                RaiseNotice("Claimed by " + goalkeeper.Definition.playerName);
            }
        }

        public void DistributeFromGoalkeeper(PlayerAgent goalkeeper, float deltaTime)
        {
            goalkeeperDistributionTimer += deltaTime;
            if (goalkeeperDistributionTimer < 1.4f)
            {
                return;
            }

            goalkeeperDistributionTimer = 0f;

            PlayerAgent option = FindGoalkeeperOption(goalkeeper);
            if (option != null)
            {
                TryPass(goalkeeper, option, 1f, false);
                return;
            }

            Vector3 target = AttackGoal(goalkeeper.TeamIndex);
            Vector3 direction = (target - goalkeeper.Position).normalized;
            ReleaseBall(goalkeeper, direction * 21f + Vector3.up * 10f, Vector3.zero);
        }

        private PlayerAgent FindGoalkeeperOption(PlayerAgent goalkeeper)
        {
            TeamState team = teams[goalkeeper.TeamIndex];
            PlayerAgent best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < team.Players.Count; i++)
            {
                PlayerAgent candidate = team.Players[i];
                if (candidate == goalkeeper || !candidate.IsActive || candidate.SentOff)
                {
                    continue;
                }

                float distance = Vector3.Distance(goalkeeper.Position, candidate.Position);
                if (distance < 6f || distance > 42f)
                {
                    continue;
                }

                float openness = NearestOpponentDistance(candidate.Position, candidate.TeamIndex);
                float score = openness * 1.6f - distance * 0.12f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        public void CommitGoal(int teamIndex, PlayerAgent scorer, bool ownGoal)
        {
            Score[teamIndex]++;
            teams[teamIndex].Score = Score[teamIndex];
            ScoreChanged?.Invoke(Score[0], Score[1]);
            SetPhase(MatchPhase.GoalCelebration);
            RaiseNotice(ownGoal ? "Own goal!" : "GOAL! " + teams[teamIndex].Name);

            if (scorer != null && !ownGoal)
            {
                scorer.PlayAction(PlayerAction.Celebrate, 3.2f);
            }

            GoalScored?.Invoke(teamIndex, scorer, ownGoal);
            StartCoroutine(GoalCelebrationRoutine(1 - teamIndex));
        }


        /// <summary>
        /// Whips a cross from a wide area into the penalty box. The target is the best central
        /// runner rather than an exact feet position, so the cross can be attacked in the air.
        /// </summary>
        public bool TryCross(PlayerAgent crosser, Vector3 targetPoint)
        {
            if (crosser == null || Ball == null || BallOwner != crosser || crosser.IsStunned || crosser.ActionCooldown > 0f)
            {
                return false;
            }

            Vector3 start = Ball.Position;
            Vector3 direction = targetPoint - start;
            direction.y = 0f;
            if (direction.sqrMagnitude < 4f)
            {
                return false;
            }

            float distance = direction.magnitude;
            direction.Normalize();

            float accuracy = Mathf.Clamp01(crosser.Definition.PassingAccuracy + AiAccuracyBonus(crosser.TeamIndex));
            float errorDegrees = (1f - accuracy) * 14f * UnityEngine.Random.Range(-1f, 1f);
            direction = Quaternion.Euler(0f, errorDegrees, 0f) * direction;

            float speed = Mathf.Clamp(12f + distance * 0.35f, 14f, 24f);
            float loft = Mathf.Clamp(0.22f + distance * 0.004f, 0.22f, 0.34f);
            Vector3 velocity = direction * speed + Vector3.up * (speed * loft);

            RecordOffsideSnapshot(crosser.TeamIndex);
            crosser.ActionCooldown = 0.7f;
            crosser.PlayAction(PlayerAction.Pass, 0.5f);
            ReleaseBall(crosser, velocity, Vector3.up * UnityEngine.Random.Range(-8f, 8f));
            teams[crosser.TeamIndex].Crosses++;
            return true;
        }

        private System.Collections.IEnumerator GoalCelebrationRoutine(int concedingTeam)
        {
            yield return new WaitForSeconds(3.4f);
            Restarts.KickOff(concedingTeam);
        }
    }
}
