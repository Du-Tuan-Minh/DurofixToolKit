namespace DurofixToolKit.Infrastructure.Protocol.Core
{
    public sealed class OpenProtocolStreamDecoder
    {
        public const int DefaultMaximumBufferedBytes = 64 * 1024;
        public const int MaximumAsciiFrameLength = 9999;

        private readonly OpenProtocolFrameCodec _encoder;
        private readonly int _maximumBufferedBytes;
        private byte[] _buffer;
        private int _count;
        private bool _skipOptionalLineFeed;

        public OpenProtocolStreamDecoder(
            OpenProtocolFrameCodec? encoder = null,
            int maximumBufferedBytes = DefaultMaximumBufferedBytes)
        {
            if (maximumBufferedBytes < OpenProtocolHeader.Size + 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumBufferedBytes));
            }

            _encoder = encoder ?? new OpenProtocolFrameCodec();
            _maximumBufferedBytes = maximumBufferedBytes;
            _buffer = new byte[Math.Min(4096, maximumBufferedBytes)];
        }

        public int BufferedByteCount => _count;

        public IReadOnlyList<OpenProtocolFrame> Append(ReadOnlySpan<byte> bytes)
        {
            if (_skipOptionalLineFeed)
            {
                _skipOptionalLineFeed = false;
                if (!bytes.IsEmpty && bytes[0] == (byte)'\n')
                    bytes = bytes[1..];
            }

            if (bytes.IsEmpty)
            {
                return [];
            }

            if (bytes.Length > _maximumBufferedBytes - _count)
            {
                Reset();
                throw new OpenProtocolException(
                    $"Open Protocol receive buffer exceeded {_maximumBufferedBytes} bytes.");
            }

            EnsureCapacity(_count + bytes.Length);
            bytes.CopyTo(_buffer.AsSpan(_count));
            _count += bytes.Length;

            var frames = new List<OpenProtocolFrame>();

            try
            {
                while (TryReadFrame(out var frame))
                {
                    frames.Add(frame!);
                }
            }
            catch
            {
                Reset();
                throw;
            }

            return frames;
        }

        public void Reset()
        {
            Array.Clear(_buffer, 0, _count);
            _count = 0;
            _skipOptionalLineFeed = false;
        }

        private bool TryReadFrame(out OpenProtocolFrame? frame)
        {
            frame = null;

            if (_count < 4)
            {
                return false;
            }

            var declaredLength = ParseDeclaredLength(_buffer.AsSpan(0, 4));
            if (declaredLength is < OpenProtocolHeader.Size or > MaximumAsciiFrameLength)
            {
                throw new OpenProtocolException(
                    $"Declared frame Length {declaredLength} is outside {OpenProtocolHeader.Size}-9999.");
            }

            var encodedLength = checked(declaredLength + 1);
            if (_count < encodedLength)
            {
                return false;
            }

            var terminator = _buffer[declaredLength];
            var isDurofixKeepAliveWithCarriageReturn =
                terminator == (byte)'\r' && ParseMid(_buffer.AsSpan(4, 4)) == 9999;
            if (terminator != OpenProtocolFrameCodec.NullTerminator && !isDurofixKeepAliveWithCarriageReturn)
            {
                throw new OpenProtocolException("Frame is not NUL terminated at the position declared by Length.");
            }

            var consumedLength = encodedLength;
            if (isDurofixKeepAliveWithCarriageReturn)
            {
                var normalized = _buffer.AsSpan(0, encodedLength).ToArray();
                normalized[declaredLength] = OpenProtocolFrameCodec.NullTerminator;
                frame = _encoder.Decode(normalized);
                if (_count > encodedLength && _buffer[encodedLength] == (byte)'\n')
                    consumedLength++;
                else if (_count == encodedLength)
                    _skipOptionalLineFeed = true;
            }
            else
            {
                frame = _encoder.Decode(_buffer.AsSpan(0, encodedLength));
            }

            Consume(consumedLength);
            return true;
        }

        private static int ParseMid(ReadOnlySpan<byte> source)
        {
            var value = 0;
            foreach (var digit in source)
            {
                if (digit is < (byte)'0' or > (byte)'9')
                    return -1;
                value = (value * 10) + digit - (byte)'0';
            }
            return value;
        }

        private static int ParseDeclaredLength(ReadOnlySpan<byte> source)
        {
            var value = 0;
            foreach (var digit in source)
            {
                if (digit is < (byte)'0' or > (byte)'9')
                {
                    throw new OpenProtocolException("Length must contain exactly four ASCII digits.");
                }

                value = (value * 10) + digit - (byte)'0';
            }

            return value;
        }

        private void Consume(int length)
        {
            var remaining = _count - length;
            if (remaining > 0)
            {
                Buffer.BlockCopy(_buffer, length, _buffer, 0, remaining);
            }

            Array.Clear(_buffer, remaining, length);
            _count = remaining;
        }

        private void EnsureCapacity(int required)
        {
            if (required <= _buffer.Length)
            {
                return;
            }

            var newSize = Math.Min(
                _maximumBufferedBytes,
                Math.Max(required, checked(_buffer.Length * 2)));
            Array.Resize(ref _buffer, newSize);
        }
    }
}
