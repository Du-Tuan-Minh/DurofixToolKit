using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Sessions;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolSession : IAsyncDisposable
    {
        ToolEndpoint Endpoint { get; }

        ToolSessionSnapshot GetSnapshot();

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
