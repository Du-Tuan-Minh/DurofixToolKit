namespace DurofixToolKit.Infrastructure.Protocol.Core
{
    public class OpenProtocolException : Exception
    {
        public OpenProtocolException(string message) : base(message)
        {
        }

        public OpenProtocolException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    public sealed class UnsupportedOpenProtocolRevisionException : OpenProtocolException
    {
        public UnsupportedOpenProtocolRevisionException(int mid, int revision)
            : base($"MID {mid:0000} revision {revision:000} is not supported by this codec.")
        {
            Mid = mid;
            Revision = revision;
        }

        public int Mid { get; }

        public int Revision { get; }
    }
}
