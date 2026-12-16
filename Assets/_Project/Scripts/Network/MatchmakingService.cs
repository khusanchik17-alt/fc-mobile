using System;
using System.Collections.Generic;

namespace UF.Network
{
    /// <summary>
    /// Server-side room registry. A real lobby service can replace this class; match code only
    /// depends on the room identifiers it returns.
    /// </summary>
    public sealed class MatchmakingService
    {
        private readonly Dictionary<string, RoomInfo> rooms = new Dictionary<string, RoomInfo>(StringComparer.Ordinal);
        private readonly Dictionary<int, string> clientRooms = new Dictionary<int, string>();
        private readonly Dictionary<string, Dictionary<int, RoomPlayer>> roomPlayers =
            new Dictionary<string, Dictionary<int, RoomPlayer>>(StringComparer.Ordinal);

        public IReadOnlyCollection<RoomInfo> Rooms => rooms.Values;

        public bool IsClientInRoom(int clientId)
        {
            return clientRooms.ContainsKey(clientId);
        }

        public bool TryGetRoom(int clientId, out RoomInfo room)
        {
            room = default;
            string roomId;
            return clientRooms.TryGetValue(clientId, out roomId) && rooms.TryGetValue(roomId, out room);
        }

        public bool TryGetRoomState(int clientId, out RoomState state)
        {
            state = default;
            string roomId;
            if (!clientRooms.TryGetValue(clientId, out roomId))
            {
                return false;
            }

            return TryGetRoomState(roomId, out state);
        }

        public bool TryGetRoomState(string roomId, out RoomState state)
        {
            state = default;
            RoomInfo room;
            Dictionary<int, RoomPlayer> players;
            if (string.IsNullOrEmpty(roomId) || !rooms.TryGetValue(roomId, out room) ||
                !roomPlayers.TryGetValue(roomId, out players))
            {
                return false;
            }

            RoomPlayer[] list = new RoomPlayer[players.Count];
            players.Values.CopyTo(list, 0);
            Array.Sort(list, delegate(RoomPlayer left, RoomPlayer right)
            {
                return left.ClientId.CompareTo(right.ClientId);
            });

            state.Room = room;
            state.Players = list;
            return true;
        }

        public bool SetReady(int clientId, bool ready)
        {
            string roomId;
            Dictionary<int, RoomPlayer> players;
            if (!clientRooms.TryGetValue(clientId, out roomId) || !roomPlayers.TryGetValue(roomId, out players))
            {
                return false;
            }

            RoomPlayer player;
            if (!players.TryGetValue(clientId, out player))
            {
                return false;
            }

            player.Ready = ready;
            players[clientId] = player;
            return true;
        }

        public RoomInfo FindOrCreateRoom(string playerName, int clientId, int maxPlayers = 2)
        {
            if (clientRooms.TryGetValue(clientId, out string existingRoomId) && rooms.TryGetValue(existingRoomId, out RoomInfo existing))
            {
                return existing;
            }

            foreach (RoomInfo candidate in rooms.Values)
            {
                if (candidate.Started || candidate.PlayerCount >= candidate.MaxPlayers)
                {
                    continue;
                }

                RoomInfo joined;
                if (JoinRoom(candidate.RoomId, clientId, out joined))
                {
                    return joined;
                }
            }

            return CreateRoom(playerName, maxPlayers, clientId);
        }

        public RoomInfo CreateRoom(string hostName, int maxPlayers, int hostClientId)
        {
            string roomId = GenerateRoomId();
            RoomInfo room = new RoomInfo
            {
                RoomId = roomId,
                HostName = hostName ?? "HOST",
                HostClientId = hostClientId,
                PlayerCount = 1,
                MaxPlayers = Math.Max(1, maxPlayers),
                Started = false
            };

            rooms[roomId] = room;
            clientRooms[hostClientId] = roomId;
            roomPlayers[roomId] = new Dictionary<int, RoomPlayer>
            {
                [hostClientId] = new RoomPlayer
                {
                    ClientId = hostClientId,
                    PlayerName = hostName ?? "HOST",
                    TeamIndex = 0,
                    Ready = false
                }
            };
            return room;
        }

        public bool JoinRoom(string roomId, int clientId, out RoomInfo room)
        {
            return JoinRoom(roomId, clientId, null, out room);
        }

        public bool JoinRoom(string roomId, int clientId, string playerName, out RoomInfo room)
        {
            room = default;
            if (string.IsNullOrEmpty(roomId) || !rooms.TryGetValue(roomId, out room))
            {
                return false;
            }

            if (room.Started || room.PlayerCount >= room.MaxPlayers || clientRooms.ContainsKey(clientId))
            {
                return false;
            }

            int teamIndex = room.PlayerCount % 2;
            room.PlayerCount++;
            rooms[roomId] = room;
            clientRooms[clientId] = roomId;
            roomPlayers[roomId][clientId] = new RoomPlayer
            {
                ClientId = clientId,
                PlayerName = string.IsNullOrEmpty(playerName) ? "PLAYER " + clientId : playerName,
                TeamIndex = teamIndex,
                Ready = false
            };
            return true;
        }

        public bool RejoinRoom(string roomId, int clientId, out RoomInfo room)
        {
            return RejoinRoom(roomId, clientId, null, out room);
        }

        public bool RejoinRoom(string roomId, int clientId, string playerName, out RoomInfo room)
        {
            room = default;
            if (string.IsNullOrEmpty(roomId) || !rooms.TryGetValue(roomId, out room) ||
                room.PlayerCount >= room.MaxPlayers || clientRooms.ContainsKey(clientId))
            {
                return false;
            }

            int teamIndex = room.PlayerCount % 2;
            room.PlayerCount++;
            rooms[roomId] = room;
            clientRooms[clientId] = roomId;
            roomPlayers[roomId][clientId] = new RoomPlayer
            {
                ClientId = clientId,
                PlayerName = string.IsNullOrEmpty(playerName) ? "PLAYER " + clientId : playerName,
                TeamIndex = teamIndex,
                Ready = room.Started
            };
            return true;
        }

        public void LeaveRoom(int clientId)
        {
            string roomId;
            if (!clientRooms.TryGetValue(clientId, out roomId))
            {
                return;
            }

            clientRooms.Remove(clientId);
            RoomInfo room;
            if (rooms.TryGetValue(roomId, out room))
            {
                Dictionary<int, RoomPlayer> players;
                if (roomPlayers.TryGetValue(roomId, out players))
                {
                    players.Remove(clientId);
                }

                room.PlayerCount = Math.Max(0, room.PlayerCount - 1);
                if (room.PlayerCount == 0)
                {
                    rooms.Remove(roomId);
                    roomPlayers.Remove(roomId);
                }
                else
                {
                    rooms[roomId] = room;
                }
            }
        }

        public void MarkStarted(string roomId)
        {
            RoomInfo room;
            if (rooms.TryGetValue(roomId, out room))
            {
                room.Started = true;
                rooms[roomId] = room;
            }
        }

        private static string GenerateRoomId()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }
    }
}
