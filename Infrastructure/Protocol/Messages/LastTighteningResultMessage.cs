using DurofixToolKit.Infrastructure.Protocol.Abstractions;

namespace DurofixToolKit.Infrastructure.Protocol.Messages
{
    public sealed record LastTighteningResultMessage(
    int Revision,
    string? CellId,
    string? ChannelId,
    string? ControllerName,
    string Vin,
    string JobId,
    string ParameterSetId,
    int BatchSize,
    int BatchCounter,
    int BatchStatus,
    int TighteningStatus,
    int TorqueStatus,
    int AngleStatus,
    decimal Torque,
    int Angle,
    DateTime ToolTimestamp,
    DateTime ParameterSetChangedAt,
    uint TighteningId) : IOpenProtocolMessage
    {
        public int Mid => 61;
    }
}
