using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.System.GetSystemStatus;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Route("api/v1/system")]
public sealed class SystemController(
    IWebHostEnvironment environment,
    IQueryHandler<GetSystemStatusQuery, SystemStatusDto> getSystemStatusHandler)
    : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<SystemStatusDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var query = new GetSystemStatusQuery(environment.EnvironmentName);
        var result = await getSystemStatusHandler.HandleAsync(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }
}
