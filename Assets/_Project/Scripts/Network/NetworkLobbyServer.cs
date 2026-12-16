using System;
using System.Collections.Generic;

namespace UF.Network
{
    /// <summary>
    /// Server-side lobby protocol. It translates transport messages into MatchmakingService room
    /// operations and replies only to the requesting client, so room creation and joining do not
    /// depend on any specific transport implementation.
    /// </summary>
    public sealed class NetworkLobbyServer
    {
        private readonly INetworkTransport transport;
        private readonly MatchmakingService matchmaking;
        private readonly Dictionary<int, string> clientNames = new Dictionary<int, string>();

        public IReadOnlyCollection<RoomInfo> Rooms => matchmaking.Rooms;
        public bool IsRunning => transport.State == NetworkConnectionState.Connected;

        public event Action<RoomInfo> RoomCreated;
        public event Action<RoomInfo> RoomJoined;
        public event Action<int, string> LobbyError;
        public event Action<RoomState> RoomStateChanged;
        public event Action<RoomState> MatchStarted;

        public NetworkLobbyServer(INetworkTransport networkTransport, MatchmakingService matchmakingService = null)
        {
            transport = networkTransport ?? throw new ArgumentNullException(nameof(networkTransport));
            matchmaking = matchmakingService ?? new MatchmakingService();
            transport.MessageReceived += HandleMessage;
            transport.ClientDisconnected += HandleClientDisconnected;
        }

        public bool Start(int port)
        {
            return transport.StartServer(port);
        }

        public void Tick(float deltaTime)
        {
            transport.Tick(deltaTime);
        }

        public RoomState CreateRoomForHost(string playerName, int maxPlayers, int hostClientId)
        {
            RoomInfo room = matchmaking.CreateRoom(playerName, maxPlayers, hostClientId);
            clientNames[hostClientId] = room.HostName;
            RoomState state;
            if (!matchmaking.TryGetRoomState(room.RoomId, out state))
            {
                state = new RoomState { Room = room, Players = new RoomPlayer[0] };
            }

            BroadcastRoomState(room.RoomId);
            RoomCreated?.Invoke(room);
            return state;
        }

        public bool SetReadyForHost(int hostClientId, bool ready)
        {
            if (!matchmaking.SetReady(hostClientId, ready))
            {
                return false;
            }

            RoomInfo room;
            if (matchmaking.TryGetRoom(hostClientId, out room))
            {
                BroadcastRoomState(room.RoomId);
            }

            return true;
        }

        public bool StartMatchForHost(int hostClientId)
        {
            return TryStartMatch(hostClientId, string.Empty);
        }

        public void HandleMessage(NetworkMessage message)
        {
            if (message.SenderId <= 0)
            {
                return;
            }

            switch (message.Type)
            {
                case NetworkMessageType.CreateRoom:
                    HandleCreateRoom(message);
                    break;
                case NetworkMessageType.JoinRoom:
                    HandleJoinRoom(message);
                    break;
                case NetworkMessageType.LeaveRoom:
                    HandleLeaveRoom(message);
                    break;
                case NetworkMessageType.SetReady:
                    HandleSetReady(message);
                    break;
                case NetworkMessageType.StartMatch:
                    HandleStartMatch(message);
                    break;
                case NetworkMessageType.ReconnectRoom:
                    HandleReconnectRoom(message);
                    break;
            }
        }

        private void HandleCreateRoom(NetworkMessage message)
        {
            if (matchmaking.IsClientInRoom(message.SenderId))
            {
                SendError(message.SenderId, "ALREADY_IN_ROOM");
                return;
            }

            string playerName;
            int maxPlayers;
            if (!NetworkSerializer.TryDeserializeLobbyRequest(message.Payload, out playerName, out maxPlayers))
            {
                SendError(message.SenderId, "INVALID_ROOM_REQUEST");
                return;
            }

            RoomInfo room = matchmaking.CreateRoom(playerName, maxPlayers, message.SenderId);
            clientNames[message.SenderId] = playerName;
            SendTo(message.SenderId, NetworkMessageType.RoomCreated, room.RoomId, NetworkSerializer.SerializeRoomInfo(room));
            BroadcastRoomState(room.RoomId);
            RoomCreated?.Invoke(room);
        }

        private void HandleJoinRoom(NetworkMessage message)
        {
            if (matchmaking.IsClientInRoom(message.SenderId))
            {
                SendError(message.SenderId, "ALREADY_IN_ROOM");
                return;
            }

            string playerName;
            if (!NetworkSerializer.TryDeserializeString(message.Payload, out playerName))
            {
                SendError(message.SenderId, "INVALID_JOIN_REQUEST");
                return;
            }

            RoomInfo room;
            if (!matchmaking.JoinRoom(message.RoomId, message.SenderId, playerName, out room))
            {
                SendError(message.SenderId, "ROOM_NOT_FOUND_OR_FULL");
                return;
            }

            clientNames[message.SenderId] = playerName;
            SendTo(message.SenderId, NetworkMessageType.RoomJoined, room.RoomId, NetworkSerializer.SerializeRoomInfo(room));
            BroadcastRoomState(room.RoomId);
            RoomJoined?.Invoke(room);
        }

