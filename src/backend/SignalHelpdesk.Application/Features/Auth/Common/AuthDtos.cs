namespace SignalHelpdesk.Application.Features.Auth.Common;

public sealed record OrganizationSummaryDto(
    Guid Id,
    string Name,
    string Slug);

public sealed record AuthenticatedUserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    OrganizationSummaryDto Organization);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    AuthenticatedUserDto User);
