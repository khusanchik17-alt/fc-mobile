using System;
using UF.Match;
using UF.Simulation;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Owns the real TCP transport, lobby session and authoritative match session for one player.
    /// The host runs the lobby server and the authoritative match server; clients only send input
    /// and apply snapshots. The coordinator never fabricates a connection: if the TCP connect or
    /// server start fails it reports an offline status.
    /// </summary>
    public sealed class OnlineMatchCoordinator
    {
        public enum OnlineRole
        {
            None,
            Host,
            Client
        }

        private const int MaxReconnectAttempts = 5;
        private const float ReconnectDelaySeconds = 2f;

        private TcpNetworkTransport transport;
        private NetworkLobbyServer lobbyServer;
        private NetworkLobbyClient lobbyClient;
        private NetworkMatchServer matchServer;
        private NetworkMatchClient matchClient;
        private MatchEngine clientEngine;
        private RoomState? hostRoomState;

        private string address;
        private int port;
        private string playerName;
        private string pendingRoomId;
        private bool joined;
        private bool resumePending;
        private bool matchStarted;
        private bool reconnecting;
        private bool shuttingDown;
        private int reconnectAttempts;
        private float reconnectTimer;
        private int localFrame;
        private double lastSnapshotTime = -1d;

        public OnlineRole Role { get; private set; }
        public bool IsHost => Role == OnlineRole.Host;
        public bool IsConnected => transport != null && transport.State == NetworkConnectionState.Connected;
        public NetworkConnectionState State => transport != null ? transport.State : NetworkConnectionState.Offline;
        public int PingMs => transport != null ? transport.PingMs : -1;
        public int Port => transport != null ? transport.Port : -1;
        public int ClientId => transport != null ? transport.ClientId : 0;
        public bool JoinedRoom => joined;
        public string LastLobbyError => lobbyClient != null ? lobbyClient.LastError : null;
        public bool HasStarted => matchStarted;
        public RoomState? RoomState => IsHost ? hostRoomState : lobbyClient != null ? lobbyClient.RoomState : null;
        public RoomPlayer[] Players => RoomState.HasValue && RoomState.Value.Players != null
            ? RoomState.Value.Players
            : new RoomPlayer[0];

        public bool IsReady
        {
            get
            {
                RoomPlayer[] players = Players;
                int localId = LocalClientId;
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i].ClientId == localId)
                    {
                        return players[i].Ready;
                    }
                }

                return false;
            }
        }

        public bool CanStartMatch
        {
            get
            {
                if (!IsHost || !RoomState.HasValue || RoomState.Value.Room.Started)
                {
                    return false;
                }

                RoomPlayer[] players = RoomState.Value.Players;
                if (players.Length < 2)
                {
                    return false;
                }

                for (int i = 0; i < players.Length; i++)
                {
                    if (!players[i].Ready)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public event Action<string> StatusChanged;
        public event Action<RoomState> RoomStateChanged;
        public event Action<RoomState> MatchStarted;
        public event Action<NetworkConnectionState> ConnectionChanged;
        public event Action<MatchSnapshot> SnapshotReceived;

        private int LocalClientId => IsHost ? 1 : transport != null ? transport.ClientId : 0;

        public bool StartHost(int listenPort, string name, int maxPlayers = 2)
        {
            Shutdown();
            shuttingDown = false;
            playerName = string.IsNullOrEmpty(name) ? "HOST" : name;
            transport = new TcpNetworkTransport(2);
            transport.StateChanged += HandleTransportStateChanged;
            if (!transport.StartServer(listenPort))
            {
                Shutdown();
                return false;
            }

            lobbyServer = new NetworkLobbyServer(transport);
            lobbyServer.RoomStateChanged += HandleHostRoomState;
            lobbyServer.MatchStarted += HandleHostMatchStarted;
            lobbyServer.LobbyError += delegate(int clientId, string message)
            {
                RaiseStatus("LOBBY: " + message);
            };
            hostRoomState = lobbyServer.CreateRoomForHost(playerName, maxPlayers, 1);
            Role = OnlineRole.Host;
            joined = true;
            RaiseStatus("HOSTING ROOM " + hostRoomState.Value.Room.RoomId);
            RoomStateChanged?.Invoke(hostRoomState.Value);
            return true;
        }

        public bool Join(string serverAddress, int serverPort, string name, string roomId)
        {
            Shutdown();
            shuttingDown = false;
            address = serverAddress;
            port = serverPort;
            playerName = string.IsNullOrEmpty(name) ? "PLAYER" : name;
            pendingRoomId = roomId;
            transport = new TcpNetworkTransport();
            transport.StateChanged += HandleTransportStateChanged;
            lobbyClient = new NetworkLobbyClient(playerName, transport);
            lobbyClient.RoomStateChanged += delegate(RoomState state)
            {
                RoomStateChanged?.Invoke(state);
            };
            lobbyClient.MatchStarted += delegate(RoomState state)
            {
                matchStarted = true;
                MatchStarted?.Invoke(state);
            };
            lobbyClient.ErrorReceived += delegate(string message)
            {
                RaiseStatus("LOBBY: " + message);
            };
            Role = OnlineRole.Client;
            joined = false;
            resumePending = false;
            matchStarted = false;
            lastSnapshotTime = -1d;
            if (!transport.Connect(address, port, "uf-session"))
            {
                Shutdown();
                return false;
            }

            RaiseStatus("CONNECTING " + address + ":" + port);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (transport == null)
            {
                return;
            }

            transport.Tick(deltaTime);

            if (Role == OnlineRole.Host)
            {
                if (matchServer != null)
                {
                    matchServer.Tick(deltaTime);
                }

                return;
            }

            if (Role != OnlineRole.Client)
            {
                return;
            }

            if (!joined && transport.State == NetworkConnectionState.Connected && transport.ClientId > 0 &&
                !string.IsNullOrEmpty(pendingRoomId))
            {
                if (resumePending)
                {
                    lobbyClient.ReconnectRoom(pendingRoomId);
                    resumePending = false;
                }
                else
                {
                    lobbyClient.JoinRoom(pendingRoomId);
                }

                joined = true;
            }

            if (matchClient != null && clientEngine != null)
            {
                MatchSnapshot snapshot;
                if (matchClient.TryGetLatestSnapshot(out snapshot) && snapshot.ServerTime != lastSnapshotTime)
                {
                    lastSnapshotTime = snapshot.ServerTime;
                    clientEngine.ApplyNetworkSnapshot(snapshot);
                    SnapshotReceived?.Invoke(snapshot);
                }
            }

            HandleReconnect(deltaTime);
        }

        public void SetReady(bool ready)
        {
            if (Role == OnlineRole.Host)
            {
                lobbyServer?.SetReadyForHost(1, ready);
                return;
            }

            lobbyClient?.SetReady(ready);
        }

        public void JoinRoom(string roomId)
        {
            if (Role != OnlineRole.Client || lobbyClient == null)
            {
                return;
            }

            pendingRoomId = roomId;
            if (IsConnected && transport.ClientId > 0)
            {
                lobbyClient.JoinRoom(roomId);
                joined = true;
            }
        }

        public void StartMatch()
        {
            if (!IsHost || lobbyServer == null)
            {
                return;
            }

            if (!lobbyServer.StartMatchForHost(1))
            {
                RaiseStatus("START REFUSED: PLAYERS NOT READY");
            }
        }

        public bool AttachMatchServer(MatchEngine engine, Ball ball)
        {
            if (!IsHost || !hostRoomState.HasValue || transport == null)
            {
                return false;
            }

            matchServer = new NetworkMatchServer(engine, ball, transport, hostRoomState.Value.Room.RoomId, 20);
            RoomPlayer[] players = hostRoomState.Value.Players;
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i].ClientId != 1)
                {
                    matchServer.RegisterClient(players[i].ClientId, players[i].TeamIndex);
                }
            }

            matchServer.Start();
            matchStarted = true;
            return true;
        }

        public bool AttachMatchClient(MatchEngine engine)
        {
            if (Role != OnlineRole.Client || transport == null || transport.ClientId <= 0)
            {
                return false;
            }

            clientEngine = engine;
            matchClient = new NetworkMatchClient(transport.ClientId, transport);
            return true;
        }

        public void SendInput(Vector3 movement, bool sprint, NetworkAction action)
        {
            if (Role != OnlineRole.Client || matchClient == null || !IsConnected)
            {
                return;
            }

            matchClient.SendInput(new ClientInputFrame
            {
                Frame = ++localFrame,
                Movement = movement,
                Sprint = sprint,
                Action = action
            });
        }

        public void SimulateDisconnect()
        {
            if (transport != null)
            {
                transport.SimulateDisconnect();
            }
        }

        public void Leave()
        {
            if (Role == OnlineRole.Client && lobbyClient != null)
            {
                lobbyClient.LeaveRoom();
            }

            Shutdown();
        }

        public void Shutdown()
        {
            shuttingDown = true;
            if (transport != null)
            {
                transport.StateChanged -= HandleTransportStateChanged;
                transport.Dispose();
            }

            transport = null;
            lobbyServer = null;
            lobbyClient = null;
            matchServer = null;
            matchClient = null;
            clientEngine = null;
            hostRoomState = null;
            Role = OnlineRole.None;
            joined = false;
            resumePending = false;
            matchStarted = false;
            reconnecting = false;
            reconnectAttempts = 0;
            reconnectTimer = 0f;
            lastSnapshotTime = -1d;
        }

        private void HandleHostRoomState(RoomState state)
        {
            hostRoomState = state;
            RoomStateChanged?.Invoke(state);
        }

        private void HandleHostMatchStarted(RoomState state)
        {
            hostRoomState = state;
            matchStarted = true;
            MatchStarted?.Invoke(state);
        }

        private void HandleTransportStateChanged(NetworkConnectionState state)
        {
            ConnectionChanged?.Invoke(state);
            if (shuttingDown || Role != OnlineRole.Client)
            {
                return;
            }

            if (state == NetworkConnectionState.Connected)
            {
                reconnecting = false;
                reconnectAttempts = 0;
                joined = false;
                lastSnapshotTime = -1d;
                RaiseStatus("CONNECTED TO " + address + ":" + port);
                return;
            }

            if (state == NetworkConnectionState.Disconnected && !string.IsNullOrEmpty(pendingRoomId))
            {
                reconnecting = true;
                resumePending = true;
                reconnectAttempts = 0;
                reconnectTimer = ReconnectDelaySeconds;
                RaiseStatus("CONNECTION LOST - RECONNECTING");
            }
        }

        private void HandleReconnect(float deltaTime)
        {
            if (!reconnecting)
            {
                return;
            }

            if (transport.State == NetworkConnectionState.Connected)
            {
                reconnecting = false;
                return;
            }

            reconnectTimer -= deltaTime;
            if (reconnectTimer > 0f)
            {
                return;
            }

            if (reconnectAttempts >= MaxReconnectAttempts)
            {
                reconnecting = false;
                RaiseStatus("CONNECTION LOST");
                return;
            }

            reconnectAttempts++;
            reconnectTimer = ReconnectDelaySeconds;
            RaiseStatus("RECONNECTING " + reconnectAttempts + "/" + MaxReconnectAttempts);
            transport.Connect(address, port, "uf-session");
        }

        private void RaiseStatus(string status)
        {
            StatusChanged?.Invoke(status);
        }
    }
}
