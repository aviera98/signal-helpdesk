using FluentValidation;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Abstractions.Persistence;
using SignalHelpdesk.Application.Abstractions.Tenancy;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Features.SlaPolicies.UpdateSlaPolicies;

public sealed record UpdateSlaPolicyItem(
    TicketPriority Priority,
    int FirstResponseTargetMinutes,
    int ResolutionTargetMinutes,
    int AtRiskThresholdPercent);

public sealed record UpdateSlaPoliciesCommand(
    IReadOnlyList<UpdateSlaPolicyItem> Policies) : ICommand<IReadOnlyList<SlaPolicyDto>>;

internal sealed class UpdateSlaPoliciesCommandValidator : AbstractValidator<UpdateSlaPoliciesCommand>
{
    public UpdateSlaPoliciesCommandValidator()
    {
        RuleFor(x => x.Policies)
            .NotEmpty().WithErrorCode("Sla.PoliciesRequired");

        RuleForEach(x => x.Policies).ChildRules(item =>
        {
            item.RuleFor(p => p.Priority).IsInEnum().WithErrorCode("Ticket.PriorityInvalid");
            item.RuleFor(p => p.FirstResponseTargetMinutes)
                .InclusiveBetween(1, 10_080).WithErrorCode("Sla.FirstResponseRangeInvalid");
            item.RuleFor(p => p.ResolutionTargetMinutes)
                .GreaterThanOrEqualTo(p => p.FirstResponseTargetMinutes).WithErrorCode("Sla.ResolutionRangeInvalid")
                .LessThanOrEqualTo(43_200).WithErrorCode("Sla.ResolutionRangeInvalid");
            item.RuleFor(p => p.AtRiskThresholdPercent)
                .InclusiveBetween(50, 95).WithErrorCode("Sla.ThresholdRangeInvalid");
        });
    }
}

internal sealed class UpdateSlaPoliciesCommandHandler(
    ITenantContext tenantContext,
    ISlaPolicyRepository slaPolicyRepository,
    IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateSlaPoliciesCommand, IReadOnlyList<SlaPolicyDto>>
{
    public async Task<Result<IReadOnlyList<SlaPolicyDto>>> HandleAsync(
        UpdateSlaPoliciesCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.OrganizationId.HasValue)
        {
            return Result.Failure<IReadOnlyList<SlaPolicyDto>>(OrganizationErrors.TenantNotResolved);
        }

        var existing = (await slaPolicyRepository.GetAllForCurrentTenantAsync(cancellationToken))
            .ToDictionary(p => p.Priority);

        var utcNow = DateTimeOffset.UtcNow;
        var toAdd = new List<SlaPolicy>();

        foreach (var item in command.Policies)
        {
            if (existing.TryGetValue(item.Priority, out var policy))
            {
                policy.UpdateTargets(
                    item.FirstResponseTargetMinutes,
                    item.ResolutionTargetMinutes,
                    item.AtRiskThresholdPercent,
                    utcNow);
            }
            else
            {
                var created = SlaPolicy.Create(
                    tenantContext.OrganizationId.Value,
                    item.Priority,
                    item.FirstResponseTargetMinutes,
                    item.ResolutionTargetMinutes,
                    item.AtRiskThresholdPercent,
                    utcNow);
                toAdd.Add(created);
                existing[item.Priority] = created;
            }
        }

        if (toAdd.Count > 0)
        {
            slaPolicyRepository.AddRange(toAdd);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        IReadOnlyList<SlaPolicyDto> result = existing.Values
            .OrderByDescending(p => p.Priority)
            .Select(SlaPolicyDto.FromEntity)
            .ToArray();

        return Result.Success(result);
    }
}
