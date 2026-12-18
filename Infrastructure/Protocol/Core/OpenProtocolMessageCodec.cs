using DurofixToolKit.Infrastructure.Protocol.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Messages;
using System.Globalization;
using System.Text;

namespace DurofixToolKit.Infrastructure.Protocol.Core
{
    public sealed class OpenProtocolMessageCodec
    {
        private static readonly HashSet<int> SupportedTighteningResultRevisions = [1, 999];

        public OpenProtocolFrame CreateFrame(
            IOpenProtocolMessage message,
            int? stationId = null,
            int? spindleId = null,
            int? sequenceNumber = null,
            int? messagePartCount = null,
            int? messagePartNumber = null)
        {
            ArgumentNullException.ThrowIfNull(message);

            var data = SerializeData(message);
            bool? noAck = message switch
            {
                LastTighteningResultSubscribeMessage { NoAck: true } => true,
                _ => null
            };
            var blankRevision = message switch
            {
                SelectParameterSetMessage => true,
                SelectJobMessage { Revision: 1 } => true,
                CommandAcceptedMessage or CommandErrorMessage => true,
                DisableToolMessage or EnableToolMessage or LastTighteningResultUnsubscribeMessage => true,
                AbortJobMessage or JobOffMessage or KeepAliveMessage => true,
                _ => false
            };
            var header = OpenProtocolHeader.Create(
                message.Mid,
                message.Revision,
                noAck,
                stationId,
                spindleId,
                sequenceNumber,
                messagePartCount,
                messagePartNumber,
                blankRevision);

            return new OpenProtocolFrame(header, data);
        }

        public IOpenProtocolMessage Parse(OpenProtocolFrame frame)
        {
            ArgumentNullException.ThrowIfNull(frame);

            return frame.Mid switch
            {
                1 => ParseCommunicationStart(frame),
                2 => ParseCommunicationStartAcknowledgement(frame),
                3 => ParseNoData<CommunicationStopMessage>(frame, 1, () => new CommunicationStopMessage()),
                4 => ParseCommandError(frame),
                5 => ParseCommandAccepted(frame),
                18 => ParseSelectParameterSet(frame),
                38 => ParseSelectJob(frame),
                42 => ParseNoData<DisableToolMessage>(frame, 1, () => new DisableToolMessage()),
                43 => ParseNoData<EnableToolMessage>(frame, 1, () => new EnableToolMessage()),
                60 => ParseLastTighteningResultSubscribe(frame),
                61 => ParseLastTighteningResult(frame),
                62 => ParseNoData<LastTighteningResultAcknowledgementMessage>(
                    frame, 1, () => new LastTighteningResultAcknowledgementMessage()),
                63 => ParseNoData<LastTighteningResultUnsubscribeMessage>(
                    frame, 1, () => new LastTighteningResultUnsubscribeMessage()),
                127 => ParseNoData<AbortJobMessage>(frame, 1, () => new AbortJobMessage()),
                130 => ParseJobOff(frame),
                9999 => ParseNoData<KeepAliveMessage>(frame, 1, () => new KeepAliveMessage()),
                _ => throw new OpenProtocolException($"MID {frame.Mid:0000} is not supported by this codec.")
            };
        }

        private static ReadOnlyMemory<byte> SerializeData(IOpenProtocolMessage message) => message switch
        {
            CommunicationStartMessage start => SerializeCommunicationStart(start),
            CommunicationStopMessage => ReadOnlyMemory<byte>.Empty,
            CommandErrorMessage error => Ascii($"{ValidateMid(error.FailedMid):0000}{ValidateErrorCode(error.ErrorCode):00}"),
            CommandAcceptedMessage accepted => Ascii($"{ValidateMid(accepted.AcceptedMid):0000}"),
            SelectParameterSetMessage select => Ascii(ValidateDigits(select.ParameterSetId, 3, "Parameter Set ID")),
            SelectJobMessage select => SerializeSelectJob(select),
            DisableToolMessage or EnableToolMessage => ReadOnlyMemory<byte>.Empty,
            LastTighteningResultSubscribeMessage subscribe => SerializeSubscribe(subscribe),
            LastTighteningResultAcknowledgementMessage => ReadOnlyMemory<byte>.Empty,
            LastTighteningResultUnsubscribeMessage => ReadOnlyMemory<byte>.Empty,
            AbortJobMessage => ReadOnlyMemory<byte>.Empty,
            JobOffMessage jobOff => Ascii(jobOff.SetJobOff ? "0" : "1"),
            KeepAliveMessage => ReadOnlyMemory<byte>.Empty,
            CommunicationStartAcknowledgementMessage or LastTighteningResultMessage =>
                throw new OpenProtocolException($"Serialization of controller message MID {message.Mid:0000} is not supported."),
            _ => throw new OpenProtocolException($"Message type {message.GetType().Name} is not supported.")
        };

