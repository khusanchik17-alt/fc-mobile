using UF.Core;
using UF.Data;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.AI
{
    /// <summary>
    /// Individual decision making. Runs at roughly 11 Hz and only produces a movement target or a
    /// ball action, which keeps per-frame cost flat and makes behaviour easy to tune.
    /// </summary>
    public sealed class PlayerBrain
    {
        private const float DecisionInterval = 0.09f;

        private readonly PlayerAgent agent;
        private readonly TeamBrain team;
        private Vector3 target;
        private bool sprint;
        private float decisionTimer;

        public PlayerBrain(PlayerAgent agent, TeamBrain team)
        {
            this.agent = agent;
            this.team = team;
            target = agent.Position;
        }

        public Vector3 CurrentTarget => target;

        public void Tick(MatchEngine match, float deltaTime)
        {
            if (agent == null || !agent.IsActive || agent.SentOff)
            {
                return;
            }

            if (agent.IsUserControlled && agent.IsGoalkeeper &&
                (match.IsUserTeam(agent.TeamIndex) || match.IsNetworkControlledTeam(agent.TeamIndex)))
            {
                return;
            }

            if (agent.IsGoalkeeper)
            {
                GoalkeeperBrain.Tick(agent, match, deltaTime);
                return;
            }

            if (match.Phase == MatchPhase.GoalCelebration || match.Phase == MatchPhase.HalfTime)
            {
                agent.Stop(deltaTime);
                return;
            }

            if (match.Phase != MatchPhase.InPlay)
            {
                target = match.Restarts.GetTargetFor(agent);
                sprint = false;
                agent.MoveTowards(target, false, deltaTime, match.AiSpeedScale(agent.TeamIndex));
                return;
            }

            if (match.IsShootout && match.Phase == MatchPhase.InPlay)
            {
                agent.Stop(deltaTime);
                return;
            }

            if (agent.IsUserControlled && (match.IsUserTeam(agent.TeamIndex) || match.IsNetworkControlledTeam(agent.TeamIndex)))
            {
                return;
            }

            decisionTimer -= deltaTime;
            if (decisionTimer <= 0f)
            {
                decisionTimer = DecisionInterval * match.AiDecisionScale(agent.TeamIndex) + Random.value * 0.05f;
                Decide(match);
            }

            agent.MoveTowards(target, sprint, deltaTime, match.AiSpeedScale(agent.TeamIndex));
        }

        private void Decide(MatchEngine match)
        {
            sprint = false;

            if (agent.HasBall)
            {
                DecideWithBall(match);
                return;
            }

            if (match.BallOwner == null)
            {
                DecideLooseBall(match);
                return;
            }

            if (match.OwnerTeam == agent.TeamIndex)
            {
                DecideSupport(match);
                return;
            }

            DecideDefending(match);
        }

        private void DecideWithBall(MatchEngine match)
        {
            Vector3 goal = match.AttackGoal(agent.TeamIndex);
            float distanceToGoal = Vector3.Distance(agent.Position, goal);
            PlayerAgent presser = match.NearestOpponent(agent.Position, agent.TeamIndex);
            float pressure = presser != null ? Vector3.Distance(presser.Position, agent.Position) : 99f;

            bool central = Mathf.Abs(agent.Position.z) < 20f;
            bool inRange = distanceToGoal < 27f && central;
            bool wide = Mathf.Abs(agent.Position.z) > GameConstants.HalfWidth * 0.55f;

            if (match.IsOneVsOne)
            {
                float rating = agent.Definition.NormalizedRating;
                inRange = distanceToGoal < Mathf.Lerp(20f, 30f, rating) &&
                          Mathf.Abs(agent.Position.z) < Mathf.Lerp(10f, 18f, rating);
            }

            if (wide && distanceToGoal < 38f && agent.ActionCooldown <= 0f)
            {
                Vector3 crossTarget = FindCrossTarget(match);
                if (crossTarget.sqrMagnitude > 0.01f && match.TryCross(agent, crossTarget))
                {
                    target = agent.Position;
                    return;
                }
            }

            if (inRange && agent.ActionCooldown <= 0f)
            {
                float aimWidth = Mathf.Lerp(3.1f, 0.7f, agent.Definition.NormalizedRating);
                Vector3 aim = goal;
                aim.z += Random.Range(-aimWidth, aimWidth);
                aim.y = Random.Range(0.15f, 1.5f);

                if (match.IsOneVsOne)
                {
                    PlayerAgent goalkeeper = match.GetTeam(1 - agent.TeamIndex).Goalkeeper;
                    if (goalkeeper != null && Mathf.Abs(goalkeeper.Position.z) > 0.35f)
                    {
                        float oppositeSide = goalkeeper.Position.z > 0f ? -1f : 1f;
                        float tacticalAim = oppositeSide * aimWidth * 0.75f;
                        aim.z = Mathf.Lerp(aim.z, tacticalAim, match.AiDifficulty01(agent.TeamIndex));
                    }
                }

                float power = Mathf.Clamp(0.55f + distanceToGoal / 40f + Random.Range(-0.08f, 0.12f), 0.5f, 1f);
                if (match.TryShot(agent, aim, power))
                {
                    target = agent.Position;
                    return;
                }
            }

            bool pressured = pressure < 3.2f;
            bool wantsPass = pressured || Random.value < 0.16f;

            if (wantsPass && agent.ActionCooldown <= 0f)
            {
                bool throughBall = distanceToGoal < 42f && Random.value < 0.22f;
                PlayerAgent receiver = FindBestPassTarget(match, throughBall);
                if (receiver != null && match.TryPass(agent, receiver, throughBall ? 0.95f : 0.85f, throughBall))
                {
                    target = agent.Position;
                    return;
                }
            }

            Vector3 direction = (goal - agent.Position);
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.5f)
            {
                direction = Vector3.forward;
            }

            direction.Normalize();

            if (presser != null && pressure < 5f)
            {
                Vector3 away = agent.Position - presser.Position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.01f)
                {
                    direction = (direction + away.normalized * 0.85f).normalized;
                }
            }

            // Steer away from the touchline.
            if (Mathf.Abs(agent.Position.z) > GameConstants.HalfWidth - 5f)
            {
                direction.z = -Mathf.Sign(agent.Position.z) * 0.8f;
                direction.Normalize();
            }

            target = agent.Position + direction * 7f;
            if (match.IsOneVsOne)
            {
                target.x = Mathf.Clamp(target.x, -GameConstants.HalfLength + 1f, GameConstants.HalfLength - 1f);
                target.z = Mathf.Clamp(target.z, -GameConstants.HalfWidth + 1f, GameConstants.HalfWidth - 1f);
            }

            sprint = pressure > 5f && agent.Stamina > 0.2f;
        }

        private void DecideLooseBall(MatchEngine match)
        {
            Vector3 ballPosition = match.Ball.Position;
            float distance = Vector3.Distance(agent.Position, ballPosition);

            PlayerAgent nearest = match.NearestPlayerToBall(agent.TeamIndex, false);
            bool isNearest = nearest == agent;
            bool secondNearest = team.SupportPresser == agent;

            if (isNearest || secondNearest || distance < 9f)
            {
                target = PredictBallPosition(match, 0.35f);
                sprint = true;
                return;
            }

            target = team.FormationTarget(agent, match);
            sprint = distance > 14f;
        }

        private void DecideSupport(MatchEngine match)
        {
            target = team.SupportTarget(agent, match);

            float distance = Vector3.Distance(agent.Position, target);
            sprint = distance > 9f && agent.Stamina > 0.15f;

            PlayerAgent carrier = match.BallOwner;
            if (carrier != null && carrier != agent)
            {
                float carrierPressure = match.NearestOpponentDistance(carrier.Position, carrier.TeamIndex);
                if (carrierPressure < 2.2f && distance < 12f)
                {
                    // Show for a short option instead of running away from the ball.
                    Vector3 supportPoint = carrier.Position + (agent.Position - carrier.Position).normalized * 6f;
                    target = supportPoint;
                    sprint = false;
                }
            }
        }

        private void DecideDefending(MatchEngine match)
        {
            PlayerAgent carrier = match.BallOwner;

            if (team.IsPresser(agent) && carrier != null)
            {
                if (match.IsOneVsOne)
                {
                    DecideOneVsOneDefending(match, carrier);
                    return;
                }

                target = carrier.Position + carrier.Velocity * 0.25f;
                sprint = true;

                float distance = Vector3.Distance(agent.Position, carrier.Position);
                if (distance < GameConstants.TackleRadius && agent.ActionCooldown <= 0f)
                {
                    float chance = agent.Definition.TackleSkill * (distance < 1.0f ? 0.75f : 0.45f);
                    if (Random.value < chance)
                    {
                        match.TryTackle(agent);
                    }
                }

                return;
            }

            target = team.DefensiveTarget(agent, match);
            float distanceToTarget = Vector3.Distance(agent.Position, target);
            sprint = distanceToTarget > 13f && agent.Stamina > 0.1f;
        }

        private void DecideOneVsOneDefending(MatchEngine match, PlayerAgent carrier)
        {
            float lead = Mathf.Lerp(0.05f, 0.3f, match.AiDifficulty01(agent.TeamIndex));
            target = carrier.Position + carrier.Velocity * lead;

            float distance = Vector3.Distance(agent.Position, carrier.Position);
            if (distance > 2.4f)
            {
                Vector3 goalSide = (match.OwnGoal(agent.TeamIndex) - carrier.Position).normalized;
                target += goalSide * 1.2f;
            }

            target.x = Mathf.Clamp(target.x, -GameConstants.HalfLength + 1f, GameConstants.HalfLength - 1f);
            target.z = Mathf.Clamp(target.z, -GameConstants.HalfWidth + 1f, GameConstants.HalfWidth - 1f);
            sprint = distance > 1.6f && agent.Stamina > 0.12f;

            if (distance < GameConstants.TackleRadius && agent.ActionCooldown <= 0f)
            {
                float chance = agent.Definition.TackleSkill * (distance < 1f ? 0.75f : 0.45f);
                if (Random.value < chance)
                {
                    match.TryTackle(agent);
                }
            }
        }

        private Vector3 FindCrossTarget(MatchEngine match)
        {
            TeamState ownTeam = match.GetTeam(agent.TeamIndex);
            PlayerAgent best = null;
            float bestScore = float.MinValue;
            Vector3 goal = match.AttackGoal(agent.TeamIndex);

            for (int i = 0; i < ownTeam.Players.Count; i++)
            {
                PlayerAgent candidate = ownTeam.Players[i];
                if (candidate == agent || !candidate.IsActive || candidate.SentOff || candidate.IsGoalkeeper)
                {
                    continue;
                }

                float distanceToGoal = Vector3.Distance(candidate.Position, goal);
                if (distanceToGoal > 26f)
                {
                    continue;
                }

                float central = 1f - Mathf.Clamp01(Mathf.Abs(candidate.Position.z) / 20f);
                float score = central * 10f - distanceToGoal * 0.2f + candidate.Definition.rating * 0.05f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best == null)
            {
                return Vector3.zero;
            }

            Vector3 target = best.Position + best.Velocity * 0.35f;
            target.z = Mathf.Clamp(target.z, -12f, 12f);
            target.x = Mathf.Clamp(target.x, -GameConstants.HalfLength + 3f, GameConstants.HalfLength - 3f);
            target.y = 0f;
            return target;
        }

        public PlayerAgent FindBestPassTarget(MatchEngine match, bool throughBall)
        {
            TeamState ownTeam = match.GetTeam(agent.TeamIndex);
            PlayerAgent best = null;
            float bestScore = float.MinValue;
            Vector3 goal = match.AttackGoal(agent.TeamIndex);

            for (int i = 0; i < ownTeam.Players.Count; i++)
            {
                PlayerAgent candidate = ownTeam.Players[i];
                if (candidate == agent || !candidate.IsActive || candidate.SentOff ||
                    (candidate.IsGoalkeeper && !match.IsOneVsOne))
                {
                    continue;
                }

                float distance = Vector3.Distance(agent.Position, candidate.Position);
                if (distance < 4f || distance > 46f)
                {
                    continue;
                }

                Vector3 toCandidate = candidate.Position - agent.Position;
                float forwardness = Vector3.Dot(toCandidate.normalized, (goal - agent.Position).normalized);

                float openness = match.NearestOpponentDistance(candidate.Position, candidate.TeamIndex);
                float laneClear = match.IsPassLaneClear(agent.Position, candidate.Position, 2.2f) ? 1f : 0f;

                float score = forwardness * 12f + Mathf.Min(openness, 12f) * 1.4f + laneClear * 10f - distance * 0.18f;

                if (throughBall)
                {
                    float spaceBehind = match.SpaceBehind(candidate, agent.TeamIndex);
                    score += spaceBehind * 1.2f;
                }

                if (candidate.Definition.rating > 82)
                {
                    score += 1.5f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private Vector3 PredictBallPosition(MatchEngine match, float time)
        {
            Vector3 position = match.Ball.Position;
            Vector3 velocity = match.Ball.Velocity;
            Vector3 predicted = position + velocity * time;
            predicted.y = 0f;
            return predicted;
        }
    }
}
