using DurofixToolKit.Application.Dtos;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Application.Abstractions
{
    public interface IToolApplicationService
    {
        SettingsDto GetSettings();

        SettingsDto UpdateSettings(UpdateSettingsRequest request);

        Task<IReadOnlyList<ToolSessionSnapshot>> GetSessionsAsync(CancellationToken ct);
        Task<IReadOnlyList<TighteningResult>> GetResultsAsync(
            ToolEndpoint? endpoint,
            CancellationToken ct);

        void ClearResults();

        Task DisconnectAsync(ToolEndpoint endpoint, CancellationToken ct);

        Task StopAsync(ToolEndpoint endpoint, CancellationToken ct);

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

        Task<ToolSessionSnapshot> ConnectAsync(
            ToolEndpoint endpoint,
            bool saveAsDefault,
            CancellationToken ct);

        Task SelectProgramAsync(
            ToolEndpoint endpoint,
            string programId,
            ProgramKind kind,
            bool saveAsDefault,
            CancellationToken ct);
    }
}
