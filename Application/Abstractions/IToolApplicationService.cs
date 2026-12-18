using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolApplicationService
    {
        Task<IReadOnlyList<ToolSessionSnapshot>> GetSessionsAsync(CancellationToken ct);
        Task<IReadOnlyList<TighteningResult>> GetResultsAsync(
            ToolEndpoint? endpoint,
            CancellationToken ct);

        Task DisconnectAsync(ToolEndpoint endpoint, CancellationToken ct);

        Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ProgramKind kind,
            CancellationToken ct);

        Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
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

        Task<ToolSessionSnapshot> ConnectAsync(ToolEndpoint endpoint, CancellationToken ct);

        Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ProgramKind kind,
            int jobRevision,
            CancellationToken ct);
    }
}
