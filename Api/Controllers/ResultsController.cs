using DurofixToolKit.Api.Extentions;
using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace DurofixToolKit.Api.Controllers;

[ApiController]
[Route("api/results")]
public sealed class ResultsController : ControllerBase
{
    private readonly IToolSessionOperations _sessionOperations;

    public ResultsController(IToolSessionOperations sessionOperations)
    {
        _sessionOperations = sessionOperations;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TighteningResult>>> GetResults(
        [FromQuery] string? host,
        [FromQuery] int? port,
        CancellationToken ct)
    {
        if ((host is null) != (port is null))
            return BadRequest(new { error = "Để lọc, cần truyền cả host và port." });

        ToolEndpoint? endpoint = null;
        if (host is not null)
        {
            if (string.IsNullOrWhiteSpace(host))
                return BadRequest(new { error = "Host không được để trống." });

            if (!EndpointParser.TryCreateEndpoint(host, port!.Value, out var parsed))
                return BadRequest(new { error = "Port phải nằm trong khoảng 1–65535." });

            endpoint = parsed;
        }

        var results = await _sessionOperations.GetResultsAsync(endpoint, ct);
        return Ok(results);
    }

    [HttpDelete]
    public IActionResult Clear()
    {
        _sessionOperations.ClearResults();
        return NoContent();
    }
}
