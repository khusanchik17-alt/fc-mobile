#pragma warning disable 0067
using System;

namespace UF.Network
{
    /// <summary>
    /// Explicit offline transport. It never reports a fake connection: every connect attempt fails
    /// and keeps the session in the Offline state so offline modes stay authoritative.
    /// </summary>
    public sealed class OfflineNetworkTransport : INetworkTransport
    {
        public bool IsServer => false;
        public int ClientId => 0;
        public NetworkConnectionState State { get; private set; } = NetworkConnectionState.Offline;
        public double ServerTime => 0d;
        public int PingMs => -1;

        public event Action<NetworkMessage> MessageReceived;
        public event Action<NetworkConnectionState> StateChanged;
        public event Action<int> ClientIdAssigned;
        public event Action<int> ClientDisconnected;

        public bool StartServer(int port)
        {
            return false;
        }

        public bool Connect(string address, int port, string sessionToken)
        {
            State = NetworkConnectionState.Offline;
            StateChanged?.Invoke(State);
            return false;
        }

        public void Disconnect()
        {
            State = NetworkConnectionState.Offline;
            StateChanged?.Invoke(State);
        }

        public bool Send(NetworkMessage message)
        {
            return false;
        }

        public bool SendTo(int clientId, NetworkMessage message)
        {
            return false;
        }

        public void Tick(float deltaTime)
        {
        }
    }
}
#pragma warning restore 0067
