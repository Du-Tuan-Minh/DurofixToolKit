using System.Buffers.Text;

namespace DurofixToolKit.Infrastructure.Protocol.Core
{
    public sealed record OpenProtocolHeader(
    int Length,
    int Mid,
    int Revision,
    bool? NoAck,
    int? StationId,
    int? SpindleId,
    int? SequenceNumber,
    int? MessagePartCount,
    int? MessagePartNumber,
    bool RevisionIsBlank = false)
    {
        public const int Size = 20;

        public static OpenProtocolHeader Create(
            int mid,
            int revision = 1,
            bool? noAck = null,
            int? stationId = null,
            int? spindleId = null,
            int? sequenceNumber = null,
            int? messagePartCount = null,
            int? messagePartNumber = null,
            bool revisionIsBlank = false) =>
            new OpenProtocolHeader(
                Size,
                mid,
                revision,
                noAck,
                stationId,
                spindleId,
                sequenceNumber,
                messagePartCount,
                messagePartNumber,
                revisionIsBlank).Validate();

        public OpenProtocolHeader WithLength(int length) => this with { Length = length };

        public OpenProtocolHeader Validate()
        {
            EnsureRange(Length, Size, 9999, nameof(Length));
            EnsureRange(Mid, 0, 9999, nameof(Mid));
            EnsureRange(Revision, 1, 999, nameof(Revision));
            EnsureNullableRange(StationId, 0, 99, nameof(StationId));
            EnsureNullableRange(SpindleId, 0, 99, nameof(SpindleId));
            EnsureNullableRange(SequenceNumber, 1, 99, nameof(SequenceNumber));
            EnsureNullableRange(MessagePartCount, 1, 9, nameof(MessagePartCount));
            EnsureNullableRange(MessagePartNumber, 1, 9, nameof(MessagePartNumber));

            if (MessagePartCount.HasValue != MessagePartNumber.HasValue)
            {
                throw new OpenProtocolException(
                    "Message part count and message part number must both be set or both be blank.");
            }

            if (MessagePartNumber > MessagePartCount)
            {
                throw new OpenProtocolException("Message part number cannot exceed message part count.");
            }

            if (NoAck == true && SequenceNumber.HasValue)
            {
                throw new OpenProtocolException(
                    "NoAck cannot be combined with sequence-number acknowledgement handling.");
            }

            return this;
        }

        public static OpenProtocolHeader Parse(ReadOnlySpan<byte> source)
        {
            if (source.Length < Size)
            {
                throw new OpenProtocolException($"Open Protocol header requires {Size} bytes.");
            }

            var length = ParseRequiredDigits(source[..4], "Length");
            var mid = ParseRequiredDigits(source.Slice(4, 4), "MID");
            var revisionBytes = source.Slice(8, 3);
            var revisionIsBlank = IsSpaces(revisionBytes);
            var revision = ParseRevision(revisionBytes);
            var noAck = ParseNoAck(source[11]);
            var stationId = ParseOptionalDigits(source.Slice(12, 2), "Station ID", zeroIsBlank: false);
            var spindleId = ParseOptionalDigits(source.Slice(14, 2), "Spindle ID", zeroIsBlank: false);
            var sequence = ParseOptionalDigits(source.Slice(16, 2), "Sequence number", zeroIsBlank: true);
            var partCount = ParseOptionalDigit(source[18], "Message part count");
            var partNumber = ParseOptionalDigit(source[19], "Message part number");

            return new OpenProtocolHeader(
                length,
                mid,
                revision,
                noAck,
                stationId,
                spindleId,
                sequence,
                partCount,
                partNumber,
                revisionIsBlank).Validate();
        }

        private static int ParseRevision(ReadOnlySpan<byte> source)
        {
            if (IsSpaces(source))
            {
                return 1;
            }

            var revision = ParseRequiredDigits(source, "Revision");
            return revision == 0 ? 1 : revision;
        }

        private static bool? ParseNoAck(byte value) => value switch
        {
            (byte)' ' => null,
            (byte)'0' => false,
            (byte)'1' => true,
            _ => throw new OpenProtocolException("NoAck must be blank, 0, or 1.")
        };

        private static int? ParseOptionalDigit(byte value, string fieldName)
        {
            if (value is (byte)' ' or (byte)'0')
            {
                return null;
            }

            if (value is < (byte)'1' or > (byte)'9')
            {
                throw new OpenProtocolException($"{fieldName} must be blank or an ASCII digit from 1 to 9.");
            }

            return value - (byte)'0';
        }

        private static int? ParseOptionalDigits(
            ReadOnlySpan<byte> source,
            string fieldName,
            bool zeroIsBlank)
        {
            if (IsSpaces(source))
            {
                return null;
            }

            var value = ParseRequiredDigits(source, fieldName);
            return zeroIsBlank && value == 0 ? null : value;
        }

        private static int ParseRequiredDigits(ReadOnlySpan<byte> source, string fieldName)
        {
            foreach (var character in source)
            {
                if (character is < (byte)'0' or > (byte)'9')
                {
                    throw new OpenProtocolException($"{fieldName} must contain only ASCII digits.");
                }
            }

            if (!Utf8Parser.TryParse(source, out int value, out var consumed) || consumed != source.Length)
            {
                throw new OpenProtocolException($"{fieldName} must contain only ASCII digits.");
            }

            return value;
        }

        private static bool IsSpaces(ReadOnlySpan<byte> source)
        {
            foreach (var value in source)
            {
                if (value != (byte)' ')
                {
                    return false;
                }
            }

            return true;
        }

        private static void EnsureRange(int value, int minimum, int maximum, string fieldName)
        {
            if (value < minimum || value > maximum)
            {
                throw new OpenProtocolException(
                    $"{fieldName} must be between {minimum} and {maximum}.");
            }
        }

        private static void EnsureNullableRange(int? value, int minimum, int maximum, string fieldName)
        {
            if (value.HasValue)
            {
                EnsureRange(value.Value, minimum, maximum, fieldName);
            }
        }
    }
}
