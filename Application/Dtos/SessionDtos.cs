using DurofixToolKit.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DurofixToolKit.Application.Dtos
{
    public sealed record ConnectRequest(
    [param: Required] string Host,
    [param: Range(1, 65535)] int Port,
    bool SaveAsDefault = true);

    public sealed record EndpointRequest(
    [param: Required] string Host,
    [param: Range(1, 65535)] int Port);

    public sealed record SelectProgramRequest(
        [param: Required] string Host,
        [param: Range(1, 65535)] int Port,
        [param: Required] string ProgramId,
        [param: EnumDataType(typeof(ProgramKind))] ProgramKind ProgramKind,
        bool SaveAsDefault = true);

    //public sealed record UpdateSettingsRequest(
    //    double BusinessTimeoutMinutes,
    //    double KeepAliveSeconds,
    //    int TighteningResultRevision,
    //    bool EnableAutomaticReconnect,
    //    int MaximumReconnectAttempts,
    //    double MaximumReconnectDelaySeconds,
    //    bool RestoreSelectedProgramAfterReconnect,
    //    [param: EnumDataType(typeof(ProgramKind))] ProgramKind ProgramKind,
    //    [param: Range(1, 2)] int JobRevision,
    //    [param: EnumDataType(typeof(JobDeselectionStrategyKind))] JobDeselectionStrategyKind JobDeselectionStrategy);

    //public sealed record SettingsDto(
    //    string DefaultHost,
    //    int DefaultPort,
    //    double BusinessTimeoutMinutes,
    //    double KeepAliveSeconds,
    //    int TighteningResultRevision,
    //    bool EnableAutomaticReconnect,
    //    int MaximumReconnectAttempts,
    //    double MaximumReconnectDelaySeconds,
    //    bool RestoreSelectedProgramAfterReconnect,
    //    ProgramKind ProgramKind,
    //    int JobRevision,
    //    JobDeselectionStrategyKind JobDeselectionStrategy,
    //    string? DiagnosticLogPath);

    public sealed record ToolEnabledRequest(
        [param: Required] string Host,
        [param: Range(1, 65535)] int Port,
        bool Enabled);

    public sealed record SubscriptionRequest(
        [param: Required] string Host,
        [param: Range(1, 65535)] int Port,
        bool Subscribe,
        int Revision);

    public sealed record ToolSessionDto(
        string Host,
        int Port,
        string State,
        string? LastError,
        int? PendingCommandMid,
        DateTimeOffset ProtocolLastExchange,
        DateTimeOffset BusinessLastActivity,
        DateTimeOffset? LastResultAt,
        DateTimeOffset BusinessTimeoutExpiresAt,
        string? SelectedProgramId,
        string? SelectedProgramKind,
        string ProgramSelectionState,
        bool IsAwaitingKeepAliveResponse,
        bool IsTighteningResultSubscribed,
        int ReconnectAttemptCount,
        DateTimeOffset? NextReconnectAt);

    public sealed record JobDeselectionDto(
        string Outcome,
        string Message,
        int? CommandMid,
        int? ErrorCode);
}
