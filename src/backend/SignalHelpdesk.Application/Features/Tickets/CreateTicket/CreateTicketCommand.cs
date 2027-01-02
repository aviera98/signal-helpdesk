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

namespace SignalHelpdesk.Application.Features.Tickets.CreateTicket;

public sealed record CreateTicketCommand(
    string Title,
    string Description,
    TicketPriority Priority,
    Guid? CategoryId) : ICommand<TicketDetailDto>;

internal sealed class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithErrorCode("Ticket.TitleRequired")
            .MinimumLength(4).WithErrorCode("Ticket.TitleTooShort")
            .MaximumLength(200).WithErrorCode("Ticket.TitleTooLong");

        RuleFor(x => x.Description)
            .NotEmpty().WithErrorCode("Ticket.DescriptionRequired")
            .MinimumLength(8).WithErrorCode("Ticket.DescriptionTooShort")
            .MaximumLength(4000).WithErrorCode("Ticket.DescriptionTooLong");

        RuleFor(x => x.Priority)
            .IsInEnum().WithErrorCode("Ticket.PriorityInvalid");
    }
}

/// <summary>
/// Creates a tenant-scoped support ticket with an auto-incremented per-organization code (e.g. <c>SIG-1001</c>),
/// attaches the organization's SLA policy for the chosen priority, and records an immutable creation audit entry.
/// Saving triggers <see cref="Domain.Events.TicketCreatedDomainEvent"/> for SignalR, notifications, and cache invalidation.
/// </summary>
internal sealed class CreateTicketCommandHandler(
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    IOrganizationRepository organizationRepository,
    ICategoryRepository categoryRepository,
    ISlaPolicyRepository slaPolicyRepository,
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateTicketCommand, TicketDetailDto>
{
    public async Task<Result<TicketDetailDto>> HandleAsync(
        CreateTicketCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue || !currentUser.UserId.HasValue)
        {
            return Result.Failure<TicketDetailDto>(OrganizationErrors.TenantNotResolved);
        }

        var organization = await organizationRepository.GetByIdAsync(tenantContext.OrganizationId.Value, cancellationToken);
        if (organization is null)
        {
            return Result.Failure<TicketDetailDto>(OrganizationErrors.NotFound);
        }

        if (command.CategoryId.HasValue)
        {
            var category = await categoryRepository.GetByIdForCurrentTenantAsync(command.CategoryId.Value, cancellationToken);
            if (category is null)
            {
                return Result.Failure<TicketDetailDto>(TicketErrors.CategoryNotFound);
            }
        }

        var utcNow = DateTimeOffset.UtcNow;
        var sequenceNumber = organization.ConsumeNextTicketSequence();

        var ticket = Ticket.Create(
            organization.Id,
            sequenceNumber,
            command.Title,
            command.Description,
            command.Priority,
            command.CategoryId,
            currentUser.UserId.Value,
            utcNow);

        var slaPolicy = await slaPolicyRepository.GetByPriorityForCurrentTenantAsync(command.Priority, cancellationToken);
        if (slaPolicy is not null)
        {
            ticket.ApplySlaPolicy(slaPolicy);
        }

        var activity = TicketActivity.Create(
            organization.Id,
            ticket.Id,
            currentUser.UserId.Value,
            TicketActivityType.Created,
            JsonSerializer.Serialize(new { code = ticket.Code, priority = ticket.Priority.ToString() }),
            utcNow);

        ticketRepository.Add(ticket);
        ticketRepository.AddActivity(activity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var hydrated = await ticketRepository.GetByIdForCurrentTenantAsync(ticket.Id, cancellationToken);
        return Result.Success(TicketMapper.ToDetail(hydrated!));
    }
}
