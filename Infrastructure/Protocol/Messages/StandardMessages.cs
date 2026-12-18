using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;

namespace DurofixToolKit.Infrastructure.Protocol.Messages
{
    public sealed record CommunicationStartMessage(int Revision = 1) : IOpenProtocolMessage
    {
        public int Mid => 1;
    }

    public sealed record CommunicationStartAcknowledgementMessage(
        int Revision,
        string CellId,
        string ChannelId,
        string ControllerName,
        ReadOnlyMemory<byte> RawData) : IOpenProtocolMessage
    {
        public int Mid => 2;
    }

    public sealed record CommunicationStopMessage : IOpenProtocolMessage
    {
        public int Mid => 3;

        public int Revision => 1;
    }

    public sealed record CommandErrorMessage(int FailedMid, int ErrorCode) : IOpenProtocolMessage
    {
        public int Mid => 4;

        public int Revision => 1;

        public string Description => OpenProtocolErrorCodes.GetDescription(ErrorCode);
    }

    public sealed record CommandAcceptedMessage(int AcceptedMid) : IOpenProtocolMessage
    {
        public int Mid => 5;

        public int Revision => 1;
    }

    public sealed record SelectParameterSetMessage(string ParameterSetId) : IOpenProtocolMessage
    {
        public int Mid => 18;

        public int Revision => 1;
    }

    public sealed record SelectJobMessage(string JobId, int Revision = 1) : IOpenProtocolMessage
    {
        public int Mid => 38;
    }

    public sealed record DisableToolMessage : IOpenProtocolMessage
    {
        public int Mid => 42;
        public int Revision => 1;
    }

    public sealed record EnableToolMessage : IOpenProtocolMessage
    {
        public int Mid => 43;
        public int Revision => 1;
    }

    public sealed record LastTighteningResultSubscribeMessage(
        int Revision,
        bool NoAck = false) : IOpenProtocolMessage
    {
        public int Mid => 60;
    }

    public sealed record LastTighteningResultAcknowledgementMessage : IOpenProtocolMessage
    {
        public int Mid => 62;

        public int Revision => 1;
    }

    public sealed record LastTighteningResultUnsubscribeMessage : IOpenProtocolMessage
    {
        public int Mid => 63;

        public int Revision => 1;
    }

    public sealed record AbortJobMessage : IOpenProtocolMessage
    {
        public int Mid => 127;

        public int Revision => 1;
    }

    public sealed record JobOffMessage(bool SetJobOff) : IOpenProtocolMessage
    {
        public int Mid => 130;

        public int Revision => 1;
    }

    public sealed record KeepAliveMessage : IOpenProtocolMessage
    {
        public int Mid => 9999;

        public int Revision => 1;
    }
}
