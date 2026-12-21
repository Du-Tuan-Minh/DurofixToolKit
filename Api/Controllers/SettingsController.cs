using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DurofixToolKit.Api.Controllers;

[ApiController]
[Route("api/settings")]
public sealed class SettingsController : ControllerBase
{
    private readonly IToolApplicationService _service;

    public SettingsController(IToolApplicationService service)
    {
        _service = service;
    }

    [HttpGet]
    public ActionResult<SettingsDto> Get() => Ok(_service.GetSettings());

    [HttpPut]
    public ActionResult<SettingsDto> Update(
        [FromBody] UpdateSettingsRequest request)
    {
        if (!Enum.IsDefined(request.ProgramKind))
            return BadRequest(new { error = "ProgramKind không hợp lệ." });

        if (!Enum.IsDefined(request.JobDeselectionStrategy))
            return BadRequest(new { error = "JobDeselectionStrategy không hợp lệ." });

        return Ok(_service.UpdateSettings(request));
    }
}
