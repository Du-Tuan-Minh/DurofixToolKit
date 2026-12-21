using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolSessionOperations
    {
        Task<IReadOnlyList<ToolSessionSnapshot>> GetSessionsAsync(CancellationToken ct);
        Task<IReadOnlyList<TighteningResult>> GetResultsAsync(
            ToolEndpoint? endpoint,
            CancellationToken ct);

        void ClearResults();

        Task StartAsync(
            ToolEndpoint endpoint,
            bool subscribeToResults,
            bool resetBusinessTimeout,
            CancellationToken ct);

        Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ControllerProfile profile,
            CancellationToken ct);

        Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
            ControllerProfile profile,
            CancellationToken ct);

        Task SetToolEnabledAsync(
            ToolEndpoint endpoint,
            bool enabled,
            CancellationToken ct);

        Task SetResultSubscriptionAsync(
            ToolEndpoint endpoint,
            bool subscribe,
            int revision,
            CancellationToken ct);

        Task StopAsync(ToolEndpoint endpoint, CancellationToken ct);

        Task RemoveAsync(ToolEndpoint endpoint, CancellationToken ct);
    }
}
