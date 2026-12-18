namespace DurofixToolKit.Infrastructure.Protocol.Core
{
    public sealed record OpenProtocolFrame(OpenProtocolHeader Header, ReadOnlyMemory<byte> Data)
    {
        public int Mid => Header.Mid;

        public int Revision => Header.Revision;
    }
}
