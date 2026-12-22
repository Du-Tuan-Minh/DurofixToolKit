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

        Task<JobDeselectionResult> DisableJobAsync(
            ToolEndpoint endpoint,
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
