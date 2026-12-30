namespace SignalHelpdesk.Application.Features.Organizations.Common;

public sealed record OrganizationMemberDto(
    Guid MemberId,
    Guid UserId,
    string Email,
    string FullName,
    string Role,
    bool IsActive,
    DateTimeOffset JoinedAtUtc);
