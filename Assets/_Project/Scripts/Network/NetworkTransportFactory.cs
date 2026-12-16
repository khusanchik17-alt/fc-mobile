namespace UF.Network
{
    /// <summary>
    /// Registers the production transport. Nothing is registered by default, so the game remains
    /// honestly offline until a real client/server transport is supplied.
    /// </summary>
    public static class NetworkTransportFactory
    {
        private static INetworkTransport registeredTransport;

        public static bool HasRegisteredTransport => registeredTransport != null;

        public static void Register(INetworkTransport transport)
        {
            registeredTransport = transport;
        }

        public static void Reset()
        {
            registeredTransport = null;
        }

        public static INetworkTransport Create()
        {
            return registeredTransport ?? new OfflineNetworkTransport();
        }
    }
}
