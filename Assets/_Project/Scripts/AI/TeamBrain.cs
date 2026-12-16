using System.Collections.Generic;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.AI
{
    /// <summary>
    /// Team-level intelligence: converts the formation into a shape that breathes with the ball,
    /// assigns pressing duty to the closest players and provides off-ball targets.
    /// </summary>
    public sealed class TeamBrain
    {
        public readonly TeamState Team;

        private PlayerAgent presser;
        private PlayerAgent supportPresser;
        private float roleTimer;

        public TeamBrain(TeamState team)
        {
            Team = team;
        }

        public PlayerAgent Presser => presser;
        public PlayerAgent SupportPresser => supportPresser;

        public bool IsPresser(PlayerAgent agent)
        {
            return agent != null && (agent == presser || agent == supportPresser);
        }

        public void RefreshRoles(MatchEngine match, float deltaTime)
        {
            roleTimer -= deltaTime;
            if (roleTimer > 0f)
            {
                return;
            }

            roleTimer = 0.22f;

            presser = null;
            supportPresser = null;
            float best = float.MaxValue;
            float second = float.MaxValue;

            for (int i = 0; i < Team.Players.Count; i++)
            {
                PlayerAgent agent = Team.Players[i];
                if (!agent.IsActive || agent.SentOff || agent.IsGoalkeeper)
                {
                    continue;
                }

                float distance = Vector3.SqrMagnitude(agent.Position - match.Ball.Position);
                if (distance < best)
                {
                    second = best;
                    supportPresser = presser;
                    best = distance;
                    presser = agent;
                }
                else if (distance < second)
                {
                    second = distance;
                    supportPresser = agent;
                }
            }

            if (match.AiDifficulty01(Team.Side) < 0.35f && supportPresser != null && Random.value < 0.45f)
            {
                supportPresser = null;
            }
        }

        /// <summary>Base shape position, shifted up and down the pitch with the ball.</summary>
        public Vector3 FormationTarget(PlayerAgent agent, MatchEngine match)
        {
            Vector3 ball = match.Ball.Position;
            float direction = Team.Side == 0 ? 1f : -1f;
            float progress = Mathf.InverseLerp(-GameConstants.HalfLength, GameConstants.HalfLength, ball.x * direction);
            float ballWidth = Mathf.Clamp(ball.z * direction / GameConstants.HalfWidth, -1f, 1f);

            float depthOffset = (progress - 0.5f) * 0.30f;
            float widthOffset = ballWidth * 0.20f;

            bool defending = match.OwnerTeam >= 0 && match.OwnerTeam != Team.Side;
            if (defending)
            {
                depthOffset -= 0.075f;
                widthOffset *= 1.35f;
            }

            float depth = Mathf.Clamp01(agent.Slot.depth + depthOffset);
            float width = Mathf.Clamp(agent.Slot.width + widthOffset, -1.05f, 1.05f);

            if (agent.Slot.position == PlayerPosition.CB)
            {
                depth = Mathf.Clamp(depth, 0.10f, 0.34f);
            }
            else if (agent.Slot.position == PlayerPosition.GK)
            {
                depth = 0.03f;
                width = 0f;
            }

            return TeamToWorld(depth, width);
        }

        /// <summary>Goal-side marking position against the nearest opponent in this zone.</summary>
        public Vector3 DefensiveTarget(PlayerAgent agent, MatchEngine match)
        {
            if (agent.IsGoalkeeper)
            {
                return FormationTarget(agent, match);
            }

            PlayerAgent mark = FindMarkingTarget(agent, match, 22f);
            if (mark != null)
            {
                Vector3 ownGoal = match.OwnGoal(Team.Side);
                Vector3 toGoal = (ownGoal - mark.Position).normalized;
                float goalSideDistance = agent.Slot.position == PlayerPosition.CB ? 1.8f : 2.4f;
                Vector3 marked = mark.Position + toGoal * goalSideDistance;

                // Stay compact instead of following runners all over the pitch.
                Vector3 shape = FormationTarget(agent, match);
                marked.z = Mathf.Clamp(marked.z, shape.z - 9f, shape.z + 9f);
                marked.x = Mathf.Clamp(marked.x, shape.x - 12f, shape.x + 12f);
                return marked;
            }

            return FormationTarget(agent, match);
        }

        /// <summary>Attacking run: shape position pushed towards goal but kept onside.</summary>
        public Vector3 SupportTarget(PlayerAgent agent, MatchEngine match)
        {
            Vector3 baseTarget = FormationTarget(agent, match);
            Vector3 goal = match.AttackGoal(Team.Side);
            Vector3 toGoal = (goal - baseTarget).normalized;

            float runDistance = agent.Definition.pace > 78f ? 7f : 4f;
            Vector3 target = baseTarget + toGoal * runDistance;

            float line = match.OffsideLine(Team.Side);
            float direction = Team.Side == 0 ? 1f : -1f;
            float targetDepth = target.x * direction;

            if (targetDepth > line - 0.6f)
            {
                target.x = (line - 0.6f) * direction;
            }

            target.z = Mathf.Clamp(target.z, -GameConstants.HalfWidth + 3f, GameConstants.HalfWidth - 3f);
            return target;
        }

        private PlayerAgent FindMarkingTarget(PlayerAgent agent, MatchEngine match, float maxDistance)
        {
            TeamState opponent = match.GetTeam(1 - Team.Side);
            PlayerAgent best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < opponent.Players.Count; i++)
            {
                PlayerAgent candidate = opponent.Players[i];
                if (!candidate.IsActive || candidate.SentOff || candidate.IsGoalkeeper)
                {
                    continue;
                }

                float distance = Vector3.Distance(agent.Position, candidate.Position);
                if (distance > maxDistance)
                {
                    continue;
                }

                // Prefer marking the most dangerous opponent: closest to our goal.
                float danger = Vector3.Distance(candidate.Position, match.OwnGoal(Team.Side));
                float score = distance * 0.5f + danger * 0.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        public Vector3 TeamToWorld(float depth, float width)
        {
            float x = -GameConstants.HalfLength + Mathf.Clamp01(depth) * GameConstants.PitchLength;
            float z = Mathf.Clamp(width, -1.05f, 1.05f) * GameConstants.HalfWidth;
            return Team.Side == 0 ? new Vector3(x, 0f, z) : new Vector3(-x, 0f, -z);
        }

        public Vector3 TeamSpace(Vector3 world)
        {
            float direction = Team.Side == 0 ? 1f : -1f;
            float depth = (world.x * direction + GameConstants.HalfLength) / GameConstants.PitchLength;
            float width = world.z * direction / GameConstants.HalfWidth;
            return new Vector3(depth, 0f, width);
        }
    }
}
