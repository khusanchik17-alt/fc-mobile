using System;
using System.Collections.Generic;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Authoritative match simulation. Clients only send inputs; this class advances the engine,
    /// captures snapshots and broadcasts them. It never trusts a client's score, clock or positions.
    /// </summary>
    public sealed class NetworkMatchServer
    {
        private const double InputTimeoutSeconds = 0.35;
        private readonly MatchEngine engine;
        private readonly Ball ball;
        private readonly INetworkTransport transport;
        private readonly string roomId;
        private readonly Dictionary<int, int> clientTeams = new Dictionary<int, int>();
        private readonly Dictionary<int, PlayerAgent> clientPlayers = new Dictionary<int, PlayerAgent>();
        private readonly Dictionary<int, ClientInputFrame> pendingInputs = new Dictionary<int, ClientInputFrame>();
        private readonly Dictionary<int, int> lastInputFrames = new Dictionary<int, int>();
        private readonly Dictionary<int, double> lastInputTimes = new Dictionary<int, double>();
        private readonly float snapshotInterval;
        private double lastSnapshotTime = -1d;
        private bool started;

        public int Frame { get; private set; }
        public double ServerTime { get; private set; }
        public MatchSnapshot LatestSnapshot { get; private set; }
        public bool IsStarted => started;
        public int ConnectedClients => clientTeams.Count;

        public NetworkMatchServer(
            MatchEngine matchEngine,
            Ball matchBall,
            INetworkTransport networkTransport,
            string networkRoomId,
            int snapshotRate = 20)
        {
            engine = matchEngine ?? throw new ArgumentNullException(nameof(matchEngine));
            ball = matchBall ?? throw new ArgumentNullException(nameof(matchBall));
            transport = networkTransport ?? throw new ArgumentNullException(nameof(networkTransport));
            roomId = string.IsNullOrEmpty(networkRoomId) ? "ROOM" : networkRoomId;
            snapshotInterval = 1f / Mathf.Max(1, snapshotRate);
            transport.MessageReceived += HandleMessage;
        }

        public PlayerAgent RegisterClient(int clientId, int teamIndex)
        {
            ValidateTeam(teamIndex);
            return RegisterClient(clientId, teamIndex, FindUnassignedPlayer(teamIndex));
        }

        public PlayerAgent RegisterClient(int clientId, int teamIndex, PlayerAgent controlledPlayer)
        {
            ValidateTeam(teamIndex);
            if (controlledPlayer == null)
            {
                controlledPlayer = FindUnassignedPlayer(teamIndex);
            }

            if (controlledPlayer == null)
            {
                throw new InvalidOperationException("No active player is available for team " + teamIndex);
            }

            if (controlledPlayer.TeamIndex != teamIndex)
            {
                throw new ArgumentException("Controlled player must belong to the requested team.", nameof(controlledPlayer));
            }

            PlayerAgent existing;
            if (clientPlayers.TryGetValue(clientId, out existing) && existing != controlledPlayer)
            {
                engine.RemoveNetworkControlledPlayer(existing);
            }

            foreach (KeyValuePair<int, PlayerAgent> assigned in clientPlayers)
            {
                if (assigned.Key != clientId && assigned.Value == controlledPlayer)
                {
                    throw new InvalidOperationException("Controlled player is already assigned to another client.");
                }
            }

            clientTeams[clientId] = teamIndex;
            clientPlayers[clientId] = controlledPlayer;
            engine.AddNetworkControlledPlayer(teamIndex, controlledPlayer);
            return controlledPlayer;
        }

        public void UnregisterClient(int clientId)
        {
            PlayerAgent player;
            if (clientPlayers.TryGetValue(clientId, out player))
            {
                engine.RemoveNetworkControlledPlayer(player);
            }

            clientTeams.Remove(clientId);
            clientPlayers.Remove(clientId);
            pendingInputs.Remove(clientId);
            lastInputFrames.Remove(clientId);
            lastInputTimes.Remove(clientId);
        }

        public bool Start()
        {
            if (started)
            {
                return false;
            }

            started = true;
            Frame = 0;
            ServerTime = 0d;
            lastSnapshotTime = -1d;
            engine.StartMatch();
            LatestSnapshot = CaptureSnapshot();
            Broadcast(new NetworkMessage { Type = NetworkMessageType.MatchStarted });
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!started)
            {
                return;
            }

            ServerTime += deltaTime;

            foreach (KeyValuePair<int, int> client in clientTeams)
            {
                PlayerAgent player;
                if (!clientPlayers.TryGetValue(client.Key, out player))
                {
                    continue;
                }

                ClientInputFrame input;
                double lastInputTime;
                bool hasFreshInput = pendingInputs.TryGetValue(client.Key, out input) &&
                                     lastInputTimes.TryGetValue(client.Key, out lastInputTime) &&
                                     ServerTime - lastInputTime <= InputTimeoutSeconds;

                if (!hasFreshInput)
                {
                    engine.ApplyNetworkMovement(player, Vector3.zero, false, deltaTime);
                    continue;
                }

                engine.ApplyNetworkMovement(player, input.Movement, input.Sprint, deltaTime);
                if (input.Action != NetworkAction.None)
                {
                    engine.ApplyNetworkAction(player, input.Action);
                    input.Action = NetworkAction.None;
                    pendingInputs[client.Key] = input;
                }
            }

            engine.TickSimulation(deltaTime);
            Frame++;

            if (ServerTime - lastSnapshotTime >= snapshotInterval)
            {
                LatestSnapshot = CaptureSnapshot();
                Broadcast(new NetworkMessage
                {
                    Type = NetworkMessageType.Snapshot,
                    Payload = NetworkSerializer.Serialize(LatestSnapshot)
                });
                lastSnapshotTime = ServerTime;
            }
        }

        public void HandleMessage(NetworkMessage message)
        {
            if (message.Type != NetworkMessageType.Input || !clientTeams.ContainsKey(message.SenderId))
            {
                return;
            }

            ClientInputFrame input;
            if (!NetworkSerializer.TryDeserialize(message.Payload, out input))
            {
                return;
            }

            int lastFrame;
            if (input.Frame > 0 && lastInputFrames.TryGetValue(message.SenderId, out lastFrame) && input.Frame < lastFrame)
            {
                return;
            }

            lastInputFrames[message.SenderId] = input.Frame;
            lastInputTimes[message.SenderId] = ServerTime;
            pendingInputs[message.SenderId] = input;
        }

        public MatchSnapshot CaptureSnapshot()
        {
            NetworkPlayerSnapshot[] playerStates = new NetworkPlayerSnapshot[engine.Players.Count];
            for (int i = 0; i < playerStates.Length; i++)
            {
                PlayerAgent agent = engine.Players[i];
                playerStates[i] = new NetworkPlayerSnapshot
                {
                    PlayerIndex = i,
                    Position = agent.Position,
                    Rotation = agent.transform.rotation,
                    Speed = agent.Speed,
                    Active = agent.IsActive,
                    HasBall = agent.HasBall
                };
            }

            return new MatchSnapshot
            {
                Frame = Frame,
                ServerTime = ServerTime,
                HomeScore = engine.Score[0],
                AwayScore = engine.Score[1],
                MatchMinutes = engine.Clock != null ? engine.Clock.MatchMinutes : 0f,
                Half = engine.Clock != null ? engine.Clock.Half : 1,
                Phase = (int)engine.Phase,
                Ball = new NetworkBallSnapshot
                {
                    Position = ball != null ? ball.Position : Vector3.zero,
                    Velocity = ball != null ? ball.Velocity : Vector3.zero,
                    Spin = ball != null ? ball.Spin : Vector3.zero,
                    Held = ball != null && ball.IsHeld
                },
                Players = playerStates,
                ShotCharge = engine.ShotCharge01
            };
        }

        public void Stop()
        {
            if (!started)
            {
                return;
            }

            started = false;
            Broadcast(new NetworkMessage { Type = NetworkMessageType.MatchEnded });
        }

        private PlayerAgent FindUnassignedPlayer(int teamIndex)
        {
            TeamState team = engine.GetTeam(teamIndex);
            if (team == null)
            {
                return null;
            }

            HashSet<PlayerAgent> assigned = new HashSet<PlayerAgent>(clientPlayers.Values);
            for (int playerIndex = team.Players.Count - 1; playerIndex >= 0; playerIndex--)
            {
                PlayerAgent candidate = team.Players[playerIndex];
                if (candidate != null && candidate.IsActive && !candidate.IsGoalkeeper && !assigned.Contains(candidate))
                {
                    return candidate;
                }
            }

            for (int playerIndex = 0; playerIndex < team.Players.Count; playerIndex++)
            {
                PlayerAgent candidate = team.Players[playerIndex];
                if (candidate != null && candidate.IsActive && !assigned.Contains(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void ValidateTeam(int teamIndex)
        {
            if (teamIndex < 0 || teamIndex > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(teamIndex));
            }
        }

        private void Broadcast(NetworkMessage message)
        {
            message.RoomId = roomId;
            message.Timestamp = ServerTime;
            transport.Send(message);
        }
    }
}