        private static ReadOnlyMemory<byte> SerializeCommunicationStart(CommunicationStartMessage message)
        {
            EnsureRevision(message.Mid, message.Revision, 1, 2, 3, 4, 5, 6);
            return ReadOnlyMemory<byte>.Empty;
        }

        private static ReadOnlyMemory<byte> SerializeSelectJob(SelectJobMessage message)
        {
            var width = message.Revision switch
            {
                1 => 2,
                2 => 4,
                _ => throw new UnsupportedOpenProtocolRevisionException(message.Mid, message.Revision)
            };

            return Ascii(ValidateDigits(message.JobId, width, "Job ID"));
        }

        private static ReadOnlyMemory<byte> SerializeSubscribe(LastTighteningResultSubscribeMessage message)
        {
            if (!SupportedTighteningResultRevisions.Contains(message.Revision))
            {
                throw new UnsupportedOpenProtocolRevisionException(message.Mid, message.Revision);
            }

            return ReadOnlyMemory<byte>.Empty;
        }

        private static CommunicationStartMessage ParseCommunicationStart(OpenProtocolFrame frame)
        {
            EnsureRevision(frame.Mid, frame.Revision, 1, 2, 3, 4, 5, 6);
            EnsureDataLength(frame, 0);
            return new CommunicationStartMessage(frame.Revision);
        }

        private static CommunicationStartAcknowledgementMessage ParseCommunicationStartAcknowledgement(
            OpenProtocolFrame frame)
        {
            var expectedLength = frame.Revision switch
            {
                1 => 37,
                2 => 42,
                3 => 105,
                4 => 143,
                5 => 153,
                6 => 201,
                _ => throw new UnsupportedOpenProtocolRevisionException(frame.Mid, frame.Revision)
            };
            EnsureDataLength(frame, expectedLength);
            var data = frame.Data.Span;

            EnsureTag(data, 0, "01");
            EnsureTag(data, 6, "02");
            EnsureTag(data, 10, "03");

            return new CommunicationStartAcknowledgementMessage(
                frame.Revision,
                ReadDigitText(data, 2, 4, "Cell ID"),
                ReadDigitText(data, 8, 2, "Channel ID"),
                ReadText(data, 12, 25).TrimEnd(),
                frame.Data.ToArray());
        }

        private static CommandErrorMessage ParseCommandError(OpenProtocolFrame frame)
        {
            EnsureRevision(frame.Mid, frame.Revision, 1);
            EnsureDataLength(frame, 6);
            var data = frame.Data.Span;
            return new CommandErrorMessage(
                ReadDigits(data, 0, 4, "Failed MID"),
                ReadDigits(data, 4, 2, "Error code"));
        }

        private static CommandAcceptedMessage ParseCommandAccepted(OpenProtocolFrame frame)
        {
            EnsureRevision(frame.Mid, frame.Revision, 1);
            EnsureDataLength(frame, 4);
            return new CommandAcceptedMessage(ReadDigits(frame.Data.Span, 0, 4, "Accepted MID"));
        }

        private static SelectParameterSetMessage ParseSelectParameterSet(OpenProtocolFrame frame)
        {
            EnsureRevision(frame.Mid, frame.Revision, 1);
            EnsureDataLength(frame, 3);
            return new SelectParameterSetMessage(ReadDigitText(frame.Data.Span, 0, 3, "Parameter Set ID"));
        }

