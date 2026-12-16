using System;
using System.Threading;
using UF.Network;
using UF.Server;

namespace UF.Server
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            int port = 7777;
            if (args.Length > 0 && (!int.TryParse(args[0], out port) || port < 0 || port > 65535))
            {
                Console.Error.WriteLine("Usage: UltimateFootballServer [port]");
                return 2;
            }

            using (TcpNetworkTransport transport = new TcpNetworkTransport())
            {
                if (!transport.StartServer(port))
                {
                    Console.Error.WriteLine("SERVER START FAILED: could not listen on port " + port);
                    return 1;
                }

                NetworkLobbyServer lobby = new NetworkLobbyServer(transport);
                RelayMatchServer relay = new RelayMatchServer(transport, lobby);
                lobby.RoomCreated += delegate(RoomInfo room)
                {
                    Console.WriteLine("[lobby] room created " + room.RoomId + " host=" + room.HostClientId);
                };
                lobby.MatchStarted += delegate(RoomState state)
                {
                    Console.WriteLine("[match] started " + state.Room.RoomId + " players=" + state.Players.Length);
                };
                lobby.LobbyError += delegate(int clientId, string message)
                {
                    Console.WriteLine("[lobby] client " + clientId + " error " + message);
                };
                transport.ClientDisconnected += delegate(int clientId)
                {
                    Console.WriteLine("[lobby] client disconnected " + clientId);
                };

                Console.WriteLine("ULTIMATE FOOTBALL SERVER listening on " + transport.Port);
                while (true)
                {
                    transport.Tick(1f / 60f);
                    Thread.Sleep(16);
                }
            }
        }
    }
}
