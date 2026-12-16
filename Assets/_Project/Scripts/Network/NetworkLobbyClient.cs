using System;

namespace UF.Network
{
    /// <summary>
    /// Client-side lobby session. It sends room requests and exposes the authoritative room state
    /// returned by the server. Connection and reconnect policy remain owned by the transport owner.
    /// </summary>
    public sealed class NetworkLobbyClient
    {
        private readonly INetworkTransport transport;
        private readonly bool useTransportClientId;
        private readonly int requestedClientId;

        public int ClientId => useTransportClientId && transport.ClientId > 0 ? transport.ClientId : requestedClientId;
        public string PlayerName { get; }
        public RoomState? RoomState { get; private set; }
        public RoomInfo? Room => RoomState.HasValue ? RoomState.Value.Room : (RoomInfo?)null;
        public RoomPlayer[] Players => RoomState.HasValue && RoomState.Value.Players != null
            ? RoomState.Value.Players
            : new RoomPlayer[0];
        public bool IsHost => RoomState.HasValue && RoomState.Value.Room.HostClientId == ClientId;
        public bool IsReady
        {
            get
            {
                RoomPlayer[] players = Players;
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i].ClientId == ClientId)
                    {
                        return players[i].Ready;
                    }
                }

                return false;
            }
        }
        public string LastError { get; private set; }
        public NetworkConnectionState State => transport.State;
        public bool IsConnected => transport.State == NetworkConnectionState.Connected;
        public int PingMs => transport.PingMs;

        public event Action<RoomInfo> RoomCreated;
        public event Action<RoomInfo> RoomJoined;
        public event Action<string> ErrorReceived;
        public event Action<NetworkConnectionState> StateChanged;
        public event Action<RoomState> RoomStateChanged;
        public event Action<RoomState> MatchStarted;

        public NetworkLobbyClient(int clientId, string playerName, INetworkTransport networkTransport)
        {
            requestedClientId = clientId;
            PlayerName = string.IsNullOrEmpty(playerName) ? "PLAYER" : playerName;
            transport = networkTransport ?? throw new ArgumentNullException(nameof(networkTransport));
            transport.MessageReceived += HandleMessage;
            transport.StateChanged += delegate(NetworkConnectionState state) { StateChanged?.Invoke(state); };
        }

        public NetworkLobbyClient(string playerName, INetworkTransport networkTransport)
            : this(0, playerName, networkTransport)
        {
            useTransportClientId = true;
        }

        public bool Connect(string address, int port, string sessionToken)
        {
            RoomState = null;
            LastError = null;
            return transport.Connect(address, port, sessionToken);
        }

        public void CreateRoom(int maxPlayers = 2)
        {
            if (!IsConnected)
            {
                LastError = "NOT_CONNECTED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            LastError = null;
            Send(NetworkMessageType.CreateRoom, null, NetworkSerializer.SerializeLobbyRequest(PlayerName, maxPlayers));
        }

        public void JoinRoom(string roomId)
        {
            if (!IsConnected)
            {
                LastError = "NOT_CONNECTED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            if (string.IsNullOrEmpty(roomId))
            {
                LastError = "ROOM_CODE_REQUIRED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            LastError = null;
            Send(NetworkMessageType.JoinRoom, roomId, NetworkSerializer.SerializeString(PlayerName));
        }

        public void ReconnectRoom(string roomId)
        {
            if (!IsConnected)
            {
                LastError = "NOT_CONNECTED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            if (string.IsNullOrEmpty(roomId))
            {
                LastError = "ROOM_CODE_REQUIRED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            LastError = null;
            Send(NetworkMessageType.ReconnectRoom, roomId, NetworkSerializer.SerializeString(PlayerName));
        }

        public void SetReady(bool ready)
        {
            if (!IsConnected)
            {
                LastError = "NOT_CONNECTED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            LastError = null;
            Send(NetworkMessageType.SetReady, Room.HasValue ? Room.Value.RoomId : null,
                NetworkSerializer.SerializeBool(ready));
        }

        public void StartMatch()
        {
            if (!IsConnected)
            {
                LastError = "NOT_CONNECTED";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            if (!Room.HasValue)
            {
                LastError = "NOT_IN_ROOM";
                ErrorReceived?.Invoke(LastError);
                return;
            }

            LastError = null;
            Send(NetworkMessageType.StartMatch, Room.Value.RoomId, null);
        }

        public void LeaveRoom()
        {
            if (!IsConnected || !RoomState.HasValue)
            {
                return;
            }

            string roomId = Room.Value.RoomId;
            RoomState = null;
            Send(NetworkMessageType.LeaveRoom, roomId, null);
        }

        public void Tick(float deltaTime)
        {
            transport.Tick(deltaTime);
        }

        public void Disconnect()
        {
            transport.Disconnect();
        }

        private void Send(NetworkMessageType type, string roomId, byte[] payload)
        {
            transport.Send(new NetworkMessage
            {
                Type = type,
                SenderId = ClientId,
                RoomId = roomId,
                Payload = payload,
                Timestamp = transport.ServerTime
            });
        }

        private void HandleMessage(NetworkMessage message)
        {
            switch (message.Type)
            {
                case NetworkMessageType.RoomCreated:
                    RoomInfo created;
                    if (NetworkSerializer.TryDeserializeRoomInfo(message.Payload, out created))
                    {
                        RoomState = new RoomState
                        {
                            Room = created,
                            Players = new[]
                            {
                                new RoomPlayer
                                {
                                    ClientId = ClientId,
                                    PlayerName = PlayerName,
                                    TeamIndex = 0
                                }
                            }
                        };
                        LastError = null;
                        RoomCreated?.Invoke(created);
                    }
                    break;
                case NetworkMessageType.RoomJoined:
                    RoomInfo joined;
                    if (NetworkSerializer.TryDeserializeRoomInfo(message.Payload, out joined))
                    {
                        RoomState = new RoomState { Room = joined, Players = new RoomPlayer[0] };
                        LastError = null;
                        RoomJoined?.Invoke(joined);
                    }
                    break;
                case NetworkMessageType.RoomState:
                    RoomState state;
                    if (NetworkSerializer.TryDeserializeRoomState(message.Payload, out state))
                    {
                        RoomState = state;
                        LastError = null;
                        RoomStateChanged?.Invoke(state);
                    }
                    break;
                case NetworkMessageType.MatchStarted:
                    RoomState started;
                    if (NetworkSerializer.TryDeserializeRoomState(message.Payload, out started))
                    {
                        RoomState = started;
                        LastError = null;
                        MatchStarted?.Invoke(started);
                    }
                    break;
                case NetworkMessageType.LobbyError:
                    string error;
                    if (NetworkSerializer.TryDeserializeString(message.Payload, out error))
                    {
                        LastError = error;
                        ErrorReceived?.Invoke(error);
                    }
                    break;
            }
        }
    }
}
