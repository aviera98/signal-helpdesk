namespace SignalHelpdesk.Application.Features.Categories;

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string ColorHex,
    DateTimeOffset CreatedAtUtc);
