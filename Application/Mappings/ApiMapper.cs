using DurofixToolKit.Application.Dtos;
using DurofixToolKit.Domain.Entities;

namespace DurofixToolKit.Application.Mappings
{
    public static class ApiMapper
    {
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

        public static TighteningResult ToDto(TighteningResult result) => new(
            result.ReceiveSequence,
            result.PcReceivedAt,
            result.ToolTimestamp,
            result.IP,
            result.Port,
            result.ControllerName,
            result.CellId,
            result.ChannelId,
            result.JobId,
            result.ParameterSetId,
            result.TighteningId,
            result.Torque,
            result.Angle,
            result.TighteningStatus,
            result.TorqueStatus,
            result.AngleStatus,
            result.MidRevision,
            result.TorqueUnit);
    }  
}
