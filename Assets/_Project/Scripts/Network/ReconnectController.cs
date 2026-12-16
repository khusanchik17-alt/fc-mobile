using System;

namespace UF.Network
{
    /// <summary>
    /// Connection-loss recovery with bounded exponential backoff. The actual reconnect attempt is
    /// supplied by the transport owner, so this policy works with any server implementation.
    /// </summary>
    public sealed class ReconnectController
    {
        private static readonly float[] Backoff = { 0.5f, 1f, 2f, 4f };
        private readonly Func<bool> reconnectAttempt;
        private readonly int maxAttempts;
        private float timer;
        private bool active;

        public bool IsReconnecting { get; private set; }
        public int AttemptCount { get; private set; }
        public bool GaveUp { get; private set; }

        public event Action<NetworkConnectionState> StateChanged;

        public ReconnectController(Func<bool> reconnectAttempt, int maxAttempts = 4)
        {
            this.reconnectAttempt = reconnectAttempt;
            this.maxAttempts = Math.Max(1, maxAttempts);
        }

        public void Begin()
        {
            active = true;
            IsReconnecting = true;
            GaveUp = false;
            AttemptCount = 0;
            timer = 0f;
            StateChanged?.Invoke(NetworkConnectionState.Reconnecting);
        }

        public void Tick(float deltaTime)
        {
            if (!active)
            {
                return;
            }

            timer -= deltaTime;
            if (timer > 0f)
            {
                return;
            }

            AttemptCount++;
            if (reconnectAttempt != null && reconnectAttempt())
            {
                active = false;
                IsReconnecting = false;
                StateChanged?.Invoke(NetworkConnectionState.Connected);
                return;
            }

            if (AttemptCount >= maxAttempts)
            {
                active = false;
                IsReconnecting = false;
                GaveUp = true;
                StateChanged?.Invoke(NetworkConnectionState.Disconnected);
                return;
            }

            timer = Backoff[Math.Min(AttemptCount - 1, Backoff.Length - 1)];
        }

        public void Cancel()
        {
            active = false;
            IsReconnecting = false;
        }
    }
}
