namespace SignalHelpdesk.Application.Abstractions.Tenancy;

public interface ITenantContext
{
    Guid? OrganizationId { get; }
    bool IsResolved => OrganizationId.HasValue;
    void SetTenant(Guid organizationId);
}