        private void HandleLeaveRoom(NetworkMessage message)
        {
            RoomInfo room;
            bool hadRoom = matchmaking.TryGetRoom(message.SenderId, out room);
            matchmaking.LeaveRoom(message.SenderId);
            clientNames.Remove(message.SenderId);
            if (hadRoom && matchmaking.Rooms.Count > 0)
            {
                RoomState remaining;
                if (matchmaking.TryGetRoomState(room.RoomId, out remaining))
                {
                    BroadcastRoomState(room.RoomId);
                }
            }
        }

        private void HandleReconnectRoom(NetworkMessage message)
        {
            string playerName;
            if (!NetworkSerializer.TryDeserializeString(message.Payload, out playerName))
            {
                SendError(message.SenderId, "INVALID_RECONNECT_REQUEST");
                return;
            }

            RoomInfo room;
            if (!matchmaking.RejoinRoom(message.RoomId, message.SenderId, playerName, out room))
            {
                SendError(message.SenderId, "ROOM_NOT_FOUND_OR_FULL");
                return;
            }

            clientNames[message.SenderId] = playerName;
            SendTo(message.SenderId, NetworkMessageType.RoomJoined, room.RoomId, NetworkSerializer.SerializeRoomInfo(room));
            BroadcastRoomState(room.RoomId);
            RoomJoined?.Invoke(room);

            RoomState state;
            if (room.Started && matchmaking.TryGetRoomState(room.RoomId, out state))
            {
                SendTo(message.SenderId, NetworkMessageType.MatchStarted, room.RoomId,
                    NetworkSerializer.SerializeRoomState(state));
            }
        }

        private void HandleClientDisconnected(int clientId)
        {
            RoomState state;
            bool hadRoom = matchmaking.TryGetRoomState(clientId, out state);
            if (hadRoom)
            {
                for (int i = 0; i < state.Players.Length; i++)
                {
                    if (state.Players[i].ClientId != clientId)
                    {
                        SendError(state.Players[i].ClientId, "PLAYER_DISCONNECTED");
                    }
                }
            }

            matchmaking.LeaveRoom(clientId);
            clientNames.Remove(clientId);
            if (hadRoom && matchmaking.Rooms.Count > 0)
            {
                RoomState remaining;
                if (matchmaking.TryGetRoomState(state.Room.RoomId, out remaining))
                {
                    BroadcastRoomState(state.Room.RoomId);
                }
            }
        }

        private void HandleSetReady(NetworkMessage message)
        {
            bool ready;
            if (!NetworkSerializer.TryDeserializeBool(message.Payload, out ready))
            {
                SendError(message.SenderId, "INVALID_READY_REQUEST");
                return;
            }

            if (!matchmaking.SetReady(message.SenderId, ready))
            {
                SendError(message.SenderId, "NOT_IN_ROOM");
                return;
            }

            RoomInfo room;
            if (matchmaking.TryGetRoom(message.SenderId, out room))
            {
                BroadcastRoomState(room.RoomId);
            }
        }

        private void HandleStartMatch(NetworkMessage message)
        {
            if (!TryStartMatch(message.SenderId, message.RoomId))
            {
                return;
            }
        }

        private bool TryStartMatch(int clientId, string requestedRoomId)
        {
            RoomInfo room;
            if (!matchmaking.TryGetRoom(clientId, out room) ||
                (!string.IsNullOrEmpty(requestedRoomId) && room.RoomId != requestedRoomId))
            {
                SendError(clientId, "NOT_IN_ROOM");
                return false;
            }

            if (room.HostClientId != clientId)
            {
                SendError(clientId, "NOT_ROOM_HOST");
                return false;
            }

            RoomState state;
            if (!matchmaking.TryGetRoomState(room.RoomId, out state) || state.Players.Length < 2)
            {
                SendError(clientId, "NOT_ENOUGH_PLAYERS");
                return false;
            }

            for (int i = 0; i < state.Players.Length; i++)
            {
                if (!state.Players[i].Ready)
                {
                    SendError(clientId, "PLAYERS_NOT_READY");
                    return false;
                }
            }

            matchmaking.MarkStarted(room.RoomId);
            matchmaking.TryGetRoomState(room.RoomId, out state);
            BroadcastRoomState(room.RoomId);
            byte[] payload = NetworkSerializer.SerializeRoomState(state);
            for (int i = 0; i < state.Players.Length; i++)
            {
                SendTo(state.Players[i].ClientId, NetworkMessageType.MatchStarted, room.RoomId, payload);
            }

            MatchStarted?.Invoke(state);
            return true;
        }

        private void SendError(int clientId, string message)
        {
            SendTo(clientId, NetworkMessageType.LobbyError, null, NetworkSerializer.SerializeString(message));
            LobbyError?.Invoke(clientId, message);
        }

        private void BroadcastRoomState(string roomId)
        {
            RoomState state;
            if (!matchmaking.TryGetRoomState(roomId, out state))
            {
                return;
            }

            byte[] payload = NetworkSerializer.SerializeRoomState(state);
            for (int i = 0; i < state.Players.Length; i++)
            {
                SendTo(state.Players[i].ClientId, NetworkMessageType.RoomState, roomId, payload);
            }

            RoomStateChanged?.Invoke(state);
        }

        private void SendTo(int clientId, NetworkMessageType type, string roomId, byte[] payload)
        {
            transport.SendTo(clientId, new NetworkMessage
            {
                Type = type,
                SenderId = 0,
                TargetId = clientId,
                RoomId = roomId,
                Payload = payload,
                Timestamp = transport.ServerTime
            });
        }
    }
}
