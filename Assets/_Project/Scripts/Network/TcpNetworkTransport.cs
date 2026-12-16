using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Real stream transport built on TCP. The same class runs as the authoritative host (server)
    /// or as a remote client. Every message is length-framed so TCP preserves packet boundaries,
    /// and all socket callbacks marshal their results back through <see cref="Tick"/> so Unity APIs
    /// are only touched from the main thread.
    /// </summary>
    public sealed class TcpNetworkTransport : INetworkTransport, IDisposable
    {
        private const int FrameHeaderSize = 4;
        private const int MaxFrameSize = FrameHeaderSize + NetworkSerializer.MaxMessageSize;
        private const double PingIntervalSeconds = 1d;

        private readonly object gate = new object();
        private readonly Queue<NetworkMessage> incoming = new Queue<NetworkMessage>();
        private readonly Queue<int> disconnectedClients = new Queue<int>();
        private readonly Dictionary<int, Connection> connections = new Dictionary<int, Connection>();
        private readonly int firstClientId;

        private TcpListener listener;
        private TcpClient client;
        private Connection clientConnection;
        private Connection[] clientSnapshot = new Connection[0];

        private bool acceptPending;
        private bool disposed;
        private int nextClientId;
        private double serverTime;
        private double lastClientPingSent = -1d;
        private int pingMs = -1;
        private bool hasPendingState;
        private NetworkConnectionState pendingState;
        private bool hasPendingClientId;
        private int pendingClientId;

        public bool IsServer { get; private set; }
        public int ClientId { get; private set; }
        public NetworkConnectionState State { get; private set; } = NetworkConnectionState.Offline;
        public double ServerTime => serverTime;
        public int PingMs => pingMs;
        public int Port { get; private set; } = -1;

        public event Action<NetworkMessage> MessageReceived;
        public event Action<NetworkConnectionState> StateChanged;
        public event Action<int> ClientIdAssigned;
        public event Action<int> ClientDisconnected;

        public TcpNetworkTransport(int firstClientId = 1)
        {
            this.firstClientId = Math.Max(1, firstClientId);
            nextClientId = this.firstClientId;
        }

        public bool StartServer(int port)
        {
            if (disposed)
            {
                return false;
            }

            try
            {
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start();
                lock (gate)
                {
                    disconnectedClients.Clear();
                }
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
                IsServer = true;
                State = NetworkConnectionState.Connected;
                StateChanged?.Invoke(State);
                BeginAccept();
                return true;
            }
            catch (SocketException)
            {
                listener = null;
                State = NetworkConnectionState.Offline;
                StateChanged?.Invoke(State);
                return false;
            }
        }

        public bool Connect(string address, int port, string sessionToken)
        {
            if (disposed || string.IsNullOrEmpty(address))
            {
                return false;
            }

            lock (gate)
            {
                DisconnectClientLocked();
                client = new TcpClient();
                State = NetworkConnectionState.Connecting;
            }

            StateChanged?.Invoke(NetworkConnectionState.Connecting);
            try
            {
                client.BeginConnect(address, port, OnConnected, client);
                return true;
            }
            catch (SocketException)
            {
                lock(gate)
                {
                    State = NetworkConnectionState.Offline;
                }

                StateChanged?.Invoke(NetworkConnectionState.Offline);
                return false;
            }
        }

        public void Disconnect()
        {
            lock (gate)
            {
                DisconnectClientLocked();
                if (IsServer)
                {
                    CloseConnectionsLocked();
                    if (listener != null)
                    {
                        listener.Stop();
                        listener = null;
                    }
                }

                IsServer = false;
                Port = -1;
                State = NetworkConnectionState.Disconnected;
                hasPendingState = false;
                hasPendingClientId = false;
                disconnectedClients.Clear();
            }

            StateChanged?.Invoke(NetworkConnectionState.Disconnected);
        }

        public bool Send(NetworkMessage message)
        {
            if (State != NetworkConnectionState.Connected)
            {
                return false;
            }

            if (!IsServer)
            {
                lock (gate)
                {
                    return SendMessageLocked(clientConnection, message);
                }
            }

            Connection[] targets;
            lock (gate)
            {
                targets = new Connection[connections.Count];
                connections.Values.CopyTo(targets, 0);
            }

            bool sent = false;
            for (int i = 0; i < targets.Length; i++)
            {
                lock (gate)
                {
                    sent |= SendMessageLocked(targets[i], message);
                }
            }

            return sent;
        }

        public bool SendTo(int clientId, NetworkMessage message)
        {
            if (State != NetworkConnectionState.Connected)
            {
                return false;
            }

            if (!IsServer)
            {
                if (clientId != 0)
                {
                    return false;
                }

                lock (gate)
                {
                    return SendMessageLocked(clientConnection, message);
                }
            }

            lock (gate)
            {
                Connection target;
                return connections.TryGetValue(clientId, out target) && SendMessageLocked(target, message);
            }
        }

        public void Tick(float deltaTime)
        {
            NetworkMessage[] messages;
            int[] disconnected;
            NetworkConnectionState? stateEvent = null;
            int? clientIdEvent = null;

            lock (gate)
            {
                serverTime += Math.Max(0f, deltaTime);

                if (hasPendingState)
                {
                    hasPendingState = false;
                    State = pendingState;
                    stateEvent = State;
                }

                if (hasPendingClientId)
                {
                    hasPendingClientId = false;
                    clientIdEvent = pendingClientId;
                }

                messages = incoming.Count == 0 ? new NetworkMessage[0] : incoming.ToArray();
                incoming.Clear();
                disconnected = disconnectedClients.Count == 0 ? new int[0] : disconnectedClients.ToArray();
                disconnectedClients.Clear();

                if (State == NetworkConnectionState.Connected)
                {
                    SendPingsLocked();
                }
            }

            if (stateEvent.HasValue)
            {
                StateChanged?.Invoke(stateEvent.Value);
            }

            if (clientIdEvent.HasValue)
            {
                ClientIdAssigned?.Invoke(clientIdEvent.Value);
            }

            for (int i = 0; i < messages.Length; i++)
            {
                MessageReceived?.Invoke(messages[i]);
            }

            for (int i = 0; i < disconnected.Length; i++)
            {
                ClientDisconnected?.Invoke(disconnected[i]);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            Disconnect();
        }

        public void SimulateDisconnect()
        {
            lock (gate)
            {
                if (clientConnection != null)
                {
                    DropConnection(clientConnection);
                }
            }
        }

        private void BeginAccept()
        {
            if (listener == null || acceptPending)
            {
                return;
            }

            acceptPending = true;
            try
            {
                listener.BeginAcceptTcpClient(OnAccepted, null);
            }
            catch (SocketException)
            {
                acceptPending = false;
            }
            catch (ObjectDisposedException)
            {
                acceptPending = false;
            }
        }

        private void OnAccepted(IAsyncResult result)
        {
            TcpListener current = listener;
            if (current == null)
            {
                return;
            }

            TcpClient accepted;
            try
            {
                accepted = current.EndAcceptTcpClient(result);
            }
            catch (SocketException)
            {
                lock (gate)
                {
                    acceptPending = false;
                    BeginAccept();
                }

                return;
            }
            catch (ObjectDisposedException)
            {
                lock (gate)
                {
                    acceptPending = false;
                }

                return;
            }
            catch (InvalidOperationException)
            {
                lock (gate)
                {
                    acceptPending = false;
                }

                return;
            }

            lock (gate)
            {
                acceptPending = false;
                if (disposed || listener == null)
                {
                    accepted.Close();
                    return;
                }

                int clientId = nextClientId++;
                Connection connection = new Connection
                {
                    ClientId = clientId,
                    Client = accepted,
                    Stream = accepted.GetStream(),
                    Buffer = new byte[MaxFrameSize]
                };
                connections[clientId] = connection;

                SendMessageLocked(connection, new NetworkMessage
                {
                    Type = NetworkMessageType.Hello,
                    SenderId = 0,
                    TargetId = clientId,
                    Timestamp = serverTime
                });
                BeginRead(connection);
                BeginAccept();
            }
        }

        private void OnConnected(IAsyncResult result)
        {
            try
            {
                client.EndConnect(result);
                Connection connection = new Connection
                {
                    ClientId = 0,
                    Client = client,
                    Stream = client.GetStream(),
                    Buffer = new byte[MaxFrameSize]
                };

                lock (gate)
                {
                    clientConnection = connection;
                    QueueStateLocked(NetworkConnectionState.Connected);
                    BeginRead(connection);
                }
            }
            catch (SocketException)
            {
                QueueStateLockedSafe(NetworkConnectionState.Offline);
            }
            catch (ObjectDisposedException)
            {
                QueueStateLockedSafe(NetworkConnectionState.Offline);
            }
        }

        private void BeginRead(Connection connection)
        {
            if (connection == null || connection.Reading || connection.Stream == null)
            {
                return;
            }

            if (connection.Count == connection.Buffer.Length)
            {
                Compact(connection);
                if (connection.Count == connection.Buffer.Length)
                {
                    DropConnection(connection);
                    return;
                }
            }

            connection.Reading = true;
            try
            {
                connection.Stream.BeginRead(
                    connection.Buffer,
                    connection.Count,
                    connection.Buffer.Length - connection.Count,
                    OnRead,
                    connection);
            }
            catch (IOException)
            {
                connection.Reading = false;
                DropConnection(connection);
            }
            catch (ObjectDisposedException)
            {
                connection.Reading = false;
                DropConnection(connection);
            }
        }

        private void OnRead(IAsyncResult result)
        {
            Connection connection = (Connection)result.AsyncState;
            int read;
            try
            {
                read = connection.Stream.EndRead(result);
            }
            catch (IOException)
            {
                read = -1;
            }
            catch (ObjectDisposedException)
            {
                read = -1;
            }

            lock (gate)
            {
                connection.Reading = false;
                if (read <= 0)
                {
                    DropConnection(connection);
                    return;
                }

                connection.Count += read;
                if (!ProcessBuffer(connection))
                {
                    DropConnection(connection);
                    return;
                }

                if (IsConnectionLive(connection))
                {
                    BeginRead(connection);
                }
            }
        }

        private bool ProcessBuffer(Connection connection)
        {
            while (connection.Count - connection.Offset >= FrameHeaderSize)
            {
                int length = ReadInt32(connection.Buffer, connection.Offset);
                if (length < 0 || length > NetworkSerializer.MaxMessageSize)
                {
                    return false;
                }

                if (connection.Count - connection.Offset < FrameHeaderSize + length)
                {
                    break;
                }

                byte[] frame = new byte[FrameHeaderSize + length];
                Buffer.BlockCopy(connection.Buffer, connection.Offset, frame, 0, frame.Length);
                connection.Offset += frame.Length;

                NetworkMessage message;
                if (!NetworkSerializer.TryDeserializeMessage(frame, out message))
                {
                    return false;
                }

                if (IsServer)
                {
                    message.SenderId = connection.ClientId;
                }
                else if (message.Type == NetworkMessageType.Hello && message.TargetId > 0)
                {
                    ClientId = message.TargetId;
                    hasPendingClientId = true;
                    pendingClientId = message.TargetId;
                }

                if (message.Type == NetworkMessageType.Ping)
                {
                    SendMessageLocked(connection, new NetworkMessage
                    {
                        Type = NetworkMessageType.Pong,
                        SenderId = IsServer ? 0 : ClientId,
                        TargetId = IsServer ? connection.ClientId : 0,
                        Payload = message.Payload,
                        Timestamp = serverTime
                    });
                }
                else if (message.Type == NetworkMessageType.Pong)
                {
                    UpdatePing(connection, message);
                }
                else
                {
                    incoming.Enqueue(message);
                }
            }

            Compact(connection);
            return true;
        }

        private void UpdatePing(Connection connection, NetworkMessage message)
        {
            if (message.Payload == null || message.Payload.Length < 8)
            {
                return;
            }

            double sentAt = BitConverter.ToDouble(message.Payload, 0);
            int measured = (int)Math.Round((serverTime - sentAt) * 1000d);
            measured = Mathf.Max(0, measured);
            if (IsServer)
            {
                connection.PingMs = measured;
            }
            else
            {
                pingMs = measured;
            }
        }

        private void SendPingsLocked()
        {
            if (!IsServer)
            {
                if (clientConnection != null && serverTime - lastClientPingSent >= PingIntervalSeconds)
                {
                    lastClientPingSent = serverTime;
                    SendMessageLocked(clientConnection, new NetworkMessage
                    {
                        Type = NetworkMessageType.Ping,
                        SenderId = ClientId,
                        Payload = BitConverter.GetBytes(serverTime),
                        Timestamp = serverTime
                    });
                }

                return;
            }

            foreach (Connection connection in connections.Values)
            {
                if (serverTime - connection.LastPingSent >= PingIntervalSeconds)
                {
                    connection.LastPingSent = serverTime;
                    SendMessageLocked(connection, new NetworkMessage
                    {
                        Type = NetworkMessageType.Ping,
                        SenderId = 0,
                        TargetId = connection.ClientId,
                        Payload = BitConverter.GetBytes(serverTime),
                        Timestamp = serverTime
                    });
                }
            }
        }

        private bool SendMessageLocked(Connection connection, NetworkMessage message)
        {
            if (connection == null || connection.Stream == null)
            {
                return false;
            }

            try
            {
                byte[] frame = NetworkSerializer.SerializeMessage(message);
                connection.Stream.Write(frame, 0, frame.Length);
                return true;
            }
            catch (IOException)
            {
                DropConnection(connection);
                return false;
            }
            catch (ObjectDisposedException)
            {
                DropConnection(connection);
                return false;
            }
        }

        private void Compact(Connection connection)
        {
            if (connection.Offset <= 0)
            {
                return;
            }

            int remaining = connection.Count - connection.Offset;
            if (remaining > 0)
            {
                Buffer.BlockCopy(connection.Buffer, connection.Offset, connection.Buffer, 0, remaining);
            }

            connection.Offset = 0;
            connection.Count = remaining;
        }

        private bool IsConnectionLive(Connection connection)
        {
            if (IsServer)
            {
                Connection live;
                return connections.TryGetValue(connection.ClientId, out live) && live == connection;
            }

            return connection == clientConnection;
        }

        private void DropConnection(Connection connection)
        {
            if (connection == null)
            {
                return;
            }

            if (IsServer)
            {
                connections.Remove(connection.ClientId);
                disconnectedClients.Enqueue(connection.ClientId);
                connection.Close();
                return;
            }

            if (connection == clientConnection)
            {
                clientConnection = null;
                connection.Close();
                if (client != null)
                {
                    client.Close();
                    client = null;
                }

                QueueStateLocked(NetworkConnectionState.Disconnected);
            }
        }

        private void QueueStateLocked(NetworkConnectionState state)
        {
            pendingState = state;
            hasPendingState = true;
        }

        private void QueueStateLockedSafe(NetworkConnectionState state)
        {
            lock (gate)
            {
                QueueStateLocked(state);
            }
        }

        private void DisconnectClientLocked()
        {
            if (clientConnection != null)
            {
                clientConnection.Close();
                clientConnection = null;
            }

            if (client != null)
            {
                client.Close();
                client = null;
            }

            pingMs = -1;
            lastClientPingSent = -1d;
        }

        private void CloseConnectionsLocked()
        {
            foreach (Connection connection in connections.Values)
            {
                connection.Close();
            }

            connections.Clear();
        }

        private static int ReadInt32(byte[] buffer, int offset)
        {
            return buffer[offset] |
                   (buffer[offset + 1] << 8) |
                   (buffer[offset + 2] << 16) |
                   (buffer[offset + 3] << 24);
        }

        private sealed class Connection
        {
            public int ClientId;
            public TcpClient Client;
            public NetworkStream Stream;
            public byte[] Buffer;
            public int Offset;
            public int Count;
            public bool Reading;
            public int PingMs = -1;
            public double LastPingSent = -1d;

            public void Close()
            {
                try
                {
                    Stream?.Close();
                }
                catch (IOException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                try
                {
                    Client?.Close();
                }
                catch (SocketException)
                {
                }
            }
        }
    }
}
