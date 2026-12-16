using System;
using System.Collections.Generic;
using UF.Network;

namespace UF.Server
{
    /// <summary>
    /// Routes authoritative host traffic between room members. The host client still runs
    /// NetworkMatchServer; this process owns the lobby and relays client input to the host and
    /// host snapshots to the other players. A Unity dedicated-server build can replace the host
    /// with a fully centralized simulation later without changing the wire protocol.
    /// </summary>
    internal sealed class RelayMatchServer
    {
        private readonly INetworkTransport transport;
        private readonly Dictionary<string, RoomState> rooms = new Dictionary<string, RoomState>(StringComparer.Ordinal);
        private readonly Dictionary<int, string> clientRooms = new Dictionary<int, string>();

        public RelayMatchServer(INetworkTransport networkTransport, NetworkLobbyServer lobby)
        {
            transport = networkTransport;
            lobby.RoomStateChanged += HandleRoomState;
            lobby.MatchStarted += HandleMatchStarted;
            transport.MessageReceived += HandleMessage;
            transport.ClientDisconnected += delegate(int clientId) { clientRooms.Remove(clientId); };
        }

        private void HandleRoomState(RoomState state)
        {
            rooms[state.Room.RoomId] = state;
            for (int i = 0; i < state.Players.Length; i++)
            {
                clientRooms[state.Players[i].ClientId] = state.Room.RoomId;
            }
        }

        private void HandleMatchStarted(RoomState state)
        {
            rooms[state.Room.RoomId] = state;
        }

        private void HandleMessage(NetworkMessage message)
        {
            if (message.Type != NetworkMessageType.Input &&
                message.Type != NetworkMessageType.Snapshot &&
                message.Type != NetworkMessageType.MatchEnded)
            {
                return;
            }

            string roomId;
            if (!clientRooms.TryGetValue(message.SenderId, out roomId))
            {
                return;
            }

            RoomState state;
            if (!rooms.TryGetValue(roomId, out state))
            {
                return;
            }

            if (message.Type == NetworkMessageType.Input)
            {
                transport.SendTo(state.Room.HostClientId, message);
                return;
            }

            for (int i = 0; i < state.Players.Length; i++)
            {
                if (state.Players[i].ClientId != message.SenderId)
                {
                    transport.SendTo(state.Players[i].ClientId, message);
                }
            }
        }
    }
}
