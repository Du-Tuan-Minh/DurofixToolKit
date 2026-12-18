using DurofixToolKit.Domain.ValueObjects;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Protocol.Core;

namespace DurofixToolKit.Infrastructure.Diagnostics
{
    public sealed class NullDiagnosticLogService : IDiagnosticLogService
    {
        public static NullDiagnosticLogService Instance { get; } = new();

        public string? LogFilePath => null;
        public void Info(ToolEndpoint endpoint, string message) { }
        public void Error(ToolEndpoint endpoint, string message, Exception? exception = null) { }
        public void Frame(ToolEndpoint endpoint, string direction, OpenProtocolFrame frame, ReadOnlySpan<byte> encoded) { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
