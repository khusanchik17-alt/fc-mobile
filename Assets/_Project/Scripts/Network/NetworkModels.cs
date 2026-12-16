using UnityEngine;

namespace UF.Network
{
    public enum NetworkConnectionState
    {
        Offline = 0,
        Connecting = 1,
        Connected = 2,
        Reconnecting = 3,
        Disconnected = 4
    }

    public enum NetworkMessageType : byte
    {
        Hello = 0,
        Input = 1,
        Snapshot = 2,
        RoomList = 3,
        RoomCreated = 4,
        RoomJoined = 5,
        MatchStarted = 6,
        MatchEnded = 7,
        Ping = 8,
        Pong = 9,
        Disconnect = 10,
        Resume = 11,
        CreateRoom = 12,
        JoinRoom = 13,
        LeaveRoom = 14,
        LobbyError = 15,
        RoomState = 16,
        SetReady = 17,
        StartMatch = 18,
        ReconnectRoom = 19
    }

    public enum NetworkAction : byte
    {
        None = 0,
        Pass = 1,
        ThroughBall = 2,
        Shot = 3,
        Tackle = 4,
        Skill = 5,
        Switch = 6,
        Substitute = 8
    }

    public struct ClientInputFrame
    {
        public int Frame;
        public Vector3 Movement;
        public bool Sprint;
        public NetworkAction Action;
        public float AimX;
        public float AimY;
    }

    public struct NetworkPlayerSnapshot
    {
        public int PlayerIndex;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Speed;
        public bool Active;
        public bool HasBall;
    }

    public struct NetworkBallSnapshot
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Spin;
        public bool Held;
    }

    public struct MatchSnapshot
    {
        public int Frame;
        public double ServerTime;
        public int HomeScore;
        public int AwayScore;
        public float MatchMinutes;
        public int Half;
        public int Phase;
        public NetworkBallSnapshot Ball;
        public NetworkPlayerSnapshot[] Players;
        public float ShotCharge;
    }

    public struct NetworkMessage
    {
        public NetworkMessageType Type;
        public int SenderId;
        public int TargetId;
        public string RoomId;
        public byte[] Payload;
        public double Timestamp;
    }

    public struct RoomInfo
    {
        public string RoomId;
        public string HostName;
        public int HostClientId;
        public int PlayerCount;
        public int MaxPlayers;
        public bool Started;
    }

    public struct RoomPlayer
    {
        public int ClientId;
        public string PlayerName;
        public int TeamIndex;
        public bool Ready;
    }

    public struct RoomState
    {
        public RoomInfo Room;
        public RoomPlayer[] Players;
    }

    public struct ConnectionInfo
    {
        public NetworkConnectionState State;
        public int PingMs;
        public string RoomId;
        public int ClientId;
        public string SessionToken;
        public string Endpoint;
    }
}