        private static SelectJobMessage ParseSelectJob(OpenProtocolFrame frame)
        {
            var width = frame.Revision switch
            {
                1 => 2,
                2 => 4,
                _ => throw new UnsupportedOpenProtocolRevisionException(frame.Mid, frame.Revision)
            };

            EnsureDataLength(frame, width);
            return new SelectJobMessage(ReadDigitText(frame.Data.Span, 0, width, "Job ID"), frame.Revision);
        }

        private static LastTighteningResultSubscribeMessage ParseLastTighteningResultSubscribe(
            OpenProtocolFrame frame)
        {
            if (!SupportedTighteningResultRevisions.Contains(frame.Revision))
            {
                throw new UnsupportedOpenProtocolRevisionException(frame.Mid, frame.Revision);
            }

            EnsureDataLength(frame, 0);
            return new LastTighteningResultSubscribeMessage(
                frame.Revision,
                frame.Header.NoAck ?? false);
        }

        private static LastTighteningResultMessage ParseLastTighteningResult(OpenProtocolFrame frame) =>
            frame.Revision switch
            {
                1 => ParseLastTighteningResultRevision1(frame),
                999 => ParseLastTighteningResultRevision999(frame),
                _ => throw new UnsupportedOpenProtocolRevisionException(frame.Mid, frame.Revision)
            };

        private static LastTighteningResultMessage ParseLastTighteningResultRevision1(OpenProtocolFrame frame)
        {
            EnsureDataLength(frame, 211);
            var data = frame.Data.Span;

            var fields = new (int Offset, string Tag)[]
            {
            (0, "01"), (6, "02"), (10, "03"), (37, "04"), (64, "05"), (68, "06"),
            (73, "07"), (79, "08"), (85, "09"), (88, "10"), (91, "11"), (94, "12"),
            (102, "13"), (110, "14"), (118, "15"), (126, "16"), (133, "17"),
            (140, "18"), (147, "19"), (154, "20"), (175, "21"), (196, "22"), (199, "23")
            };

            foreach (var (offset, tag) in fields)
            {
                EnsureTag(data, offset, tag);
            }

            return new LastTighteningResultMessage(
                frame.Revision,
                ReadText(data, 2, 4),
                ReadText(data, 8, 2),
                ReadText(data, 12, 25).TrimEnd(),
                ReadText(data, 39, 25).TrimEnd(),
                ReadDigitText(data, 66, 2, "Job ID"),
                ReadDigitText(data, 70, 3, "Parameter Set ID"),
                ReadDigits(data, 75, 4, "Batch size"),
                ReadDigits(data, 81, 4, "Batch counter"),
                ReadDigits(data, 198, 1, "Batch status"),
                ReadDigits(data, 87, 1, "Tightening status"),
                ReadDigits(data, 90, 1, "Torque status"),
                ReadDigits(data, 93, 1, "Angle status"),
                ReadDigits(data, 120, 6, "Torque") / 100m,
                ReadDigits(data, 149, 5, "Angle"),
                ReadTimestamp(data, 156, "Tool timestamp"),
                ReadTimestamp(data, 177, "Parameter Set changed timestamp"),
                ReadUInt32(data, 201, 10, "Tightening ID"));
        }

        private static LastTighteningResultMessage ParseLastTighteningResultRevision999(OpenProtocolFrame frame)
        {
            EnsureDataLength(frame, 101);
            var data = frame.Data.Span;

            return new LastTighteningResultMessage(
                frame.Revision,
                null,
                null,
                null,
                ReadText(data, 0, 25).TrimEnd(),
                ReadDigitText(data, 25, 2, "Job ID"),
                ReadDigitText(data, 27, 3, "Parameter Set ID"),
                ReadDigits(data, 30, 4, "Batch size"),
                ReadDigits(data, 34, 4, "Batch counter"),
                ReadDigits(data, 38, 1, "Batch status"),
                ReadDigits(data, 39, 1, "Tightening status"),
                ReadDigits(data, 40, 1, "Torque status"),
                ReadDigits(data, 41, 1, "Angle status"),
                ReadDigits(data, 42, 6, "Torque") / 100m,
                ReadDigits(data, 48, 5, "Angle"),
                ReadTimestamp(data, 53, "Tool timestamp"),
                ReadTimestamp(data, 72, "Parameter Set changed timestamp"),
                ReadUInt32(data, 91, 10, "Tightening ID"));
        }

