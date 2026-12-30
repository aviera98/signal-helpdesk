using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.SlaPolicies;
using SignalHelpdesk.Application.Features.SlaPolicies.GetSlaPolicies;
using SignalHelpdesk.Application.Features.SlaPolicies.UpdateSlaPolicies;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/sla-policies")]
public sealed class SlaPoliciesController(
    IQueryHandler<GetSlaPoliciesQuery, IReadOnlyList<SlaPolicyDto>> getPoliciesHandler,
    ICommandHandler<UpdateSlaPoliciesCommand, IReadOnlyList<SlaPolicyDto>> updatePoliciesHandler)
    : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireStaff)]
    [ProducesResponseType<IReadOnlyList<SlaPolicyDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPolicies(CancellationToken cancellationToken)
    {
        var result = await getPoliciesHandler.HandleAsync(new GetSlaPoliciesQuery(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.RequireOrgAdmin)]
    [ProducesResponseType<IReadOnlyList<SlaPolicyDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdatePolicies(
        [FromBody] UpdateSlaPoliciesCommand command,
        CancellationToken cancellationToken)
    {
        var result = await updatePoliciesHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }
}
