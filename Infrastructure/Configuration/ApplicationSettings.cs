using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Infrastructure.Configuration
{
    public sealed record ApplicationSettings
    {
        public string DefaultHost { get; init; } = "192.168.50.57";
        public int DefaultPort { get; init; } = 60000;
        public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(5);
        public TimeSpan CommandTimeout { get; init; } = TimeSpan.FromSeconds(5);
        public TimeSpan BusinessInactivityTimeout { get; init; } = TimeSpan.FromMinutes(1);//
        public TimeSpan KeepAliveInactivityInterval { get; init; } = TimeSpan.FromSeconds(10);
        public TimeSpan KeepAliveResponseTimeout { get; init; } = TimeSpan.FromSeconds(4);
        public TimeSpan MaintenanceCheckInterval { get; init; } = TimeSpan.FromSeconds(1);
        public ControllerProfile ControllerProfile { get; init; } = ControllerProfile.Default;
        public int CommunicationStartRevision { get; init; } = 4;
        public int TighteningResultRevision { get; init; } = 1;
        public bool EnableAutomaticReconnect { get; init; } = true;
        public int MaximumReconnectAttempts { get; init; } = 0;
        public TimeSpan MaximumReconnectDelay { get; init; } = TimeSpan.FromSeconds(10);
        public bool RestoreSelectedProgramAfterReconnect { get; init; }
    }
}
