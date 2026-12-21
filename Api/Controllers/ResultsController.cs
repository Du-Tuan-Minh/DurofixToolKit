using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Mappings;
using DurofixToolKit.Domain.Entities;
using DurofixToolKit.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace DurofixToolKit.Api.Controllers;

[ApiController]
[Route("api/results")]
public sealed class ResultsController : ControllerBase
{
    private readonly IToolApplicationService _service;

    public ResultsController(IToolApplicationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TighteningResult>>> GetResults(
        [FromQuery] string? host,
        [FromQuery] int? port,
        CancellationToken ct)
    {
        if ((host is null) != (port is null))
            return BadRequest(new { error = "Để lọc, cần truyền cả host và port." });

        if (host is not null && string.IsNullOrWhiteSpace(host))
            return BadRequest(new { error = "Host không được để trống." });

        if (port.HasValue && port.Value is < 1 or > 65535)
            return BadRequest(new { error = "Port phải nằm trong khoảng 1–65535." });

        ToolEndpoint? endpoint = host is null
            ? null
            : new ToolEndpoint(host, port!.Value);

        var results = await _service.GetResultsAsync(endpoint, ct);
        return Ok(results.Select(ApiMapper.ToDto).ToArray());
    }

    [HttpDelete]
    public IActionResult Clear()
    {
        _service.ClearResults();
        return NoContent();
    }
}
