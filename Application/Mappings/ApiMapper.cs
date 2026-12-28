using DurofixToolKit.Application.Dtos;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Infrastructure.Configuration;

namespace DurofixToolKit.Application.Mappings
{
    public static class ApiMapper
    {
        public static SettingsDto ToDto(ApplicationSettings settings, string? diagnosticLogPath) => new(
            settings.DefaultHost,
            settings.DefaultPort,
            settings.BusinessInactivityTimeout.TotalMinutes,
            settings.KeepAliveInactivityInterval.TotalSeconds,
            settings.TighteningResultRevision,
            settings.EnableAutomaticReconnect,
            settings.MaximumReconnectAttempts,
            settings.MaximumReconnectDelay.TotalSeconds,
            settings.RestoreSelectedProgramAfterReconnect,
            settings.ControllerProfile.ProgramKind,
            settings.ControllerProfile.JobSelectionRevision,
            settings.ControllerProfile.JobDeselectionStrategy,
            diagnosticLogPath);

        public static ToolSessionDto ToDto(ToolSessionSnapshot session) => new(
                session.Endpoint.Host,
                session.Endpoint.Port,
                session.State.ToString(),
                session.LastError,
                session.PendingCommandMid,
                session.ProtocolLastExchange,
                session.BusinessLastActivity,
                session.LastResultAt,
                session.BusinessTimeoutExpiresAt,
                session.SelectedProgramId,
                session.SelectedProgramKind?.ToString(),
                session.ProgramSelectionState.ToString(),
                session.IsAwaitingKeepAliveResponse,
                session.IsTighteningResultSubscribed,
                session.ReconnectAttemptCount,
                session.NextReconnectAt);

        public static JobDeselectionDto ToDto(JobDeselectionResult result) => new(
            result.Outcome.ToString(),
            result.Message,
            result.CommandMid,
            result.ErrorCode);
    }
}
