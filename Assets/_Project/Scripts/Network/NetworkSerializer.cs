using System;
using System.IO;
using UnityEngine;

namespace UF.Network
{
    /// <summary>
    /// Compact binary format for client inputs and authoritative snapshots. Keeping this outside
    /// the transport means a UDP, WebSocket or relay implementation can reuse the same payload.
    /// </summary>
    public static class NetworkSerializer
    {
        public const int MaxMessageSize = 64 * 1024;

        public static byte[] Serialize(ClientInputFrame input)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(input.Frame);
                WriteVector3(writer, input.Movement);
                writer.Write(input.Sprint);
                writer.Write((byte)input.Action);
                writer.Write(input.AimX);
                writer.Write(input.AimY);
                writer.Flush();
                return stream.ToArray();
            }
        }

        public static bool TryDeserialize(byte[] payload, out ClientInputFrame input)
        {
            input = default;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    input.Frame = reader.ReadInt32();
                    input.Movement = ReadVector3(reader);
                    input.Sprint = reader.ReadBoolean();
                    input.Action = (NetworkAction)reader.ReadByte();
                    input.AimX = reader.ReadSingle();
                    input.AimY = reader.ReadSingle();
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] Serialize(MatchSnapshot snapshot)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(snapshot.Frame);
                writer.Write(snapshot.ServerTime);
                writer.Write(snapshot.HomeScore);
                writer.Write(snapshot.AwayScore);
                writer.Write(snapshot.MatchMinutes);
                writer.Write(snapshot.Half);
                writer.Write(snapshot.Phase);
                WriteVector3(writer, snapshot.Ball.Position);
                WriteVector3(writer, snapshot.Ball.Velocity);
                WriteVector3(writer, snapshot.Ball.Spin);
                writer.Write(snapshot.Ball.Held);

                int playerCount = snapshot.Players != null ? snapshot.Players.Length : 0;
                writer.Write(playerCount);
                for (int i = 0; i < playerCount; i++)
                {
                    NetworkPlayerSnapshot player = snapshot.Players[i];
                    writer.Write(player.PlayerIndex);
                    WriteVector3(writer, player.Position);
                    WriteQuaternion(writer, player.Rotation);
                    writer.Write(player.Speed);
                    writer.Write(player.Active);
                    writer.Write(player.HasBall);
                }

                writer.Write(snapshot.ShotCharge);
                writer.Flush();
                return stream.ToArray();
            }
        }

        public static bool TryDeserialize(byte[] payload, out MatchSnapshot snapshot)
        {
            snapshot = default;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    snapshot.Frame = reader.ReadInt32();
                    snapshot.ServerTime = reader.ReadDouble();
                    snapshot.HomeScore = reader.ReadInt32();
                    snapshot.AwayScore = reader.ReadInt32();
                    snapshot.MatchMinutes = reader.ReadSingle();
                    snapshot.Half = reader.ReadInt32();
                    snapshot.Phase = reader.ReadInt32();
                    snapshot.Ball.Position = ReadVector3(reader);
                    snapshot.Ball.Velocity = ReadVector3(reader);
                    snapshot.Ball.Spin = ReadVector3(reader);
                    snapshot.Ball.Held = reader.ReadBoolean();

                    int playerCount = reader.ReadInt32();
                    if (playerCount < 0 || playerCount > 64)
                    {
                        return false;
                    }

                    snapshot.Players = new NetworkPlayerSnapshot[playerCount];
                    for (int i = 0; i < playerCount; i++)
                    {
                        snapshot.Players[i].PlayerIndex = reader.ReadInt32();
                        snapshot.Players[i].Position = ReadVector3(reader);
                        snapshot.Players[i].Rotation = ReadQuaternion(reader);
                        snapshot.Players[i].Speed = reader.ReadSingle();
                        snapshot.Players[i].Active = reader.ReadBoolean();
                        snapshot.Players[i].HasBall = reader.ReadBoolean();
                    }

                    snapshot.ShotCharge = reader.ReadSingle();
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] SerializeLobbyRequest(string playerName, int maxPlayers)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(playerName ?? string.Empty);
                writer.Write(Math.Max(1, maxPlayers));
                writer.Flush();
                return stream.ToArray();
            }
        }

        public static bool TryDeserializeLobbyRequest(byte[] payload, out string playerName, out int maxPlayers)
        {
            playerName = null;
            maxPlayers = 0;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    playerName = reader.ReadString();
                    maxPlayers = reader.ReadInt32();
                    return maxPlayers >= 1 && maxPlayers <= 16;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] SerializeRoomInfo(RoomInfo room)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(room.RoomId ?? string.Empty);
                writer.Write(room.HostName ?? string.Empty);
                writer.Write(room.HostClientId);
                writer.Write(room.PlayerCount);
                writer.Write(room.MaxPlayers);
                writer.Write(room.Started);
                writer.Flush();
                return stream.ToArray();
            }
        }

        public static bool TryDeserializeRoomInfo(byte[] payload, out RoomInfo room)
        {
            room = default;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    room.RoomId = reader.ReadString();
                    room.HostName = reader.ReadString();
                    room.HostClientId = reader.ReadInt32();
                    room.PlayerCount = reader.ReadInt32();
                    room.MaxPlayers = reader.ReadInt32();
                    room.Started = reader.ReadBoolean();
                    return !string.IsNullOrEmpty(room.RoomId) && room.MaxPlayers >= 1;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] SerializeString(string value)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(value ?? string.Empty);
                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>
        /// Frames a complete network message for a stream transport. The four-byte length prefix
        /// lets TCP preserve message boundaries; the body is independent of the transport.
        /// </summary>
        public static byte[] SerializeMessage(NetworkMessage message)
        {
            byte[] body;
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write((byte)message.Type);
                writer.Write(message.SenderId);
                writer.Write(message.TargetId);
                writer.Write(message.RoomId ?? string.Empty);
                int payloadLength = message.Payload != null ? message.Payload.Length : 0;
                writer.Write(payloadLength);
                if (payloadLength > 0)
                {
                    writer.Write(message.Payload, 0, payloadLength);
                }

                writer.Write(message.Timestamp);
                writer.Flush();
                body = stream.ToArray();
            }

            byte[] frame = new byte[body.Length + 4];
            WriteInt32(frame, 0, body.Length);
            Buffer.BlockCopy(body, 0, frame, 4, body.Length);
            return frame;
        }

        public static bool TryDeserializeMessage(byte[] frame, out NetworkMessage message)
        {
            message = default;
            if (frame == null || frame.Length < 4)
            {
                return false;
            }

            int length = ReadInt32(frame, 0);
            if (length < 0 || length > frame.Length - 4 || length > MaxMessageSize)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(frame, 4, length, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    message.Type = (NetworkMessageType)reader.ReadByte();
                    message.SenderId = reader.ReadInt32();
                    message.TargetId = reader.ReadInt32();
                    message.RoomId = reader.ReadString();
                    int payloadLength = reader.ReadInt32();
                    if (payloadLength < 0 || payloadLength > length)
                    {
                        return false;
                    }

                    message.Payload = payloadLength > 0 ? reader.ReadBytes(payloadLength) : null;
                    if (message.Payload != null && message.Payload.Length != payloadLength)
                    {
                        return false;
                    }

                    message.Timestamp = reader.ReadDouble();
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static bool TryDeserializeString(byte[] payload, out string value)
        {
            value = null;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    value = reader.ReadString();
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] SerializeRoomState(RoomState state)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(state.Room.RoomId ?? string.Empty);
                writer.Write(state.Room.HostName ?? string.Empty);
                writer.Write(state.Room.HostClientId);
                writer.Write(state.Room.PlayerCount);
                writer.Write(state.Room.MaxPlayers);
                writer.Write(state.Room.Started);

                int count = state.Players != null ? state.Players.Length : 0;
                writer.Write(count);
                for (int i = 0; i < count; i++)
                {
                    writer.Write(state.Players[i].ClientId);
                    writer.Write(state.Players[i].PlayerName ?? string.Empty);
                    writer.Write(state.Players[i].TeamIndex);
                    writer.Write(state.Players[i].Ready);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        public static bool TryDeserializeRoomState(byte[] payload, out RoomState state)
        {
            state = default;
            if (payload == null)
            {
                return false;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream(payload, false))
                using (BinaryReader reader = new BinaryReader(stream))
                {
                    state.Room.RoomId = reader.ReadString();
                    state.Room.HostName = reader.ReadString();
                    state.Room.HostClientId = reader.ReadInt32();
                    state.Room.PlayerCount = reader.ReadInt32();
                    state.Room.MaxPlayers = reader.ReadInt32();
                    state.Room.Started = reader.ReadBoolean();

                    int count = reader.ReadInt32();
                    if (count < 0 || count > 16)
                    {
                        return false;
                    }

                    state.Players = new RoomPlayer[count];
                    for (int i = 0; i < count; i++)
                    {
                        state.Players[i].ClientId = reader.ReadInt32();
                        state.Players[i].PlayerName = reader.ReadString();
                        state.Players[i].TeamIndex = reader.ReadInt32();
                        state.Players[i].Ready = reader.ReadBoolean();
                    }

                    return !string.IsNullOrEmpty(state.Room.RoomId) && state.Room.MaxPlayers >= 1;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public static byte[] SerializeBool(bool value)
        {
            return new[] { value ? (byte)1 : (byte)0 };
        }

        public static bool TryDeserializeBool(byte[] payload, out bool value)
        {
            value = false;
            if (payload == null || payload.Length != 1)
            {
                return false;
            }

            value = payload[0] != 0;
            return true;
        }

        private static void WriteInt32(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }

        private static int ReadInt32(byte[] buffer, int offset)
        {
            return buffer[offset] |
                   (buffer[offset + 1] << 8) |
                   (buffer[offset + 2] << 16) |
                   (buffer[offset + 3] << 24);
        }

        private static void WriteVector3(BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        private static Vector3 ReadVector3(BinaryReader reader)
        {
            return new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }

        private static void WriteQuaternion(BinaryWriter writer, Quaternion value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        private static Quaternion ReadQuaternion(BinaryReader reader)
        {
            return new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }
    }
}
