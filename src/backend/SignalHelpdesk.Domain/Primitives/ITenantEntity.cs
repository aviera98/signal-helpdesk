namespace SignalHelpdesk.Domain.Primitives;

public interface ITenantEntity
{
    Guid OrganizationId { get; }
}
