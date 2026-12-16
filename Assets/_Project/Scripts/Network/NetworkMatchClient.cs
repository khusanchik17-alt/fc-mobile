using System;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Client-side session: sends input frames, receives authoritative snapshots and exposes an
    /// interpolated render state. It never simulates score, clock or ball physics locally.
    /// </summary>
    public sealed class NetworkMatchClient
    {
        private readonly INetworkTransport transport;
        private readonly SnapshotInterpolationBuffer snapshots = new SnapshotInterpolationBuffer();

        public int ClientId { get; }
        public NetworkConnectionState State => transport.State;
        public bool IsConnected => transport.State == NetworkConnectionState.Connected;
        public int SnapshotCount => snapshots.Count;
        public MatchSnapshot? LatestSnapshot => snapshots.Latest;
        public double InterpolationDelay
        {
            get => snapshots.InterpolationDelay;
            set => snapshots.InterpolationDelay = Mathf.Max(0f, (float)value);
        }

        public NetworkMatchClient(int clientId, INetworkTransport networkTransport)
        {
            ClientId = clientId;
            transport = networkTransport ?? throw new ArgumentNullException(nameof(networkTransport));
            transport.MessageReceived += HandleMessage;
        }

        public bool Connect(string address, int port, string sessionToken)
        {
            return transport.Connect(address, port, sessionToken);
        }

        public void SendInput(ClientInputFrame input)
        {
            if (!IsConnected)
            {
                return;
            }

            transport.Send(new NetworkMessage
            {
                Type = NetworkMessageType.Input,
                SenderId = ClientId,
                Payload = NetworkSerializer.Serialize(input),
                Timestamp = transport.ServerTime
            });
        }

        public void HandleMessage(NetworkMessage message)
        {
            if (message.Type != NetworkMessageType.Snapshot)
            {
                return;
            }

            MatchSnapshot snapshot;
            if (NetworkSerializer.TryDeserialize(message.Payload, out snapshot))
            {
                snapshots.Add(snapshot);
            }
        }

        public void Tick(float deltaTime)
        {
            transport.Tick(deltaTime);
        }

        public bool TryGetInterpolatedSnapshot(out MatchSnapshot snapshot)
        {
            if (!LatestSnapshot.HasValue)
            {
                snapshot = default;
                return false;
            }

            double renderServerTime = LatestSnapshot.Value.ServerTime - snapshots.InterpolationDelay;
            return snapshots.TrySample(renderServerTime, out snapshot);
        }

        public bool TryGetLatestSnapshot(out MatchSnapshot snapshot)
        {
            return snapshots.TrySampleLatest(out snapshot);
        }

        public void Disconnect()
        {
            transport.Disconnect();
        }
    }
}
