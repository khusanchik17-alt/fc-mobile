using System;

namespace UF.Network
{
    /// <summary>
    /// Boundary between the game and a real transport (WebSocket, UDP, relay). The shipped project
    /// only provides an offline implementation; a production build registers its transport through
    /// <see cref="NetworkTransportFactory"/> without touching match code.
    /// </summary>
    public interface INetworkTransport
    {
        bool IsServer { get; }
        int ClientId { get; }
        NetworkConnectionState State { get; }
        double ServerTime { get; }
        int PingMs { get; }

        bool StartServer(int port);
        bool Connect(string address, int port, string sessionToken);
        void Disconnect();
        bool Send(NetworkMessage message);
        bool SendTo(int clientId, NetworkMessage message);
        void Tick(float deltaTime);

        event Action<NetworkMessage> MessageReceived;
        event Action<NetworkConnectionState> StateChanged;
        event Action<int> ClientIdAssigned;
        event Action<int> ClientDisconnected;
    }
}
