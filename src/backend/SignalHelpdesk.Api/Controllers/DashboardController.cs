using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Dashboard;
using SignalHelpdesk.Application.Features.Dashboard.GetDashboardSummary;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.RequireStaff)]
[Route("api/v1/dashboard")]
public sealed class DashboardController(
    IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryDto> getSummaryHandler)
    : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<DashboardSummaryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await getSummaryHandler.HandleAsync(new GetDashboardSummaryQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }
}
