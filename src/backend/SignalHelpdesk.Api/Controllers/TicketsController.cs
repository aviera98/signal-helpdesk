using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Authorization;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Tickets.AddTicketComment;
using SignalHelpdesk.Application.Features.Tickets.AssignTicket;
using SignalHelpdesk.Application.Features.Tickets.ChangeTicketPriority;
using SignalHelpdesk.Application.Features.Tickets.ChangeTicketStatus;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Application.Features.Tickets.CreateTicket;
using SignalHelpdesk.Application.Features.Tickets.GetTicketActivities;
using SignalHelpdesk.Application.Features.Tickets.GetTicketById;
using SignalHelpdesk.Application.Features.Tickets.GetTicketComments;
using SignalHelpdesk.Application.Features.Tickets.GetTickets;
using SignalHelpdesk.Domain.Enums;

namespace SignalHelpdesk.Api.Controllers;

public sealed record ChangeTicketStatusRequest(TicketStatus Status);
public sealed record AssignTicketRequest(Guid? AssignedAgentId);
public sealed record ChangeTicketPriorityRequest(TicketPriority Priority);
public sealed record AddTicketCommentRequest(string Body, bool IsInternal = false);

[ApiController]
[Authorize]
[Route("api/v1/tickets")]
public sealed class TicketsController(
    IQueryHandler<GetTicketsQuery, PagedTicketsResponse> getTicketsHandler,
    ICommandHandler<CreateTicketCommand, TicketDetailDto> createTicketHandler,
    IQueryHandler<GetTicketByIdQuery, TicketDetailDto> getTicketByIdHandler,
    ICommandHandler<ChangeTicketStatusCommand, TicketDetailDto> changeStatusHandler,
    ICommandHandler<AssignTicketCommand, TicketDetailDto> assignTicketHandler,
    ICommandHandler<ChangeTicketPriorityCommand, TicketDetailDto> changePriorityHandler,
    IQueryHandler<GetTicketCommentsQuery, IReadOnlyList<TicketCommentDto>> getCommentsHandler,
    ICommandHandler<AddTicketCommentCommand, TicketCommentDto> addCommentHandler,
    IQueryHandler<GetTicketActivitiesQuery, IReadOnlyList<TicketActivityDto>> getActivitiesHandler)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedTicketsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTickets(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? assignedAgentId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTicketsQuery(status, priority, categoryId, assignedAgentId, search, page, pageSize);
        var result = await getTicketsHandler.HandleAsync(query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPost]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTicket(
        [FromBody] CreateTicketCommand command,
        CancellationToken cancellationToken)
    {
        var result = await createTicketHandler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTicketById), new { ticketId = result.Value.Id }, result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpGet("{ticketId:guid}")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTicketById(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await getTicketByIdHandler.HandleAsync(new GetTicketByIdQuery(ticketId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPatch("{ticketId:guid}/status")]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(
        Guid ticketId,
        [FromBody] ChangeTicketStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await changeStatusHandler.HandleAsync(
            new ChangeTicketStatusCommand(ticketId, request.Status),
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPatch("{ticketId:guid}/assign")]
    [Authorize(Policy = AuthorizationPolicies.RequireStaff)]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(
        Guid ticketId,
        [FromBody] AssignTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await assignTicketHandler.HandleAsync(
            new AssignTicketCommand(ticketId, request.AssignedAgentId),
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPatch("{ticketId:guid}/priority")]
    [Authorize(Policy = AuthorizationPolicies.RequireStaff)]
    [ProducesResponseType<TicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePriority(
        Guid ticketId,
        [FromBody] ChangeTicketPriorityRequest request,
        CancellationToken cancellationToken)
    {
        var result = await changePriorityHandler.HandleAsync(
            new ChangeTicketPriorityCommand(ticketId, request.Priority),
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpGet("{ticketId:guid}/comments")]
    [ProducesResponseType<IReadOnlyList<TicketCommentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetComments(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await getCommentsHandler.HandleAsync(new GetTicketCommentsQuery(ticketId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("{ticketId:guid}/comments")]
    [ProducesResponseType<TicketCommentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddComment(
        Guid ticketId,
        [FromBody] AddTicketCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await addCommentHandler.HandleAsync(
            new AddTicketCommentCommand(ticketId, request.Body, request.IsInternal),
            cancellationToken);
        return result.IsSuccess
            ? Created($"/api/v1/tickets/{ticketId}/comments/{result.Value.Id}", result.Value)
            : result.ToProblemDetails(HttpContext);
    }

    [HttpGet("{ticketId:guid}/activities")]
    [ProducesResponseType<IReadOnlyList<TicketActivityDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivities(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await getActivitiesHandler.HandleAsync(new GetTicketActivitiesQuery(ticketId), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }
}
