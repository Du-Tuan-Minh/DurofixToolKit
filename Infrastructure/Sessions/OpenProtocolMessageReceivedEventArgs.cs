using DurofixToolKit.Infrastructure.Protocol.Abstractions;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class OpenProtocolMessageReceivedEventArgs(
      IOpenProtocolMessage message,
      DateTimeOffset receivedAt,
      bool isDuplicate,
      long receiveSequence = 0) : EventArgs
    {
        public IOpenProtocolMessage Message { get; } = message;

        public DateTimeOffset ReceivedAt { get; } = receivedAt;

        public bool IsDuplicate { get; } = isDuplicate;

        public long ReceiveSequence { get; } = receiveSequence;
    }
}
