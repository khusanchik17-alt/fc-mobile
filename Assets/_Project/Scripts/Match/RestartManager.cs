using UF.AI;
using UF.Core;
using UF.Data;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    /// <summary>
    /// Handles every stoppage: kick-offs, throw-ins, corners, goal kicks, free kicks and penalties.
    /// A short delay lets the camera and UI react before the restart is taken.
    /// </summary>
    public sealed class RestartManager
    {
        public enum RestartKind
        {
            None,
            KickOff,
            ThrowIn,
            Corner,
            GoalKick,
            FreeKick,
            Penalty
        }

        private readonly MatchEngine match;
        private RestartKind kind;
        private Vector3 position;
        private int teamIndex;
        private float timer;
        private bool pending;
        private PlayerAgent taker;
        private bool shootoutPenalty;

        public RestartKind CurrentKind => kind;
        public bool IsPending => pending;
        public Vector3 RestartPosition => position;
        public int RestartTeam => teamIndex;
        public PlayerAgent Taker => taker;
        public PlayerAgent PenaltyTaker => taker;
        public PlayerAgent DefendingGoalkeeper => match.GetTeam(1 - teamIndex)?.Goalkeeper;
        public bool IsPenalty => kind == RestartKind.Penalty;

        public RestartManager(MatchEngine match)
        {
            this.match = match;
        }

        public void KickOff(int kickingTeam)
        {
            Begin(RestartKind.KickOff, Vector3.zero, kickingTeam, 1.1f);
        }

        public void RequestThrowIn(Vector3 restartPosition, int team)
        {
            Begin(RestartKind.ThrowIn, restartPosition, team, 1.15f);
        }

        public void RequestCorner(int team, float side)
        {
            float z = Mathf.Sign(side) * (GameConstants.HalfWidth - 0.3f);
            float x = (team == 0 ? 1f : -1f) * (GameConstants.HalfLength - 0.3f);
            Begin(RestartKind.Corner, new Vector3(x, 0f, z), team, 1.4f);
        }

        public void RequestGoalKick(int team)
        {
            float inward = team == 0 ? 1f : -1f;
            float goalLine = team == 0 ? -GameConstants.HalfLength : GameConstants.HalfLength;
            Vector3 spot = new Vector3(goalLine + inward * GameConstants.SixYardDepth, 0f, 0f);
            Begin(RestartKind.GoalKick, spot, team, 1.3f);
        }

        public void RequestFreeKick(Vector3 restartPosition, int team)
        {
            restartPosition.y = 0f;
            restartPosition.x = Mathf.Clamp(restartPosition.x, -GameConstants.HalfLength + 1f, GameConstants.HalfLength - 1f);
            restartPosition.z = Mathf.Clamp(restartPosition.z, -GameConstants.HalfWidth + 1f, GameConstants.HalfWidth - 1f);
            Begin(RestartKind.FreeKick, restartPosition, team, 1.5f);
        }

        public void RequestPenalty(int team, bool shootout = false)
        {
            shootoutPenalty = shootout;
            Vector3 spot = new Vector3(
                (GameConstants.HalfLength - GameConstants.PenaltySpotDistance) * (team == 0 ? 1f : -1f),
                0f,
                0f);
            Begin(RestartKind.Penalty, spot, team, 1.6f);
        }

        private void Begin(RestartKind newKind, Vector3 restartPosition, int team, float delay)
        {
            kind = newKind;
            position = restartPosition;
            teamIndex = team;
            timer = delay;
            pending = true;

            taker = newKind == RestartKind.GoalKick || newKind == RestartKind.Penalty
                ? match.GetTeam(team)?.Goalkeeper
                : match.NearestPlayerToBall(team, false);

            if (newKind == RestartKind.Penalty)
            {
                taker = FindPenaltyTaker(team);
            }

            match.SetPhase(MatchPhase.OutOfPlay);
        }

        public void Tick(float deltaTime)
        {
            if (!pending)
            {
                return;
            }

            timer -= deltaTime;
            if (timer <= 0f)
            {
                pending = false;
                Execute();
            }
        }

        /// <summary>Where a player should head while the restart is being prepared.</summary>
        public Vector3 GetTargetFor(PlayerAgent agent)
        {
            if (agent == null)
            {
                return agent != null ? agent.Position : Vector3.zero;
            }

            TeamState team = match.GetTeam(agent.TeamIndex);
            if (team == null || team.Brain == null)
            {
                return agent.Position;
            }

            if (agent == taker && pending)
            {
                return position;
            }

            if (kind == RestartKind.Penalty)
            {
                float inward = teamIndex == 0 ? 1f : -1f;
                float behind = agent.TeamIndex == teamIndex ? 3.5f : 9.15f;
                Vector3 spot = position;
                return new Vector3(spot.x - inward * behind, 0f, Mathf.Clamp(agent.Position.z, -14f, 14f));
            }

            if (kind == RestartKind.Corner)
            {
                bool attacking = agent.TeamIndex == teamIndex;
                if (attacking && !agent.IsGoalkeeper)
                {
                    float inward = teamIndex == 0 ? 1f : -1f;
                    Vector3 boxPoint = new Vector3(
                        (GameConstants.HalfLength - 9f) * inward,
                        0f,
                        Random.Range(-8f, 8f));
                    return boxPoint;
                }
            }

            return team.Brain.FormationTarget(agent, match);
        }

        private void Execute()
        {
            match.ClearOffsideFlags();

            switch (kind)
            {
                case RestartKind.KickOff:
                    ExecuteKickOff();
                    break;
                case RestartKind.ThrowIn:
                    ExecuteThrowIn();
                    break;
                case RestartKind.Corner:
                    ExecuteSetPiece(1.6f);
                    break;
                case RestartKind.GoalKick:
                    ExecuteGoalKick();
                    break;
                case RestartKind.FreeKick:
                    ExecuteSetPiece(2.2f);
                    break;
                case RestartKind.Penalty:
                    ExecutePenalty();
                    break;
            }
        }

        private void ExecuteKickOff()
        {
            for (int side = 0; side < 2; side++)
            {
                TeamState team = match.GetTeam(side);
                if (team == null)
                {
                    continue;
                }

                for (int i = 0; i < team.Players.Count; i++)
                {
                    PlayerAgent agent = team.Players[i];
                    Vector3 target = team.Brain.FormationTarget(agent, match);
                    agent.Teleport(target);
                    agent.FaceDirection(new Vector3(side == 0 ? 1f : -1f, 0f, 0f));
                }
            }

            TeamState kickingTeam = match.GetTeam(teamIndex);
            if (kickingTeam == null)
            {
                return;
            }

            PlayerAgent kicker = match.IsOneVsOne
                ? match.NearestPlayerToBall(teamIndex, false)
                : kickingTeam.Players.Count > 9 ? kickingTeam.Players[9] : null;
            if (kicker == null && !match.IsOneVsOne)
            {
                kicker = match.NearestPlayerToBall(teamIndex, false);
            }

            if (kicker == null)
            {
                return;
            }

            float direction = teamIndex == 0 ? 1f : -1f;
            kicker.Teleport(new Vector3(-0.5f * direction, 0f, 0f));
            kicker.FaceDirection(new Vector3(direction, 0f, 0f));

            match.Ball.ResetTo(Vector3.zero);
            match.TakePossession(kicker);
            match.SetPhase(MatchPhase.InPlay);
        }

        private void ExecuteThrowIn()
        {
            TeamState team = match.GetTeam(teamIndex);
            if (team == null || taker == null)
            {
                return;
            }

            float inward = Mathf.Sign(-position.z);
            Vector3 spot = position + new Vector3(0f, 0f, inward * 0.45f);
            taker.Teleport(spot);
            taker.FaceDirection(new Vector3(0f, 0f, inward));

            match.Ball.ResetTo(spot + new Vector3(0f, GameConstants.BallRadius, 0f));
            match.TakePossession(taker);
            match.SetPhase(MatchPhase.InPlay);
        }

        private void ExecuteSetPiece(float approachDistance)
        {
            TeamState team = match.GetTeam(teamIndex);
            if (team == null || taker == null)
            {
                return;
            }

            float inward = teamIndex == 0 ? -1f : 1f;
            Vector3 spot = position;
            taker.Teleport(spot + new Vector3(inward * approachDistance, 0f, 0f));
            taker.FaceDirection(spot - taker.Position);

            match.Ball.ResetTo(spot + new Vector3(0f, GameConstants.BallRadius, 0f));
            match.TakePossession(taker);
            match.SetPhase(MatchPhase.InPlay);
        }

        private void ExecuteGoalKick()
        {
            TeamState team = match.GetTeam(teamIndex);
            if (team == null)
            {
                return;
            }

            PlayerAgent goalkeeper = team.Goalkeeper != null ? team.Goalkeeper : taker;
            if (goalkeeper == null)
            {
                return;
            }

            goalkeeper.Teleport(position);
            goalkeeper.FaceDirection(new Vector3(teamIndex == 0 ? 1f : -1f, 0f, 0f));
            match.Ball.ResetTo(position + new Vector3(0f, GameConstants.BallRadius, 0f));
            match.TakePossession(goalkeeper);
            match.SetPhase(MatchPhase.InPlay);
        }

        private void ExecutePenalty()
        {
            TeamState attacking = match.GetTeam(teamIndex);
            TeamState defending = match.GetTeam(1 - teamIndex);
            if (attacking == null || defending == null || taker == null)
            {
                return;
            }

            float inward = teamIndex == 0 ? 1f : -1f;
            Vector3 spot = position;

            taker.Teleport(spot + new Vector3(-inward * 2.6f, 0f, 0f));
            taker.FaceDirection(spot - taker.Position);

            PlayerAgent goalkeeper = defending.Goalkeeper;
            if (goalkeeper != null)
            {
                goalkeeper.Teleport(new Vector3((GameConstants.HalfLength - 0.4f) * inward, 0f, 0f));
                goalkeeper.FaceDirection(spot - goalkeeper.Position);
            }

            foreach (PlayerAgent agent in attacking.Players)
            {
                if (agent == taker || agent.IsGoalkeeper)
                {
                    continue;
                }

                agent.Teleport(new Vector3(spot.x - inward * 6f, 0f, Random.Range(-16f, 16f)));
            }

            foreach (PlayerAgent agent in defending.Players)
            {
                if (agent == goalkeeper)
                {
                    continue;
                }

                agent.Teleport(new Vector3(spot.x - inward * 7f, 0f, Random.Range(-18f, 18f)));
            }

            match.Ball.ResetTo(spot + new Vector3(0f, GameConstants.BallRadius, 0f));
            match.BeginPenalty(taker, shootoutPenalty);
        }

        private PlayerAgent FindPenaltyTaker(int team)
        {
            TeamState state = match.GetTeam(team);
            if (state == null)
            {
                return null;
            }

            PlayerAgent best = null;
            int bestScore = int.MinValue;

            for (int i = 0; i < state.Players.Count; i++)
            {
                PlayerAgent agent = state.Players[i];
                if (agent.IsGoalkeeper || !agent.IsActive)
                {
                    continue;
                }

                int score = agent.Definition.shooting * 2 + agent.Definition.rating;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = agent;
                }
            }

            return best ?? state.Players[0];
        }
    }
}
