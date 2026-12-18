using DurofixToolKit.Application.Abstractions;

namespace DurofixToolKit.Infrastructure.Configuration
{
    public sealed class InMemorySettingsService : ISettingsService
    {
        private ApplicationSettings _current;

        public InMemorySettingsService(ApplicationSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            Validate(settings);
            _current = settings;
        }

        public event EventHandler? SettingsChanged;

        public ApplicationSettings Current => Volatile.Read(ref _current);

        public void Update(ApplicationSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            Validate(settings);
            Interlocked.Exchange(ref _current, settings);
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        internal static void Validate(ApplicationSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.DefaultHost) || settings.DefaultPort is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(settings), "The default endpoint is invalid.");

            if (settings.MaximumReconnectAttempts < 0 || settings.MaximumReconnectDelay <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(settings), "Reconnect settings are invalid.");

            if (settings.ConnectTimeout <= TimeSpan.Zero ||
                settings.CommandTimeout <= TimeSpan.Zero ||
                settings.BusinessInactivityTimeout <= TimeSpan.Zero ||
                settings.KeepAliveInactivityInterval <= TimeSpan.Zero ||
                settings.KeepAliveResponseTimeout <= TimeSpan.Zero ||
                settings.MaintenanceCheckInterval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(settings),
                    "All timeout and interval values must be greater than zero.");
            }

            if (settings.KeepAliveInactivityInterval + settings.KeepAliveResponseTimeout >=
                TimeSpan.FromSeconds(15))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(settings),
                    "Keepalive inactivity plus response timeout must remain below the controller's 15-second timeout.");
            }
        }
    }
}
