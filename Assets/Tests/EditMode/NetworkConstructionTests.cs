using System;
using System.Collections.Generic;
using NUnit.Framework;
using UF.Core;
using UF.Data;
using UF.Match;
using UF.Network;
using UF.Simulation;
using UnityEngine;

namespace UF.Tests
{
    public class NetworkConstructionTests
    {
        [Test]
        public void ClientInputAndSnapshotRoundTrip()
        {
            ClientInputFrame input = new ClientInputFrame
            {
                Frame = 42,
                Movement = new Vector3(0.4f, 0f, 0.8f),
                Sprint = true,
                Action = NetworkAction.Shot,
                AimX = 0.25f,
                AimY = 0.75f
            };

            byte[] payload = NetworkSerializer.Serialize(input);
            Assert.IsTrue(NetworkSerializer.TryDeserialize(payload, out ClientInputFrame decoded));
            Assert.AreEqual(42, decoded.Frame);
            Assert.Less(Vector3.Distance(decoded.Movement, input.Movement), 0.001f);
            Assert.IsTrue(decoded.Sprint);
            Assert.AreEqual(NetworkAction.Shot, decoded.Action);
            Assert.AreEqual(0.25f, decoded.AimX, 0.001f);

            MatchSnapshot snapshot = CreateSnapshot(2);
            byte[] snapshotPayload = NetworkSerializer.Serialize(snapshot);
            Assert.IsTrue(NetworkSerializer.TryDeserialize(snapshotPayload, out MatchSnapshot decodedSnapshot));
            Assert.AreEqual(snapshot.Frame, decodedSnapshot.Frame);
            Assert.AreEqual(snapshot.HomeScore, decodedSnapshot.HomeScore);
            Assert.AreEqual(2, decodedSnapshot.Players.Length);
            Assert.Less(Vector3.Distance(snapshot.Players[0].Position, decodedSnapshot.Players[0].Position), 0.001f);
            Assert.Less(Vector3.Distance(snapshot.Ball.Position, decodedSnapshot.Ball.Position), 0.001f);
        }

        [Test]
        public void MalformedPacketsAreRejected()
        {
            Assert.IsFalse(NetworkSerializer.TryDeserialize(null, out ClientInputFrame input));
            Assert.IsFalse(NetworkSerializer.TryDeserialize(new byte[] { 1, 2, 3 }, out input));
            Assert.IsFalse(NetworkSerializer.TryDeserialize(null, out MatchSnapshot snapshot));
            Assert.IsFalse(NetworkSerializer.TryDeserialize(new byte[] { 9, 8, 7 }, out snapshot));
        }

        [Test]
        public void MatchmakingSupportsRoomsUpToFourPlayers()
        {
            MatchmakingService matchmaking = new MatchmakingService();
            RoomInfo room = matchmaking.CreateRoom("HOST", 4, 1);
            Assert.AreEqual(1, room.PlayerCount);
            Assert.AreEqual(4, room.MaxPlayers);

            RoomInfo joined;
            Assert.IsTrue(matchmaking.JoinRoom(room.RoomId, 2, out joined));
            Assert.IsTrue(matchmaking.JoinRoom(room.RoomId, 3, out joined));
            Assert.IsTrue(matchmaking.JoinRoom(room.RoomId, 4, out joined));
            Assert.AreEqual(4, joined.PlayerCount);
            Assert.IsFalse(matchmaking.JoinRoom(room.RoomId, 5, out joined));

            matchmaking.MarkStarted(room.RoomId);
            Assert.IsFalse(matchmaking.JoinRoom(room.RoomId, 6, out joined));
            Assert.IsFalse(matchmaking.JoinRoom("MISSING", 7, out joined));

            RoomInfo matched = matchmaking.FindOrCreateRoom("HOST", 10, 2);
            Assert.AreEqual(1, matched.PlayerCount);
            RoomInfo secondMatch = matchmaking.FindOrCreateRoom("GUEST", 11, 2);
            Assert.AreEqual(matched.RoomId, secondMatch.RoomId);
            Assert.AreEqual(2, secondMatch.PlayerCount);

            matchmaking.LeaveRoom(10);
            matchmaking.LeaveRoom(11);
            matchmaking.LeaveRoom(2);
            Assert.AreEqual(1, matchmaking.Rooms.Count);
            matchmaking.LeaveRoom(1);
            matchmaking.LeaveRoom(3);
            matchmaking.LeaveRoom(4);
            Assert.AreEqual(0, matchmaking.Rooms.Count);
        }

        [Test]
        public void ReconnectRetriesThenStopsAfterBudget()
        {
            int attempts = 0;
            ReconnectController reconnect = new ReconnectController(delegate
            {
                attempts++;
                return attempts >= 3;
            }, 5);

            NetworkConnectionState? lastState = null;
            reconnect.StateChanged += delegate(NetworkConnectionState state) { lastState = state; };
            reconnect.Begin();
            Assert.IsTrue(reconnect.IsReconnecting);

            for (int step = 0; step < 40; step++)
            {
                reconnect.Tick(0.1f);
            }

            Assert.AreEqual(3, attempts);
            Assert.IsFalse(reconnect.IsReconnecting);
            Assert.AreEqual(NetworkConnectionState.Connected, lastState);

            ReconnectController failing = new ReconnectController(delegate { return false; }, 2);
            NetworkConnectionState? failedState = null;
            failing.StateChanged += delegate(NetworkConnectionState state) { failedState = state; };
            failing.Begin();
            for (int step = 0; step < 20; step++)
            {
                failing.Tick(0.1f);
            }

            Assert.IsTrue(failing.GaveUp);
            Assert.AreEqual(NetworkConnectionState.Disconnected, failedState);
        }

