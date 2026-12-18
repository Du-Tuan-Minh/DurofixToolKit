using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;
using System.Globalization;
using System.Text;
using System.Threading.Channels;


namespace DurofixToolKit.Infrastructure.Diagnostics
{
    public sealed class FileDiagnosticLogService : IDiagnosticLogService
    {
        private readonly Channel<string> _lines = Channel.CreateUnbounded<string>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        private readonly Task _writerTask;

        public FileDiagnosticLogService()
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DurofixToolKit",
                "Logs");
            Directory.CreateDirectory(directory);
            LogFilePath = Path.Combine(directory, $"protocol-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            _writerTask = WriteLoopAsync();
            Write("SYSTEM", "-", $"Diagnostic log started | App={Environment.ProcessPath} | PID={Environment.ProcessId}");
        }

        public string LogFilePath { get; }

        public void Info(ToolEndpoint endpoint, string message) => Write("INFO", endpoint.ToString(), message);

        public void Error(ToolEndpoint endpoint, string message, Exception? exception = null) =>
            Write("ERROR", endpoint.ToString(), exception is null ? message : $"{message} | {exception}");

        public void Frame(
            ToolEndpoint endpoint,
            string direction,
            OpenProtocolFrame frame,
            ReadOnlySpan<byte> encoded)
        {
            var header = frame.Header;
            var noAck = header.NoAck switch { true => "1", false => "0", null => "<space>" };
            var ascii = EscapeAscii(encoded);
            var hex = Convert.ToHexString(encoded);
            Write(
                direction,
                endpoint.ToString(),
                $"LEN={header.Length} MID={header.Mid:0000} " +
                $"REV={(header.RevisionIsBlank ? "<space>(effective 001)" : header.Revision.ToString("000", CultureInfo.InvariantCulture))} " +
                $"NOACK={noAck} STATION={Format(header.StationId)} SPINDLE={Format(header.SpindleId)} " +
                $"SEQ={Format(header.SequenceNumber)} PART={Format(header.MessagePartNumber)}/{Format(header.MessagePartCount)} " +
                $"ASCII=\"{ascii}\" HEX={hex}");
        }

        public async ValueTask DisposeAsync()
        {
            Write("SYSTEM", "-", "Diagnostic log stopping");
            _lines.Writer.TryComplete();
            await _writerTask.ConfigureAwait(false);
        }

        private void Write(string level, string endpoint, string message)
        {
            var line = $"{DateTimeOffset.Now:O} [{level}] [{endpoint}] {message}";
            _lines.Writer.TryWrite(line);
        }

        private async Task WriteLoopAsync()
        {
            await using var stream = new FileStream(
                LogFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.ReadWrite,
                bufferSize: 16 * 1024,
                useAsync: true);
            await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
            {
                AutoFlush = true
            };

            await foreach (var line in _lines.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                await writer.WriteLineAsync(line).ConfigureAwait(false);
            }
        }

        private static string EscapeAscii(ReadOnlySpan<byte> bytes)
        {
            var builder = new StringBuilder(bytes.Length + 16);
            foreach (var value in bytes)
            {
                builder.Append(value switch
                {
                    0 => "<NUL>",
                    >= 32 and <= 126 => ((char)value).ToString(CultureInfo.InvariantCulture),
                    _ => $"\\x{value:X2}"
                });
            }
            return builder.ToString();
        }

        private static string Format(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "<space>";
    }
}
