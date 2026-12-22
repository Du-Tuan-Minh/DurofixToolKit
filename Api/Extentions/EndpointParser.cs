using DurofixToolKit.Domain.ValueObjects;
using System.Diagnostics.CodeAnalysis;

namespace DurofixToolKit.Api.Extentions;

internal static class EndpointParser
{
    public static bool TryCreateEndpoint(
        string? host,
        int port,
        [NotNullWhen(true)] out ToolEndpoint? endpoint)
    {
        endpoint = null;

        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535)
            return false;

        endpoint = new ToolEndpoint(host, port);
        return true;
    }
}
