using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Dtos;
using DurofixToolKit.Application.Mappings;
using DurofixToolKit.Domain.Enums;
using DurofixToolKit.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace DurofixToolKit.Api.Controllers;

[ApiController]
[Route("api/sessions")]
public sealed class SessionsController : ControllerBase
{
    private readonly IToolApplicationService _service;

    public SessionsController(IToolApplicationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ToolSessionDto>>> GetSessions(
        CancellationToken ct)
    {
        var sessions = await _service.GetSessionsAsync(ct);
        return Ok(sessions.Select(ApiMapper.ToDto).ToArray());
    }

    [HttpPost("connect")]
    public async Task<ActionResult<ToolSessionDto>> Connect(
        [FromBody] ConnectRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        var session = await _service.ConnectAsync(endpoint, request.SaveAsDefault, ct);
        return Ok(ApiMapper.ToDto(session));
    }

    [HttpPost("disconnect")]
    public async Task<IActionResult> Disconnect(
        [FromBody] EndpointRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        await _service.DisconnectAsync(endpoint, ct);
        return NoContent();
    }

    [HttpPost("stop")]
    public async Task<IActionResult> Stop(
        [FromBody] EndpointRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        await _service.StopAsync(endpoint, ct);
        return NoContent();
    }

    [HttpPost("select-program")]
    public async Task<IActionResult> SelectProgram(
        [FromBody] SelectProgramRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        if (!Enum.IsDefined(typeof(ProgramKind), request.ProgramKind))
            return BadRequest(new { error = "ProgramKind không hợp lệ." });

        var kind = request.ProgramKind switch
        {
            ProgramKind.Job => ProgramKind.Job,
            ProgramKind.ParameterSet => ProgramKind.ParameterSet,
            _ => throw new ArgumentOutOfRangeException(nameof(request.ProgramKind))
        };

        await _service.SelectProgramAsync(
            endpoint,
            request.ProgramId,
            kind,
            request.SaveAsDefault,
            ct);

        return NoContent();
    }

    [HttpPost("disable-job")]
    public async Task<ActionResult<JobDeselectionDto>> DisableJob(
        [FromBody] EndpointRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        var result = await _service.DisableJobAsync(endpoint, ct);

        return Ok(new JobDeselectionDto(
            result.Outcome.ToString(),
            result.Message,
            result.CommandMid,
            result.ErrorCode));
    }

    [HttpPost("tool-enabled")]
    public async Task<IActionResult> SetToolEnabled(
        [FromBody] ToolEnabledRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        await _service.SetToolEnabledAsync(endpoint, request.Enabled, ct);
        return NoContent();
    }

    [HttpPost("subscription")]
    public async Task<IActionResult> SetSubscription(
        [FromBody] SubscriptionRequest request,
        CancellationToken ct)
    {
        if (!TryCreateEndpoint(request.Host, request.Port, out var endpoint))
            return BadRequest(new { error = "Host hoặc port không hợp lệ." });

        if (request.Revision is not (1 or 999))
            return BadRequest(new { error = "Revision MID 0061 phải là 1 hoặc 999." });

        await _service.SetResultSubscriptionAsync(
            endpoint,
            request.Subscribe,
            request.Revision,
            ct);

        return NoContent();
    }

    private static bool TryCreateEndpoint(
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