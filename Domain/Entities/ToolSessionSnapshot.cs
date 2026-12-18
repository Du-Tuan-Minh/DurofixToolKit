using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;

namespace DurofixToolKit.Domain.Entities
{
    public sealed record ToolSessionSnapshot(
    ToolEndpoint Endpoint,
    ToolSessionState State,
    string? LastError,
    int? PendingCommandMid,
    DateTimeOffset ProtocolLastExchange,    
    DateTimeOffset BusinessLastActivity,
    DateTimeOffset? LastResultAt,
    DateTimeOffset BusinessTimeoutExpiresAt,
    string? SelectedProgramId,
    ProgramKind? SelectedProgramKind,
    ProgramSelectionState ProgramSelectionState,
    bool IsAwaitingKeepAliveResponse,
    bool IsTighteningResultSubscribed,
    int ReconnectAttemptCount,
    DateTimeOffset? NextReconnectAt);
}
