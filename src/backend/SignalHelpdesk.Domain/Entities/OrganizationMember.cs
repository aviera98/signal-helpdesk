using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Errors;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Entities;

public sealed class OrganizationMember : Entity<Guid>, ITenantEntity
{
    private OrganizationMember() : base(Guid.Empty)
    {
    }

    private OrganizationMember(Guid id, Guid organizationId, Guid userId, string role, DateTimeOffset joinedAtUtc)
        : base(id)
    {
        OrganizationId = organizationId;
        UserId = userId;
        Role = role;
        JoinedAtUtc = joinedAtUtc;
    }

    public Guid OrganizationId { get; private set; }
    public Guid UserId { get; private set; }
    public string Role { get; private set; } = SystemRoles.Requester;
    public DateTimeOffset JoinedAtUtc { get; private set; }

    public Organization Organization { get; private set; } = null!;
    public User User { get; private set; } = null!;

    public static Result<OrganizationMember> Create(
        Guid organizationId,
        Guid userId,
        string role,
        DateTimeOffset? utcNow = null)
    {
        if (!SystemRoles.All.Contains(role, StringComparer.Ordinal))
        {
            return Result.Failure<OrganizationMember>(OrganizationErrors.InvalidRole);
        }

        return Result.Success(new OrganizationMember(
            Guid.NewGuid(),
            organizationId,
            userId,
            role,
            utcNow ?? DateTimeOffset.UtcNow));
    }

    public Result ChangeRole(string newRole)
    {
        if (Role == SystemRoles.Owner)
        {
            return Result.Failure(OrganizationErrors.CannotChangeOwnerRole);
        }

        if (newRole == SystemRoles.Owner)
        {
            return Result.Failure(OrganizationErrors.CannotAssignOwnerRole);
        }

        if (!SystemRoles.All.Contains(newRole, StringComparer.Ordinal))
        {
            return Result.Failure(OrganizationErrors.InvalidRole);
        }

        Role = newRole;
        return Result.Success();
    }
}
