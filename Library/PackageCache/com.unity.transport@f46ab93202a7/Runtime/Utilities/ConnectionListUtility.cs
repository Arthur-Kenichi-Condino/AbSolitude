namespace Unity.Networking.Transport.Utilities
{
    /// <summary>
    /// Utility methods for working with an underlying connection list that may or may not exist.
    /// These are used by network layers that optionally sit on top of another layer with its own
    /// connection list (e.g. SimpleConnectionLayer, RelayLayer, WebSocketLayer).
    /// </summary>
    internal static class ConnectionListUtility
    {
        /// <summary>
        /// Tries to open a new connection in the underlying layer. If the underlying connection
        /// list doesn't exist, the connection is considered immediately established.
        /// </summary>
        /// <param name="underlyingConnections">The underlying connection list (may be default).</param>
        /// <param name="endpoint">The endpoint to connect to.</param>
        /// <param name="underlyingConnection">
        /// The connection id in the underlying layer. If default, a new connection will be created.
        /// </param>
        /// <returns>True if the underlying connection is fully established.</returns>
        public static bool TryConnect(ref ConnectionList underlyingConnections, ref NetworkEndpoint endpoint, ref ConnectionId underlyingConnection)
        {
            if (!underlyingConnections.IsCreated)
            {
                underlyingConnection = default;
                return true;
            }

            if (underlyingConnection != default)
            {
                if (underlyingConnections.GetConnectionState(underlyingConnection) == NetworkConnection.State.Connected)
                    return true;
            }
            else
            {
                underlyingConnection = underlyingConnections.StartConnecting(ref endpoint);
            }

            return false;
        }

        /// <summary>
        /// Disconnects a connection in the underlying layer (if it exists and is not already
        /// disconnecting or disconnected).
        /// </summary>
        /// <param name="underlyingConnections">The underlying connection list (may be default).</param>
        /// <param name="connectionId">The connection to disconnect.</param>
        public static void Disconnect(ref ConnectionList underlyingConnections, ref ConnectionId connectionId)
        {
            if (!underlyingConnections.IsCreated)
                return;

            var state = underlyingConnections.GetConnectionState(connectionId);
            if (state != NetworkConnection.State.Disconnecting && state != NetworkConnection.State.Disconnected)
            {
                underlyingConnections.StartDisconnecting(ref connectionId);
            }
        }
    }
}
