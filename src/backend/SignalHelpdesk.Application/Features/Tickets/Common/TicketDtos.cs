using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;

namespace SignalHelpdesk.Application.Features.Tickets.Common;

public sealed record TicketUserRefDto(Guid Id, string FullName, string Email);

public sealed record TicketCategoryRefDto(Guid Id, string Name, string ColorHex);

public sealed record TicketListItemDto(
    Guid Id,
    string Code,
    string Title,
    string Status,
    string Priority,
    string SlaStatus,
    DateTimeOffset? ResolutionDueAtUtc,
    TicketCategoryRefDto? Category,
    TicketUserRefDto Requester,
    TicketUserRefDto? AssignedAgent,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record TicketDetailDto(
    Guid Id,
    string Code,
    string Title,
    string Description,
    string Status,
    string Priority,
    string SlaStatus,
    TicketCategoryRefDto? Category,
    TicketUserRefDto Requester,
    TicketUserRefDto? AssignedAgent,
    DateTimeOffset? FirstResponseDueAtUtc,
    DateTimeOffset? FirstRespondedAtUtc,
    DateTimeOffset? ResolutionDueAtUtc,
    DateTimeOffset? ResolvedAtUtc,
    DateTimeOffset? ClosedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record PagedTicketsResponse(
    IReadOnlyList<TicketListItemDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed record TicketCommentDto(
    Guid Id,
    Guid TicketId,
    TicketUserRefDto Author,
    string Body,
    bool IsInternal,
    DateTimeOffset CreatedAtUtc);

public sealed record TicketActivityDto(
    Guid Id,
    Guid TicketId,
    TicketUserRefDto? Actor,
    string ActivityType,
    string MetadataJson,
    DateTimeOffset CreatedAtUtc);

internal static class TicketMapper
{
    public static bool IsStaff(string? role) =>
        role is not null && SystemRoles.Staff.Contains(role, StringComparer.Ordinal);

    public static TicketListItemDto ToListItem(Ticket t) =>
        new(
            t.Id,
            t.Code,
            t.Title,
            t.Status.ToString(),
            t.Priority.ToString(),
            t.SlaStatus.ToString(),
            t.ResolutionDueAtUtc,
            t.Category is null ? null : new TicketCategoryRefDto(t.Category.Id, t.Category.Name, t.Category.ColorHex),
            new TicketUserRefDto(t.Requester.Id, t.Requester.FullName, t.Requester.Email),
            t.AssignedAgent is null ? null : new TicketUserRefDto(t.AssignedAgent.Id, t.AssignedAgent.FullName, t.AssignedAgent.Email),
            t.CreatedAtUtc,
            t.UpdatedAtUtc);

    public static TicketDetailDto ToDetail(Ticket t) =>
        new(
            t.Id,
            t.Code,
            t.Title,
            t.Description,
            t.Status.ToString(),
            t.Priority.ToString(),
            t.SlaStatus.ToString(),
            t.Category is null ? null : new TicketCategoryRefDto(t.Category.Id, t.Category.Name, t.Category.ColorHex),
            new TicketUserRefDto(t.Requester.Id, t.Requester.FullName, t.Requester.Email),
            t.AssignedAgent is null ? null : new TicketUserRefDto(t.AssignedAgent.Id, t.AssignedAgent.FullName, t.AssignedAgent.Email),
            t.FirstResponseDueAtUtc,
            t.FirstRespondedAtUtc,
            t.ResolutionDueAtUtc,
            t.ResolvedAtUtc,
            t.ClosedAtUtc,
            t.CreatedAtUtc,
            t.UpdatedAtUtc);
}
