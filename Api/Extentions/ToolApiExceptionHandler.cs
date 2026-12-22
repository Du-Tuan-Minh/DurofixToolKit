using DurofixToolKit.Infrastructure.Sessions;
using Microsoft.AspNetCore.Diagnostics;
using System.Net.Sockets;

namespace DurofixToolKit.Api.Extentions
{
    public sealed class ToolApiExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is OperationCanceledException &&
                httpContext.RequestAborted.IsCancellationRequested)
            {
                return false;
            }

            if (exception is not (
                ArgumentException or
                OperationCanceledException or
                ProgramSelectionException or
                OpenProtocolCommandException or
                OpenProtocolCommandTimeoutException or
                InvalidOperationException or
                IOException or
                SocketException))
            {
                return false;
            }

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(
                new { error = exception.Message },
                cancellationToken);
            return true;
        }
    }
}
