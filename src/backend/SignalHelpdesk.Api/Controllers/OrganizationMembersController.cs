using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Organizations.Common;
using SignalHelpdesk.Application.Features.Organizations.CreateMember;
using SignalHelpdesk.Application.Features.Organizations.GetMembers;
using SignalHelpdesk.Application.Features.Organizations.UpdateMemberRole;

namespace SignalHelpdesk.Api.Controllers;

public sealed record UpdateMemberRoleRequest(string Role);

[ApiController]
[Authorize]
[Route("api/v1/organization/members")]
public sealed class OrganizationMembersController(
    IQueryHandler<GetOrganizationMembersQuery, IReadOnlyList<OrganizationMemberDto>> getMembersHandler,
    ICommandHandler<CreateOrganizationMemberCommand, OrganizationMemberDto> createMemberHandler,
    ICommandHandler<UpdateOrganizationMemberRoleCommand, OrganizationMemberDto> updateRoleHandler)
    : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.RequireStaff)]
    [ProducesResponseType<IReadOnlyList<OrganizationMemberDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMembers(CancellationToken cancellationToken)
    {
        var result = await getMembersHandler.HandleAsync(new GetOrganizationMembersQuery(), cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.RequireOrgAdmin)]
    [ProducesResponseType<OrganizationMemberDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMember(
        [FromBody] CreateOrganizationMemberCommand command,
        CancellationToken cancellationToken)
    {
        var result = await createMemberHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/organization/members/{result.Value.MemberId}", result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpPatch("{memberId:guid}/role")]
    [Authorize(Policy = AuthorizationPolicies.RequireOrgAdmin)]
    [ProducesResponseType<OrganizationMemberDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMemberRole(
        Guid memberId,
        [FromBody] UpdateMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateOrganizationMemberRoleCommand(memberId, request.Role);
        var result = await updateRoleHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? Ok(result.Value)
            : result.ToProblemDetails(HttpContext);
    }
}
