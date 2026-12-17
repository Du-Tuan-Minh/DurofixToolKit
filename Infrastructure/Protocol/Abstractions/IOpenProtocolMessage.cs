namespace DurofixToolKit.Infrastructure.Protocol.Abstractions
{
    public interface IOpenProtocolMessage
    {
        int Mid { get; }

        int Revision { get; }
    }
}
