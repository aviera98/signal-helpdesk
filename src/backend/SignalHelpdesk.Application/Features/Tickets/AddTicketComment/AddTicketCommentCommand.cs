using System.Text.Json;
using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.Tickets.AddTicketComment;

public sealed record AddTicketCommentCommand(
    Guid TicketId,
    string Body,
    bool IsInternal) : ICommand<TicketCommentDto>;

internal sealed class AddTicketCommentCommandValidator : AbstractValidator<AddTicketCommentCommand>
{
    public AddTicketCommentCommandValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty().WithErrorCode("Ticket.NotFound");
        RuleFor(x => x.Body)
            .NotEmpty().WithErrorCode("Ticket.CommentBodyRequired")
            .MaximumLength(4000).WithErrorCode("Ticket.CommentBodyTooLong");
    }
}

/// <summary>
/// Adds a public reply or staff-only internal note to a ticket, enforces requester ownership and RBAC,
/// and records immutable audit trail entries. A requester replying to a <c>WaitingOnCustomer</c> ticket
/// automatically transitions it back to <c>InProgress</c>.
/// </summary>
internal sealed class AddTicketCommentCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    ITicketRepository ticketRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AddTicketCommentCommand, TicketCommentDto>
{
    public async Task<Result<TicketCommentDto>> HandleAsync(
        AddTicketCommentCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue || !currentUser.UserId.HasValue)
        {
            return Result.Failure<TicketCommentDto>(OrganizationErrors.TenantNotResolved);
        }

        var ticket = await ticketRepository.GetByIdForCurrentTenantAsync(command.TicketId, cancellationToken);
        if (ticket is null)
        {
            return Result.Failure<TicketCommentDto>(TicketErrors.NotFound);
        }

        var isStaff = TicketMapper.IsStaff(currentUser.Role);
        if (!isStaff && ticket.RequesterId != currentUser.UserId.Value)
        {
            return Result.Failure<TicketCommentDto>(TicketErrors.AccessDenied);
        }

        // Enforce internal note isolation at the application layer in addition to SQL filtering and SignalR rooms.
        if (command.IsInternal && !isStaff)
        {
            return Result.Failure<TicketCommentDto>(TicketErrors.InternalNotesForbidden);
        }

        var utcNow = DateTimeOffset.UtcNow;
        var previousStatus = ticket.Status;

        var comment = TicketComment.Create(
            tenantContext.OrganizationId.Value,
            ticket.Id,
            currentUser.UserId.Value,
            command.Body,
            command.IsInternal,
            utcNow);

        if (!command.IsInternal)
        {
            ticket.RecordPublicReply(isStaff, currentUser.UserId.Value, utcNow);
        }

        ticketRepository.AddComment(comment);

        ticketRepository.AddActivity(TicketActivity.Create(
            tenantContext.OrganizationId.Value,
            ticket.Id,
            currentUser.UserId.Value,
            command.IsInternal ? TicketActivityType.InternalNoteAdded : TicketActivityType.CommentAdded,
            JsonSerializer.Serialize(new { commentId = comment.Id, isInternal = command.IsInternal }),
            utcNow));

        if (previousStatus != ticket.Status)
        {
            ticketRepository.AddActivity(TicketActivity.Create(
                tenantContext.OrganizationId.Value,
                ticket.Id,
                currentUser.UserId.Value,
                TicketActivityType.StatusChanged,
                JsonSerializer.Serialize(new { from = previousStatus.ToString(), to = ticket.Status.ToString() }),
                utcNow));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var author = await userRepository.GetByIdAsync(currentUser.UserId.Value, cancellationToken);

        return Result.Success(new TicketCommentDto(
            comment.Id,
            comment.TicketId,
            new TicketUserRefDto(author!.Id, author.FullName, author.Email),
            comment.Body,
            comment.IsInternal,
            comment.CreatedAtUtc));
    }
}
