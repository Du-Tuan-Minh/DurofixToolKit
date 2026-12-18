using DurofixToolKit.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace DurofixToolKit.Application.Dtos
{
    public sealed record EndpointRequest(
    [property: Required] string Host,
    [property: Range(1, 65535)] int Port);

    public sealed record SelectProgramRequest(
        [property: Required] string Host,
        [property: Range(1, 65535)] int Port,
        [property: Required] string ProgramId,
        [property: EnumDataType(typeof(ProgramKind))] ProgramKind ProgramKind,
        [property: Range(1, 2)] int JobRevision = 1);

    public sealed record ToolEnabledRequest(
        [property: Required] string Host,
        [property: Range(1, 65535)] int Port,
        bool Enabled);

    public sealed record SubscriptionRequest(
        [property: Required] string Host,
        [property: Range(1, 65535)] int Port,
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