        [Test]
        public void SnapshotBufferInterpolatesAndOrdersSnapshots()
        {
            SnapshotInterpolationBuffer buffer = new SnapshotInterpolationBuffer();
            MatchSnapshot first = CreateSnapshot(1);
            MatchSnapshot second = CreateSnapshot(1);
            second.ServerTime = first.ServerTime + 1d;
            second.Players[0].Position = new Vector3(10f, 0f, 0f);

            buffer.Add(second);
            buffer.Add(first);
            Assert.AreEqual(2, buffer.Count);

            MatchSnapshot interpolated;
            Assert.IsTrue(buffer.TrySample(first.ServerTime + 0.5d, out interpolated));
            Assert.AreEqual(5.5f, interpolated.Players[0].Position.x, 0.01f);

            Assert.IsTrue(buffer.TrySample(first.ServerTime - 1d, out interpolated));
            Assert.AreEqual(first.ServerTime, interpolated.ServerTime);

            Assert.IsTrue(buffer.TrySample(second.ServerTime + 1d, out interpolated));
            Assert.AreEqual(second.ServerTime, interpolated.ServerTime);
        }

        [Test]
        public void ClientSendsInputAndReceivesSnapshots()
        {
            NetworkTestTransport transport = new NetworkTestTransport();
            NetworkMatchClient client = new NetworkMatchClient(7, transport);
            Assert.IsTrue(client.Connect("127.0.0.1", 7777, "token"));
            Assert.IsTrue(client.IsConnected);

            ClientInputFrame input = new ClientInputFrame
            {
                Frame = 3,
                Movement = Vector3.forward,
                Sprint = true,
                Action = NetworkAction.Pass
            };
            client.SendInput(input);

            Assert.AreEqual(1, transport.Sent.Count);
            Assert.AreEqual(NetworkMessageType.Input, transport.Sent[0].Type);
            Assert.IsTrue(NetworkSerializer.TryDeserialize(transport.Sent[0].Payload, out ClientInputFrame decoded));
            Assert.AreEqual(NetworkAction.Pass, decoded.Action);

            MatchSnapshot snapshot = CreateSnapshot(2);
            transport.Receive(new NetworkMessage
            {
                Type = NetworkMessageType.Snapshot,
                Payload = NetworkSerializer.Serialize(snapshot)
            });

            Assert.AreEqual(1, client.SnapshotCount);
            MatchSnapshot latest;
            Assert.IsTrue(client.TryGetLatestSnapshot(out latest));
            Assert.AreEqual(snapshot.HomeScore, latest.HomeScore);
            Assert.AreEqual(2, latest.Players.Length);
        }

        [Test]
        public void OfflineTransportNeverCreatesAFakeConnection()
        {
            OfflineNetworkTransport transport = new OfflineNetworkTransport();
            NetworkConnectionState? state = null;
            transport.StateChanged += delegate(NetworkConnectionState value) { state = value; };

            Assert.IsFalse(transport.Connect("example.com", 7777, "token"));
            Assert.AreEqual(NetworkConnectionState.Offline, transport.State);
            Assert.AreEqual(NetworkConnectionState.Offline, state);
            Assert.IsFalse(transport.StartServer(7777));
            Assert.IsFalse(transport.Send(new NetworkMessage()));
        }

        [Test]
        public void AuthoritativeServerMovesAssignedPlayerAndBroadcastsSnapshots()
        {
            GameObject ballObject = CreateBall(out Ball ball);
            GameObject engineObject = new GameObject("MatchEngine");
            MatchEngine engine = engineObject.AddComponent<MatchEngine>();
            engine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = -1,
                Settings = new MatchSettings()
            }, ball);

            NetworkTestTransport transport = new NetworkTestTransport();
            Assert.IsTrue(transport.StartServer(7777));
            NetworkMatchServer server = new NetworkMatchServer(engine, ball, transport, "ROOM", 20);
            PlayerAgent player = engine.GetTeam(0).Players[9];
            Assert.AreEqual(player, server.RegisterClient(7, 0, player));
            Assert.IsTrue(engine.IsNetworkControlledTeam(0));
            Assert.IsTrue(server.Start());

            for (int step = 0; step < 72; step++)
            {
                server.Tick(1f / 60f);
            }

