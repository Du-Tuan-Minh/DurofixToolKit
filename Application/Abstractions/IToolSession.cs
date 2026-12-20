using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Sessions;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolSession : IAsyncDisposable
    {
        ToolEndpoint Endpoint { get; }

        ToolSessionState State { get; }

        string? LastError { get; }

        int? PendingCommandMid { get; }

        DateTimeOffset ProtocolLastExchange { get; }

        DateTimeOffset BusinessLastActivity { get; }

        DateTimeOffset? LastResultAt { get; }

        DateTimeOffset BusinessTimeoutExpiresAt { get; }

        string? SelectedProgramId { get; }

        ProgramKind? SelectedProgramKind { get; }

        ProgramSelectionState ProgramSelectionState { get; }

        bool IsAwaitingKeepAliveResponse { get; }

        bool IsTighteningResultSubscribed { get; }

        int ReconnectAttemptCount { get; }

        DateTimeOffset? NextReconnectAt { get; }

        event EventHandler<ToolSessionChangedEventArgs>? StateChanged;
        event EventHandler<OpenProtocolMessageReceivedEventArgs>? MessageReceived;

        Task StartAsync(CancellationToken cancellationToken);

        Task StartAsync(
            bool subscribeToTighteningResults,
            bool resetBusinessTimeout,
            CancellationToken cancellationToken);

        Task SelectProgramAsync(
            string programId,
            IProgramSelectionStrategy strategy,
            CancellationToken cancellationToken);

        Task SetToolEnabledAsync(bool enabled, CancellationToken cancellationToken);

        Task SetTighteningResultSubscriptionAsync(
            bool subscribe,
            int revision,
            CancellationToken cancellationToken);

        Task<JobDeselectionResult> DisableJobAsync(
            IJobDeselectionStrategy strategy,
            bool requiresTighteningSubscription,
            CancellationToken cancellationToken);

        Task StopAsync(CancellationToken cancellationToken);
    }
}
