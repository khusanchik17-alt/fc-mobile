using System.Collections.Generic;
using UF.Network;
using UF.Simulation;
using UnityEngine;

namespace UF.Match
{
    /// <summary>
    /// Server-authoritative hooks. The offline game never calls these methods; a network server
    /// uses them to apply client inputs and a client uses them to apply authoritative snapshots.
    /// A team can own more than one network-controlled player, which keeps the door open for 2v2.
    /// </summary>
    public sealed partial class MatchEngine
    {
        private static readonly PlayerAgent[] NoNetworkPlayers = new PlayerAgent[0];
        private readonly List<PlayerAgent>[] networkControlledPlayers =
        {
            new List<PlayerAgent>(),
            new List<PlayerAgent>()
        };

        public bool IsNetworkControlledTeam(int teamIndex)
        {
            return teamIndex >= 0 && teamIndex < networkControlledPlayers.Length &&
                   networkControlledPlayers[teamIndex].Count > 0;
        }

        public PlayerAgent GetNetworkControlledPlayer(int teamIndex)
        {
            return teamIndex >= 0 && teamIndex < networkControlledPlayers.Length &&
                   networkControlledPlayers[teamIndex].Count > 0
                ? networkControlledPlayers[teamIndex][0]
                : null;
        }

        public IReadOnlyList<PlayerAgent> GetNetworkControlledPlayers(int teamIndex)
        {
            return teamIndex >= 0 && teamIndex < networkControlledPlayers.Length
                ? networkControlledPlayers[teamIndex]
                : NoNetworkPlayers;
        }

        public void SetNetworkControlledPlayer(int teamIndex, PlayerAgent agent)
        {
            if (teamIndex < 0 || teamIndex >= networkControlledPlayers.Length)
            {
                return;
            }

            ClearNetworkControlledPlayers(teamIndex);
            AddNetworkControlledPlayer(teamIndex, agent);
        }

        public void AddNetworkControlledPlayer(int teamIndex, PlayerAgent agent)
        {
            if (teamIndex < 0 || teamIndex >= networkControlledPlayers.Length || agent == null ||
                agent.TeamIndex != teamIndex)
            {
                return;
            }

            if (!networkControlledPlayers[teamIndex].Contains(agent))
            {
                networkControlledPlayers[teamIndex].Add(agent);
            }

            agent.IsUserControlled = true;
        }

        public bool RemoveNetworkControlledPlayer(PlayerAgent agent)
        {
            if (agent == null || agent.TeamIndex < 0 || agent.TeamIndex >= networkControlledPlayers.Length)
            {
                return false;
            }

            if (!networkControlledPlayers[agent.TeamIndex].Remove(agent))
            {
                return false;
            }

            if (agent != controlledPlayer)
            {
                agent.IsUserControlled = false;
            }

            return true;
        }

        public void ClearNetworkControlledPlayers(int teamIndex)
        {
            if (teamIndex < 0 || teamIndex >= networkControlledPlayers.Length)
            {
                return;
            }

            List<PlayerAgent> controlled = networkControlledPlayers[teamIndex];
            for (int i = 0; i < controlled.Count; i++)
            {
                if (controlled[i] != null && controlled[i] != controlledPlayer)
                {
                    controlled[i].IsUserControlled = false;
                }
            }

            controlled.Clear();
        }

        public void ApplyNetworkMovement(int teamIndex, Vector3 movement, bool sprint, float deltaTime)
        {
            ApplyNetworkMovement(GetNetworkControlledPlayer(teamIndex), movement, sprint, deltaTime);
        }

        public void ApplyNetworkMovement(PlayerAgent agent, Vector3 movement, bool sprint, float deltaTime)
        {
            if (agent == null || !agent.IsActive)
            {
                return;
            }

            if (movement.sqrMagnitude > 0.0001f)
            {
                agent.MoveInDirection(movement.normalized, sprint, deltaTime);
            }
            else
            {
                agent.Stop(deltaTime);
            }
        }

        public void ApplyNetworkAction(int teamIndex, NetworkAction action)
        {
            ApplyNetworkAction(GetNetworkControlledPlayer(teamIndex), action);
        }

        public void ApplyNetworkAction(PlayerAgent agent, NetworkAction action)
        {
            if (agent == null || !agent.IsActive)
            {
                return;
            }

            PlayerAgent previous = controlledPlayer;
            controlledPlayer = agent;
            switch (action)
            {
                case NetworkAction.Pass:
                    RequestPass(false);
                    break;
                case NetworkAction.ThroughBall:
                    RequestPass(true);
                    break;
                case NetworkAction.Shot:
                    RequestShot(0.75f);
                    break;
                case NetworkAction.Tackle:
                    RequestTackle();
                    break;
                case NetworkAction.Skill:
                    RequestSkill();
                    break;
                case NetworkAction.Switch:
                    SwitchPlayer();
                    break;
                case NetworkAction.Substitute:
                    RequestSubstitution();
                    break;
            }

            controlledPlayer = previous;
        }

        public void ApplyNetworkSnapshot(MatchSnapshot snapshot)
        {
            if (snapshot.Players == null)
            {
                return;
            }

            Score[0] = snapshot.HomeScore;
            Score[1] = snapshot.AwayScore;
            if (Clock != null)
            {
                Clock.SetNetworkTime(snapshot.MatchMinutes, snapshot.Half);
            }

            int count = Mathf.Min(players.Count, snapshot.Players.Length);
            for (int i = 0; i < count; i++)
            {
                PlayerAgent agent = players[i];
                NetworkPlayerSnapshot state = snapshot.Players[i];
                agent.Teleport(state.Position);
                agent.FaceDirection(state.Rotation * Vector3.forward);
                if (agent.IsActive != state.Active)
                {
                    agent.SetActive(state.Active);
                }

                agent.HasBall = state.HasBall;
            }

            if (Ball != null)
            {
                Ball.ApplyNetworkState(snapshot.Ball.Position, snapshot.Ball.Velocity, snapshot.Ball.Spin, snapshot.Ball.Held);
            }
        }

        private void ResetNetworkState()
        {
            for (int i = 0; i < networkControlledPlayers.Length; i++)
            {
                ClearNetworkControlledPlayers(i);
            }
        }
    }
}