            Assert.AreEqual(MatchPhase.InPlay, engine.Phase);
            Vector3 startPosition = player.Position;
            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.Input,
                SenderId = 7,
                Payload = NetworkSerializer.Serialize(new ClientInputFrame
                {
                    Frame = 1,
                    Movement = Vector3.forward,
                    Sprint = true
                })
            });

            for (int step = 0; step < 60; step++)
            {
                server.Tick(1f / 60f);
            }

            Assert.Greater(player.Position.z, startPosition.z + 0.05f);
            Assert.IsNotNull(server.LatestSnapshot.Players);
            Assert.AreEqual(22, server.LatestSnapshot.Players.Length);
            Assert.AreEqual(engine.Score[0], server.LatestSnapshot.HomeScore);
            Assert.Greater(transport.Sent.Count, 0);

            server.Stop();
            engine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(engineObject);
            UnityEngine.Object.DestroyImmediate(ballObject);
        }

        [Test]
        public void ServerSupportsTwoControlledPlayersOnOneTeam()
        {
            GameObject ballObject = CreateBall(out Ball ball);
            GameObject engineObject = new GameObject("MatchEngine");
            MatchEngine engine = engineObject.AddComponent<MatchEngine>();
            engine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = -1,
                Settings = new MatchSettings()
            }, ball);

            NetworkMatchServer server = new NetworkMatchServer(
                engine, ball, new NetworkTestTransport(), "ROOM2");
            PlayerAgent first = engine.GetTeam(0).Players[9];
            PlayerAgent second = engine.GetTeam(0).Players[8];

            Assert.AreEqual(first, server.RegisterClient(21, 0, first));
            Assert.AreEqual(second, server.RegisterClient(22, 0, second));
            Assert.AreEqual(2, engine.GetNetworkControlledPlayers(0).Count);
            Assert.AreEqual(2, server.ConnectedClients);
            Assert.IsTrue(server.RegisterClient(23, 1) != null);
            Assert.AreEqual(3, server.ConnectedClients);

            server.UnregisterClient(21);
            Assert.AreEqual(1, engine.GetNetworkControlledPlayers(0).Count);
            server.UnregisterClient(22);
            Assert.IsFalse(engine.IsNetworkControlledTeam(0));

            engine.DestroyMatch();
            UnityEngine.Object.DestroyImmediate(engineObject);
            UnityEngine.Object.DestroyImmediate(ballObject);
        }

        [Test]
        public void LobbyRequestAndRoomInfoRoundTrip()
        {
            byte[] request = NetworkSerializer.SerializeLobbyRequest("HOST PLAYER", 4);
            string playerName;
            int maxPlayers;
            Assert.IsTrue(NetworkSerializer.TryDeserializeLobbyRequest(request, out playerName, out maxPlayers));
            Assert.AreEqual("HOST PLAYER", playerName);
            Assert.AreEqual(4, maxPlayers);

            Assert.IsFalse(NetworkSerializer.TryDeserializeLobbyRequest(null, out playerName, out maxPlayers));
            Assert.IsFalse(NetworkSerializer.TryDeserializeLobbyRequest(new byte[] { 1, 2, 3 }, out playerName, out maxPlayers));

            RoomInfo room = new RoomInfo
            {
                RoomId = "ROOM01",
                HostName = "HOST",
                PlayerCount = 2,
                MaxPlayers = 4,
                Started = false
            };

            byte[] payload = NetworkSerializer.SerializeRoomInfo(room);
            RoomInfo decoded;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomInfo(payload, out decoded));
            Assert.AreEqual(room.RoomId, decoded.RoomId);
            Assert.AreEqual(room.HostName, decoded.HostName);
            Assert.AreEqual(room.PlayerCount, decoded.PlayerCount);
            Assert.AreEqual(room.MaxPlayers, decoded.MaxPlayers);
            Assert.AreEqual(room.Started, decoded.Started);

            Assert.IsFalse(NetworkSerializer.TryDeserializeRoomInfo(null, out decoded));
            Assert.IsFalse(NetworkSerializer.TryDeserializeRoomInfo(new byte[] { 9, 8, 7 }, out decoded));

            byte[] text = NetworkSerializer.SerializeString("ROOM_FULL");
            string message;
            Assert.IsTrue(NetworkSerializer.TryDeserializeString(text, out message));
            Assert.AreEqual("ROOM_FULL", message);
            Assert.IsFalse(NetworkSerializer.TryDeserializeString(null, out message));
        }

        [Test]
        public void MatchmakingTracksClientRoomMembership()
        {
            MatchmakingService matchmaking = new MatchmakingService();
            RoomInfo room;
            Assert.IsFalse(matchmaking.IsClientInRoom(1));
            Assert.IsFalse(matchmaking.TryGetRoom(1, out room));

            RoomInfo created = matchmaking.CreateRoom("HOST", 2, 1);
            Assert.IsTrue(matchmaking.IsClientInRoom(1));
            Assert.IsTrue(matchmaking.TryGetRoom(1, out room));
            Assert.AreEqual(created.RoomId, room.RoomId);

            RoomInfo joined;
            Assert.IsTrue(matchmaking.JoinRoom(created.RoomId, 2, out joined));
            Assert.IsTrue(matchmaking.IsClientInRoom(2));
            Assert.IsTrue(matchmaking.TryGetRoom(2, out room));
            Assert.AreEqual(2, room.PlayerCount);

            matchmaking.LeaveRoom(1);
            Assert.IsFalse(matchmaking.IsClientInRoom(1));
            Assert.IsFalse(matchmaking.TryGetRoom(1, out room));
            Assert.IsTrue(matchmaking.TryGetRoom(2, out room));
            Assert.AreEqual(1, room.PlayerCount);

            matchmaking.LeaveRoom(2);
            Assert.AreEqual(0, matchmaking.Rooms.Count);
        }

        [Test]
        public void LobbyServerCreatesAndJoinsRoomsWithTargetedReplies()
        {
            NetworkTestTransport transport = new NetworkTestTransport();
            Assert.IsTrue(transport.StartServer(7777));

            MatchmakingService matchmaking = new MatchmakingService();
            NetworkLobbyServer server = new NetworkLobbyServer(transport, matchmaking);
            int createdCount = 0;
            int joinedCount = 0;
            string lastError = null;
            int errorClient = 0;
            server.RoomCreated += delegate { createdCount++; };
            server.RoomJoined += delegate { joinedCount++; };
            server.LobbyError += delegate(int clientId, string message)
            {
                errorClient = clientId;
                lastError = message;
            };

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.CreateRoom,
                SenderId = 1,
                Payload = NetworkSerializer.SerializeLobbyRequest("HOST", 2)
            });

            Assert.AreEqual(1, createdCount);
            NetworkMessage? createReply = FindMessage(transport, NetworkMessageType.RoomCreated, 1);
            Assert.IsTrue(createReply.HasValue);
            Assert.AreEqual(0, createReply.Value.SenderId);
            NetworkMessage? createState = FindMessage(transport, NetworkMessageType.RoomState, 1);
            Assert.IsTrue(createState.HasValue);
            RoomState createdState;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomState(createState.Value.Payload, out createdState));
            Assert.AreEqual(1, createdState.Players.Length);
            Assert.AreEqual(1, createdState.Players[0].ClientId);

            RoomInfo created;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomInfo(createReply.Value.Payload, out created));
            Assert.AreEqual("HOST", created.HostName);
            Assert.AreEqual(1, created.HostClientId);
            Assert.AreEqual(1, created.PlayerCount);
            Assert.AreEqual(2, created.MaxPlayers);
            Assert.IsTrue(matchmaking.IsClientInRoom(1));
            Assert.IsTrue(matchmaking.TryGetRoom(1, out RoomInfo tracked));
            Assert.AreEqual(created.RoomId, tracked.RoomId);

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.JoinRoom,
                SenderId = 2,
                RoomId = created.RoomId,
                Payload = NetworkSerializer.SerializeString("GUEST")
            });

            Assert.AreEqual(1, joinedCount);
            NetworkMessage? joinReply = FindMessage(transport, NetworkMessageType.RoomJoined, 2);
            Assert.IsTrue(joinReply.HasValue);
            RoomInfo joined;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomInfo(joinReply.Value.Payload, out joined));
            Assert.AreEqual(2, joined.PlayerCount);
            Assert.IsTrue(matchmaking.TryGetRoom(2, out RoomInfo guestRoom));
            Assert.AreEqual(created.RoomId, guestRoom.RoomId);
            NetworkMessage? joinState = FindMessage(transport, NetworkMessageType.RoomState, 2);
            Assert.IsTrue(joinState.HasValue);
            RoomState joinedState;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomState(joinState.Value.Payload, out joinedState));
            Assert.AreEqual(2, joinedState.Players.Length);
            Assert.AreEqual(1, joinedState.Players[1].TeamIndex);

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.JoinRoom,
                SenderId = 2,
                RoomId = created.RoomId,
                Payload = NetworkSerializer.SerializeString("GUEST")
            });

            Assert.AreEqual("ALREADY_IN_ROOM", lastError);
            Assert.AreEqual(2, errorClient);
            NetworkMessage? alreadyReply = FindMessage(transport, NetworkMessageType.LobbyError, 2);
            Assert.IsTrue(alreadyReply.HasValue);
            string errorMessage;
            Assert.IsTrue(NetworkSerializer.TryDeserializeString(alreadyReply.Value.Payload, out errorMessage));
            Assert.AreEqual("ALREADY_IN_ROOM", errorMessage);

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.JoinRoom,
                SenderId = 3,
                RoomId = "MISSING",
                Payload = NetworkSerializer.SerializeString("THIRD")
            });

            Assert.AreEqual("ROOM_NOT_FOUND_OR_FULL", lastError);
            Assert.AreEqual(3, errorClient);

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.CreateRoom,
                SenderId = 4,
                Payload = new byte[] { 1, 2, 3 }
            });

            Assert.AreEqual("INVALID_ROOM_REQUEST", lastError);
            Assert.AreEqual(4, errorClient);

            server.HandleMessage(new NetworkMessage
            {
                Type = NetworkMessageType.LeaveRoom,
                SenderId = 1
            });

            Assert.IsFalse(matchmaking.IsClientInRoom(1));
            Assert.IsTrue(matchmaking.TryGetRoom(2, out RoomInfo remaining));
            Assert.AreEqual(1, remaining.PlayerCount);
            NetworkMessage? leaveState = FindMessage(transport, NetworkMessageType.RoomState, 2);
            Assert.IsTrue(leaveState.HasValue);
        }

        [Test]
        public void LobbyClientSendsRequestsAndHandlesAuthoritativeResponses()
        {
            NetworkTestTransport transport = new NetworkTestTransport();
            NetworkLobbyClient client = new NetworkLobbyClient(7, "PLAYER ONE", transport);
            RoomInfo? createdRoom = null;
            RoomInfo? joinedRoom = null;
            string lastError = null;
            client.RoomCreated += delegate(RoomInfo room) { createdRoom = room; };
            client.RoomJoined += delegate(RoomInfo room) { joinedRoom = room; };
            client.ErrorReceived += delegate(string message) { lastError = message; };

            client.CreateRoom(2);
            Assert.AreEqual("NOT_CONNECTED", client.LastError);
            Assert.AreEqual("NOT_CONNECTED", lastError);
            Assert.AreEqual(0, transport.Sent.Count);

            Assert.IsTrue(client.Connect("127.0.0.1", 7777, "session-token"));
            Assert.IsTrue(client.IsConnected);
            Assert.IsTrue(client.LastError == null);

            client.CreateRoom(4);
            Assert.AreEqual(1, transport.Sent.Count);
            NetworkMessage createRequest = transport.Sent[0];
            Assert.AreEqual(NetworkMessageType.CreateRoom, createRequest.Type);
            Assert.AreEqual(7, createRequest.SenderId);
            Assert.IsTrue(createRequest.RoomId == null);
            string playerName;
            int maxPlayers;
            Assert.IsTrue(NetworkSerializer.TryDeserializeLobbyRequest(createRequest.Payload, out playerName, out maxPlayers));
            Assert.AreEqual("PLAYER ONE", playerName);
            Assert.AreEqual(4, maxPlayers);

            RoomInfo room = new RoomInfo
            {
                RoomId = "ROOM01",
                HostName = "PLAYER ONE",
                PlayerCount = 1,
                MaxPlayers = 4
            };
            transport.Receive(new NetworkMessage
            {
                Type = NetworkMessageType.RoomCreated,
                TargetId = 7,
                Payload = NetworkSerializer.SerializeRoomInfo(room)
            });

            Assert.IsTrue(client.Room.HasValue);
            Assert.AreEqual("ROOM01", client.Room.Value.RoomId);
            Assert.IsNotNull(createdRoom);
            Assert.AreEqual("ROOM01", createdRoom.Value.RoomId);

            client.JoinRoom("ROOM02");
            Assert.AreEqual(2, transport.Sent.Count);
            NetworkMessage joinRequest = transport.Sent[1];
            Assert.AreEqual(NetworkMessageType.JoinRoom, joinRequest.Type);
            Assert.AreEqual("ROOM02", joinRequest.RoomId);
            string guestName;
            Assert.IsTrue(NetworkSerializer.TryDeserializeString(joinRequest.Payload, out guestName));
            Assert.AreEqual("PLAYER ONE", guestName);

            RoomInfo joined = new RoomInfo
            {
                RoomId = "ROOM02",
                HostName = "HOST",
                PlayerCount = 2,
                MaxPlayers = 4
            };
            transport.Receive(new NetworkMessage
            {
                Type = NetworkMessageType.RoomJoined,
                TargetId = 7,
                Payload = NetworkSerializer.SerializeRoomInfo(joined)
            });

            Assert.IsTrue(client.Room.HasValue);
            Assert.AreEqual("ROOM02", client.Room.Value.RoomId);
            Assert.AreEqual(2, joinedRoom.Value.PlayerCount);

            transport.Receive(new NetworkMessage
            {
                Type = NetworkMessageType.LobbyError,
                TargetId = 7,
                Payload = NetworkSerializer.SerializeString("ROOM_NOT_FOUND_OR_FULL")
            });

            Assert.AreEqual("ROOM_NOT_FOUND_OR_FULL", client.LastError);
            Assert.AreEqual("ROOM_NOT_FOUND_OR_FULL", lastError);
            Assert.IsTrue(client.Room.HasValue);
            Assert.AreEqual("ROOM02", client.Room.Value.RoomId);

            client.LeaveRoom();
            Assert.AreEqual(3, transport.Sent.Count);
            Assert.AreEqual(NetworkMessageType.LeaveRoom, transport.Sent[2].Type);
            Assert.AreEqual("ROOM02", transport.Sent[2].RoomId);
            Assert.IsFalse(client.Room.HasValue);

            client.JoinRoom("");
            Assert.AreEqual("ROOM_CODE_REQUIRED", client.LastError);
            Assert.AreEqual(3, transport.Sent.Count);
        }

        [Test]
        public void NetworkMessageCodecRoundTripsAndRejectsMalformedFrames()
        {
            NetworkMessage message = new NetworkMessage
            {
                Type = NetworkMessageType.Snapshot,
                SenderId = 7,
                TargetId = 0,
                RoomId = "ROOM01",
                Payload = new byte[] { 10, 20, 30, 40 },
                Timestamp = 12.5
            };

            byte[] frame = NetworkSerializer.SerializeMessage(message);
            NetworkMessage decoded;
            Assert.IsTrue(NetworkSerializer.TryDeserializeMessage(frame, out decoded));
            Assert.AreEqual(message.Type, decoded.Type);
            Assert.AreEqual(message.SenderId, decoded.SenderId);
            Assert.AreEqual(message.TargetId, decoded.TargetId);
            Assert.AreEqual(message.RoomId, decoded.RoomId);
            Assert.AreEqual(message.Timestamp, decoded.Timestamp);
            Assert.AreEqual(4, decoded.Payload.Length);
            Assert.AreEqual(40, (int)decoded.Payload[3]);

            Assert.IsFalse(NetworkSerializer.TryDeserializeMessage(null, out decoded));
            Assert.IsFalse(NetworkSerializer.TryDeserializeMessage(new byte[] { 1, 2, 3 }, out decoded));

            byte[] badLength = (byte[])frame.Clone();
            badLength[0] = 0xff;
            badLength[1] = 0xff;
            badLength[2] = 0xff;
            badLength[3] = 0x7f;
            Assert.IsFalse(NetworkSerializer.TryDeserializeMessage(badLength, out decoded));
        }

        [Test]
        public void RoomStateSerializerRoundTripsPlayersAndHost()
        {
            RoomState state = new RoomState
            {
                Room = new RoomInfo
                {
                    RoomId = "ROOM01",
                    HostName = "HOST",
                    HostClientId = 1,
                    PlayerCount = 2,
                    MaxPlayers = 2,
                    Started = true
                },
                Players = new[]
                {
                    new RoomPlayer { ClientId = 1, PlayerName = "HOST", TeamIndex = 0, Ready = true },
                    new RoomPlayer { ClientId = 2, PlayerName = "GUEST", TeamIndex = 1, Ready = false }
                }
            };

            byte[] payload = NetworkSerializer.SerializeRoomState(state);
            RoomState decoded;
            Assert.IsTrue(NetworkSerializer.TryDeserializeRoomState(payload, out decoded));
            Assert.AreEqual("ROOM01", decoded.Room.RoomId);
            Assert.AreEqual(1, decoded.Room.HostClientId);
            Assert.AreEqual(2, decoded.Players.Length);
            Assert.AreEqual("HOST", decoded.Players[0].PlayerName);
            Assert.IsTrue(decoded.Players[0].Ready);
            Assert.AreEqual("GUEST", decoded.Players[1].PlayerName);
            Assert.IsFalse(decoded.Players[1].Ready);

            Assert.IsFalse(NetworkSerializer.TryDeserializeRoomState(null, out decoded));
            Assert.IsFalse(NetworkSerializer.TryDeserializeRoomState(new byte[] { 1, 2, 3 }, out decoded));
        }

        [Test]
        public void TcpTransportConnectsExchangesPingsAndReconnects()
        {
            using (TcpNetworkTransport server = new TcpNetworkTransport())
            {
                Assert.IsTrue(server.StartServer(0));
                Assert.Greater(server.Port, 0);

                using (TcpNetworkTransport client = new TcpNetworkTransport())
                {
                    NetworkMessage? serverReceived = null;
                    NetworkMessage? clientReceived = null;
                    int assignedId = 0;
                    bool idAssigned = false;
                    server.MessageReceived += delegate(NetworkMessage message)
                    {
                        if (message.Type == NetworkMessageType.CreateRoom)
                        {
                            serverReceived = message;
                        }
                    };
                    client.MessageReceived += delegate(NetworkMessage message)
                    {
                        if (message.Type == NetworkMessageType.RoomCreated)
                        {
                            clientReceived = message;
                        }
                    };
                    client.ClientIdAssigned += delegate(int clientId)
                    {
                        assignedId = clientId;
                        idAssigned = true;
                    };

                    Assert.IsTrue(client.Connect("127.0.0.1", server.Port, "session-token"));
                    TickTcp(server, client, 100, delegate
                    {
                        return client.State == NetworkConnectionState.Connected && idAssigned;
                    });

                    Assert.AreEqual(NetworkConnectionState.Connected, client.State);
                    Assert.IsTrue(idAssigned);
                    Assert.AreEqual(1, assignedId);
                    Assert.AreEqual(assignedId, client.ClientId);

                    Assert.IsTrue(client.Send(new NetworkMessage
                    {
                        Type = NetworkMessageType.CreateRoom,
                        SenderId = client.ClientId,
                        Payload = NetworkSerializer.SerializeLobbyRequest("HOST", 2),
                        Timestamp = client.ServerTime
                    }));
                    TickTcp(server, client, 100, delegate { return serverReceived.HasValue; });
                    Assert.IsTrue(serverReceived.HasValue);
                    Assert.AreEqual(assignedId, serverReceived.Value.SenderId);
                    Assert.AreEqual(NetworkMessageType.CreateRoom, serverReceived.Value.Type);

                    RoomInfo room = new RoomInfo
                    {
                        RoomId = "ROOM01",
                        HostName = "HOST",
                        HostClientId = assignedId,
                        PlayerCount = 1,
                        MaxPlayers = 2
                    };
                    Assert.IsTrue(server.SendTo(assignedId, new NetworkMessage
                    {
                        Type = NetworkMessageType.RoomCreated,
                        TargetId = assignedId,
                        RoomId = room.RoomId,
                        Payload = NetworkSerializer.SerializeRoomInfo(room)
                    }));
                    TickTcp(server, client, 100, delegate { return clientReceived.HasValue; });
                    Assert.IsTrue(clientReceived.HasValue);
                    Assert.AreEqual(NetworkMessageType.RoomCreated, clientReceived.Value.Type);

                    TickTcp(server, client, 30, delegate { return client.PingMs >= 0; });
                    Assert.GreaterOrEqual(client.PingMs, 0);

                    int firstAssignedId = assignedId;
                    client.Disconnect();
                    client.Tick(0.1f);
                    Assert.AreEqual(NetworkConnectionState.Disconnected, client.State);

                    Assert.IsTrue(client.Connect("127.0.0.1", server.Port, "session-token-2"));
                    TickTcp(server, client, 100, delegate
                    {
                        return client.State == NetworkConnectionState.Connected && client.ClientId > assignedId;
                    });
                    Assert.AreEqual(NetworkConnectionState.Connected, client.State);
                    Assert.Greater(client.ClientId, firstAssignedId);
                }
            }
        }

        [Test]
        public void TcpLobbyHostAndGuestReachReadyAndStartMatch()
        {
            using (TcpNetworkTransport serverTransport = new TcpNetworkTransport(2))
            {
                Assert.IsTrue(serverTransport.StartServer(0));
                NetworkLobbyServer server = new NetworkLobbyServer(serverTransport);
                RoomState hostState = server.CreateRoomForHost("HOST", 2, 1);
                RoomState? started = null;
                server.MatchStarted += delegate(RoomState state) { started = state; };

                using (TcpNetworkTransport clientTransport = new TcpNetworkTransport())
                {
                    NetworkLobbyClient guest = new NetworkLobbyClient("GUEST", clientTransport);
                    Assert.IsTrue(clientTransport.Connect("127.0.0.1", serverTransport.Port, "guest-token"));
                    TickTcp(serverTransport, clientTransport, 100, delegate
                    {
                        return clientTransport.State == NetworkConnectionState.Connected && clientTransport.ClientId > 0;
                    });

                    Assert.AreEqual(NetworkConnectionState.Connected, clientTransport.State);
                    guest.JoinRoom(hostState.Room.RoomId);
                    TickTcp(serverTransport, clientTransport, 100, delegate
                    {
                        return guest.RoomState.HasValue && guest.RoomState.Value.Players.Length == 2;
                    });
                    Assert.IsTrue(guest.RoomState.HasValue);
                    Assert.AreEqual(2, guest.RoomState.Value.Players.Length);
                    Assert.AreEqual(1, guest.RoomState.Value.Players[1].TeamIndex);

                    guest.SetReady(true);
                    TickTcp(serverTransport, clientTransport, 100, delegate { return guest.IsReady; });
                    Assert.IsTrue(guest.IsReady);

                    Assert.IsTrue(server.SetReadyForHost(1, true));
                    Assert.IsTrue(server.StartMatchForHost(1));
                    TickTcp(serverTransport, clientTransport, 100, delegate
                    {
                        return started.HasValue && guest.RoomState.HasValue && guest.RoomState.Value.Room.Started;
                    });

                    Assert.IsTrue(started.HasValue);
                    Assert.IsTrue(started.Value.Room.Started);
                    Assert.AreEqual(2, started.Value.Players.Length);
                    Assert.IsTrue(started.Value.Players[0].Ready);
                    Assert.IsTrue(started.Value.Players[1].Ready);
                    Assert.IsTrue(guest.RoomState.Value.Room.Started);
                }
            }
        }

        private static void TickTcp(
            TcpNetworkTransport server,
            TcpNetworkTransport client,
            int maxSteps,
            Func<bool> done)
        {
            for (int step = 0; step < maxSteps; step++)
            {
                server.Tick(0.02f);
                client.Tick(0.02f);
                System.Threading.Thread.Sleep(1);
                if (done())
                {
                    return;
                }
            }
        }

        [Test]
        public void OnlineCoordinatorHostsAndSynchronizesRealMatch()
        {
            OnlineMatchCoordinator host = new OnlineMatchCoordinator();
            Assert.IsTrue(host.StartHost(0, "HOST", 2));
            Assert.Greater(host.Port, 0);
            RoomState hostRoom = host.RoomState.Value;

            OnlineMatchCoordinator guest = new OnlineMatchCoordinator();
            Assert.IsTrue(guest.Join("127.0.0.1", host.Port, "GUEST", hostRoom.Room.RoomId));
            TickOnline(host, guest, 200, delegate
            {
                return guest.RoomState.HasValue && guest.RoomState.Value.Players.Length == 2;
            });
            Assert.IsTrue(guest.RoomState.HasValue);
            Assert.AreEqual(2, guest.RoomState.Value.Players.Length);

            guest.SimulateDisconnect();
            TickOnline(host, guest, 200, delegate
            {
                return guest.IsConnected && guest.JoinedRoom &&
                       guest.RoomState.HasValue && guest.RoomState.Value.Players.Length == 2;
            });
            Assert.IsTrue(guest.IsConnected);
            Assert.IsTrue(guest.JoinedRoom);
            Assert.IsTrue(guest.RoomState.HasValue);
            Assert.AreEqual(2, guest.RoomState.Value.Players.Length);

            host.SetReady(true);
            guest.SetReady(true);
            TickOnline(host, guest, 100, delegate { return host.IsReady && guest.IsReady; });
            Assert.IsTrue(host.IsReady);
            Assert.IsTrue(guest.IsReady);

            host.StartMatch();
            TickOnline(host, guest, 200, delegate { return host.HasStarted && guest.HasStarted; });
            Assert.IsTrue(host.HasStarted);
            Assert.IsTrue(guest.HasStarted);
            Assert.IsTrue(guest.RoomState.Value.Room.Started);

            GameObject hostBallObject = CreateBall(out Ball hostBall);
            GameObject hostEngineObject = new GameObject("HostMatchEngine");
            MatchEngine hostEngine = hostEngineObject.AddComponent<MatchEngine>();
            hostEngine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = 0,
                Settings = new MatchSettings()
            }, hostBall);
            hostEngine.SetNetworkSimulated(true);
            Assert.IsTrue(host.AttachMatchServer(hostEngine, hostBall));

            GameObject guestBallObject = CreateBall(out Ball guestBall);
            GameObject guestEngineObject = new GameObject("GuestMatchEngine");
            MatchEngine guestEngine = guestEngineObject.AddComponent<MatchEngine>();
            guestEngine.Initialize(new MatchConfig
            {
                Home = TeamCatalog.Get(0),
                Away = TeamCatalog.Get(1),
                UserTeamIndex = 1,
                Settings = new MatchSettings()
            }, guestBall);
            guestEngine.SetNetworkSimulated(true);
            guestEngine.StartMatch();
            Assert.IsTrue(guest.AttachMatchClient(guestEngine));

            TickOnline(host, guest, 200, delegate
            {
                return hostEngine.Phase == MatchPhase.InPlay &&
                       Vector3.Distance(hostEngine.Ball.Position, guestEngine.Ball.Position) < 0.1f;
            });
            Assert.AreEqual(hostEngine.Score[0], guestEngine.Score[0]);
            Assert.Less(Vector3.Distance(hostEngine.Ball.Position, guestEngine.Ball.Position), 0.1f);

            PlayerAgent controlled = hostEngine.GetNetworkControlledPlayer(1);
            Assert.IsNotNull(controlled);
            Vector3 start = controlled.Position;
            guest.SendInput(Vector3.forward, true, NetworkAction.None);
            TickOnline(host, guest, 80, delegate { return controlled.Position.z > start.z + 0.05f; });
            Assert.Greater(controlled.Position.z, start.z + 0.05f);

            guest.Leave();
            host.Tick(0.1f);
            TickOnline(host, guest, 80, delegate
            {
                return host.RoomState.HasValue && host.RoomState.Value.Players.Length == 1;
            });
            Assert.IsTrue(host.RoomState.HasValue);
            Assert.AreEqual(1, host.RoomState.Value.Players.Length);

            host.Leave();
            guest.Leave();
            UnityEngine.Object.DestroyImmediate(hostEngineObject);
            UnityEngine.Object.DestroyImmediate(guestEngineObject);
            UnityEngine.Object.DestroyImmediate(hostBallObject);
            UnityEngine.Object.DestroyImmediate(guestBallObject);
        }

        private static void TickOnline(
            OnlineMatchCoordinator host,
            OnlineMatchCoordinator guest,
            int maxSteps,
            Func<bool> done)
        {
            for (int step = 0; step < maxSteps; step++)
            {
                host.Tick(0.02f);
                guest.Tick(0.02f);
                System.Threading.Thread.Sleep(1);
                if (done())
                {
                    return;
                }
            }
        }

        private static NetworkMessage? FindMessage(
            NetworkTestTransport transport,
            NetworkMessageType type,
            int targetId)
        {
            for (int i = transport.Sent.Count - 1; i >= 0; i--)
            {
                NetworkMessage message = transport.Sent[i];
                if (message.Type == type && message.TargetId == targetId)
                {
                    return message;
                }
            }

            return null;
        }

        private static MatchSnapshot CreateSnapshot(int playerCount)
        {
            NetworkPlayerSnapshot[] players = new NetworkPlayerSnapshot[playerCount];
            for (int i = 0; i < playerCount; i++)
            {
                players[i] = new NetworkPlayerSnapshot
                {
                    PlayerIndex = i,
                    Position = new Vector3(1f + i, 0f, 2f),
                    Rotation = Quaternion.identity,
                    Speed = 3f,
                    Active = true,
                    HasBall = i == 0
                };
            }

            return new MatchSnapshot
            {
                Frame = 9,
                ServerTime = 12.5,
                HomeScore = 2,
                AwayScore = 1,
                MatchMinutes = 34.5f,
                Half = 1,
                Phase = 2,
                Ball = new NetworkBallSnapshot
                {
                    Position = new Vector3(0.5f, 0.11f, -0.25f),
                    Velocity = new Vector3(3f, 0.5f, 1f),
                    Spin = new Vector3(0f, 4f, 0f)
                },
                Players = players,
                ShotCharge = 0.25f
            };
        }

        private static GameObject CreateBall(out Ball ball)
        {
            GameObject ballObject = new GameObject("Ball");
            ballObject.AddComponent<Rigidbody>();
            ballObject.AddComponent<SphereCollider>();
            ballObject.AddComponent<MeshFilter>();
            ballObject.AddComponent<MeshRenderer>();
            ball = ballObject.AddComponent<Ball>();
            ball.Configure();
            return ballObject;
        }
    }

    internal sealed class NetworkTestTransport : INetworkTransport
    {
        public bool IsServer { get; private set; }
        public int ClientId { get; set; }
        public NetworkConnectionState State { get; private set; } = NetworkConnectionState.Offline;
        public double ServerTime { get; private set; }
        public int PingMs => 0;
        public List<NetworkMessage> Sent { get; } = new List<NetworkMessage>();

        public event Action<NetworkMessage> MessageReceived;
        public event Action<NetworkConnectionState> StateChanged;
        public event Action<int> ClientIdAssigned;
        public event Action<int> ClientDisconnected;

        public bool StartServer(int port)
        {
            IsServer = true;
            State = NetworkConnectionState.Connected;
            StateChanged?.Invoke(State);
            return true;
        }

        public bool Connect(string address, int port, string sessionToken)
        {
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

            Sent.Add(message);
            return true;
        }

        public bool SendTo(int clientId, NetworkMessage message)
        {
            if (State != NetworkConnectionState.Connected)
            {
                return false;
            }

            message.TargetId = clientId;
            Sent.Add(message);
            return true;
        }

        public void Tick(float deltaTime)
        {
            ServerTime += deltaTime;
        }

        public void Receive(NetworkMessage message)
        {
            MessageReceived?.Invoke(message);
        }
    }
}