        private static JobOffMessage ParseJobOff(OpenProtocolFrame frame)
        {
            EnsureRevision(frame.Mid, frame.Revision, 1);
            EnsureDataLength(frame, 1);
            return frame.Data.Span[0] switch
            {
                (byte)'0' => new JobOffMessage(true),
                (byte)'1' => new JobOffMessage(false),
                _ => throw new OpenProtocolException("MID 0130 data must be 0 (set Job off) or 1 (reset Job off).")
            };
        }

        private static T ParseNoData<T>(OpenProtocolFrame frame, int revision, Func<T> factory)
            where T : IOpenProtocolMessage
        {
            EnsureRevision(frame.Mid, frame.Revision, revision);
            EnsureDataLength(frame, 0);
            return factory();
        }

        private static void EnsureRevision(int mid, int revision, params int[] supported)
        {
            if (!supported.Contains(revision))
            {
                throw new UnsupportedOpenProtocolRevisionException(mid, revision);
            }
        }

        private static void EnsureDataLength(OpenProtocolFrame frame, int expected)
        {
            if (frame.Data.Length != expected)
            {
                throw new OpenProtocolException(
                    $"MID {frame.Mid:0000} revision {frame.Revision:000} requires {expected} data bytes, " +
                    $"but received {frame.Data.Length}.");
            }
        }

        private static void EnsureTag(ReadOnlySpan<byte> data, int offset, string expected)
        {
            var actual = ReadText(data, offset, 2);
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                throw new OpenProtocolException(
                    $"Expected parameter tag {expected} at data offset {offset}, received '{actual}'.");
            }
        }

        private static int ReadDigits(ReadOnlySpan<byte> data, int offset, int length, string fieldName)
        {
            var text = ReadDigitText(data, offset, length, fieldName);
            return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        }

        private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset, int length, string fieldName)
        {
            var text = ReadDigitText(data, offset, length, fieldName);
            return uint.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        }

        private static string ReadDigitText(ReadOnlySpan<byte> data, int offset, int length, string fieldName)
        {
            var value = Slice(data, offset, length, fieldName);
            foreach (var character in value)
            {
                if (character is < (byte)'0' or > (byte)'9')
                {
                    throw new OpenProtocolException($"{fieldName} must contain only ASCII digits.");
                }
            }

            return Encoding.ASCII.GetString(value);
        }

        private static string ReadText(ReadOnlySpan<byte> data, int offset, int length) =>
            Encoding.ASCII.GetString(Slice(data, offset, length, "Text field"));

        private static DateTime ReadTimestamp(ReadOnlySpan<byte> data, int offset, string fieldName)
        {
            var value = ReadText(data, offset, 19);
            if (!DateTime.TryParseExact(
                    value,
                    "yyyy-MM-dd:HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var timestamp))
            {
                throw new OpenProtocolException($"{fieldName} '{value}' is invalid.");
            }

            return DateTime.SpecifyKind(timestamp, DateTimeKind.Unspecified);
        }

        private static ReadOnlySpan<byte> Slice(
            ReadOnlySpan<byte> data,
            int offset,
            int length,
            string fieldName)
        {
            if (offset < 0 || length < 0 || offset > data.Length - length)
            {
                throw new OpenProtocolException($"{fieldName} exceeds the message data boundary.");
            }

            return data.Slice(offset, length);
        }

        private static string ValidateDigits(string value, int length, string fieldName)
        {
            if (value.Length != length || value.Any(character => character is < '0' or > '9'))
            {
                throw new OpenProtocolException($"{fieldName} must contain exactly {length} ASCII digits.");
            }

            return value;
        }

        private static int ValidateMid(int mid)
        {
            if (mid is < 0 or > 9999)
            {
                throw new OpenProtocolException("MID must be between 0000 and 9999.");
            }

            return mid;
        }

        private static int ValidateErrorCode(int errorCode)
        {
            if (errorCode is < 0 or > 99)
            {
                throw new OpenProtocolException("Error code must be between 00 and 99.");
            }

            return errorCode;
        }

        private static ReadOnlyMemory<byte> Ascii(string value) => Encoding.ASCII.GetBytes(value);
    }

}
