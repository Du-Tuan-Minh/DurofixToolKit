using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Protocol.Core;

namespace DurofixToolKit.Infrastructure.Abstractions
{
    public interface IDiagnosticLogService : IAsyncDisposable
    {
        string? LogFilePath { get; }

        void Info(ToolEndpoint endpoint, string message);

        void Error(ToolEndpoint endpoint, string message, Exception? exception = null);

        void Frame(ToolEndpoint endpoint, string direction, OpenProtocolFrame frame, ReadOnlySpan<byte> encoded);
    }
}
