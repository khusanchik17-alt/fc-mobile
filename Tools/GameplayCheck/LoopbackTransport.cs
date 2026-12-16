using System;
using System.Collections.Generic;
using UF.Network;

namespace UF.Tools
{
    /// <summary>
    /// In-memory transport used only by the headless network checks. It is not referenced by the
    /// game and never simulates a public online service.
    /// </summary>
    internal sealed class LoopbackHub
    {
        private readonly List<LoopbackTransport> clients = new List<LoopbackTransport>();

        public LoopbackTransport Server { get; }

        public LoopbackHub()
        {
            Server = new LoopbackTransport(this, true, 0);
        }

        public double Time { get; private set; }

        public LoopbackTransport CreateClient(int clientId)
        {
            LoopbackTransport client = new LoopbackTransport(this, false, clientId);
            clients.Add(client);
            return client;
        }

        public void Tick(float deltaTime)
        {
            Time += deltaTime;
            Server.Tick(deltaTime);
            for (int i = 0; i < clients.Count; i++)
            {
                clients[i].Tick(deltaTime);
            }
        }

        public void SendToServer(NetworkMessage message)
        {
            Server.Receive(Clone(message));
        }

        public bool SendToClient(int clientId, NetworkMessage message)
        {
            for (int i = 0; i < clients.Count; i++)
            {
                if (clients[i].ClientId == clientId)
                {
                    clients[i].Receive(Clone(message));
                    return true;
                }
            }

            return false;
        }

        public void Broadcast(NetworkMessage message)
        {
            NetworkMessage copy = Clone(message);
            for (int i = 0; i < clients.Count; i++)
            {
                clients[i].Receive(Clone(copy));
            }
        }

        private static NetworkMessage Clone(NetworkMessage message)
        {
            if (message.Payload != null)
            {
                byte[] payload = new byte[message.Payload.Length];
                Array.Copy(message.Payload, payload, payload.Length);
                message.Payload = payload;
            }

            return message;
        }
    }

    internal sealed class LoopbackTransport : INetworkTransport
    {
        private readonly LoopbackHub hub;
        private readonly bool server;

        public LoopbackTransport(LoopbackHub loopbackHub, bool isServer, int clientId)
        {
            hub = loopbackHub;
            server = isServer;
            ClientId = clientId;
        }

        public bool IsServer => server;
        public int ClientId { get; }
        public NetworkConnectionState State { get; private set; } = NetworkConnectionState.Offline;
        public double ServerTime => hub.Time;
        public int PingMs => 0;

        public event Action<NetworkMessage> MessageReceived;
        public event Action<NetworkConnectionState> StateChanged;
        public event Action<int> ClientIdAssigned;
        public event Action<int> ClientDisconnected;

        public bool StartServer(int port)
        {
            if (!server)
            {
                return false;
            }

            State = NetworkConnectionState.Connected;
            StateChanged?.Invoke(State);
            return true;
        }

        public bool Connect(string address, int port, string sessionToken)
        {
            if (server || hub.Server.State != NetworkConnectionState.Connected)
            {
                State = NetworkConnectionState.Offline;
                StateChanged?.Invoke(State);
                return false;
            }

            State = NetworkConnectionState.Connected;
            StateChanged?.Invoke(State);
            return true;
        }

        public void Disconnect()
        {
            State = NetworkConnectionState.Disconnected;
            StateChanged?.Invoke(State);
        }

        public bool Send(NetworkMessage message)
        {
            if (State != NetworkConnectionState.Connected)
            {
                return false;
            }

            if (server)
            {
                hub.Broadcast(message);
            }
            else
            {
                hub.SendToServer(message);
            }

            return true;
        }

        public bool SendTo(int clientId, NetworkMessage message)
        {
            if (State != NetworkConnectionState.Connected)
            {
                return false;
            }

            if (server)
            {
                return hub.SendToClient(clientId, message);
            }

            if (clientId == 0)
            {
                hub.SendToServer(message);
                return true;
            }

            return false;
        }

        public void Tick(float deltaTime)
        {
        }

        public void Receive(NetworkMessage message)
        {
            MessageReceived?.Invoke(message);
        }

        public void SimulateDisconnect()
        {
            Disconnect();
        }
    }
}
