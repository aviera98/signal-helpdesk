using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SignalHelpdesk.Application.Abstractions.Demo;
using SignalHelpdesk.Application.Abstractions.Security;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Entities;
using SignalHelpdesk.Domain.Enums;
using SignalHelpdesk.Infrastructure.Persistence;

namespace SignalHelpdesk.Infrastructure.Demo;

internal sealed class DemoDataSeeder(
    AppDbContext dbContext,
    IPasswordHasher passwordHasher,
    IConfiguration configuration)
    : IDemoDataSeeder
{
    public const string DemoOrgSlug = "signal-demo";
    public const string DemoOwnerEmail = "owner@signaldemo.io";
    public const string DemoAgentEmail = "agent@signaldemo.io";
    public const string DemoRequesterEmail = "customer@signaldemo.io";

    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    public bool IsEnabled => configuration.GetValue("DemoMode:Enabled", defaultValue: true);

    public async Task<DemoSeedResult> EnsureSeededAsync(CancellationToken cancellationToken = default)
    {
        await SeedLock.WaitAsync(cancellationToken);
        try
        {
            var utcNow = DateTimeOffset.UtcNow;

            var organization = await dbContext.Organizations
                .FirstOrDefaultAsync(o => o.Slug == DemoOrgSlug, cancellationToken);

            var owner = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == DemoOwnerEmail, cancellationToken);

            var agent = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == DemoAgentEmail, cancellationToken);

            var requester = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == DemoRequesterEmail, cancellationToken);

            if (organization is not null && owner is not null && agent is not null && requester is not null)
            {
                return new DemoSeedResult(organization, owner, agent, requester);
            }

            if (organization is null)
            {
                organization = Organization.Create("Signal Demo Corp", DemoOrgSlug, utcNow.AddDays(-14));
                organization.ClearDomainEvents();
                dbContext.Organizations.Add(organization);
            }

            var demoPasswordHash = passwordHasher.Hash("SignalDemo123!");

            if (owner is null)
            {
                owner = User.Create(DemoOwnerEmail, "Alice Vance", demoPasswordHash, utcNow.AddDays(-14));
                dbContext.Users.Add(owner);
                dbContext.OrganizationMembers.Add(
                    OrganizationMember.Create(organization.Id, owner.Id, SystemRoles.Owner, utcNow.AddDays(-14)).Value);
            }

            if (agent is null)
            {
                agent = User.Create(DemoAgentEmail, "Marcus Chen", demoPasswordHash, utcNow.AddDays(-12));
                dbContext.Users.Add(agent);
                dbContext.OrganizationMembers.Add(
                    OrganizationMember.Create(organization.Id, agent.Id, SystemRoles.Agent, utcNow.AddDays(-12)).Value);
            }

            if (requester is null)
            {
                requester = User.Create(DemoRequesterEmail, "Sofia Morales", demoPasswordHash, utcNow.AddDays(-10));
                dbContext.Users.Add(requester);
                dbContext.OrganizationMembers.Add(
                    OrganizationMember.Create(organization.Id, requester.Id, SystemRoles.Requester, utcNow.AddDays(-10)).Value);
            }

            var existingCategories = await dbContext.Categories
                .IgnoreQueryFilters()
                .Where(c => c.OrganizationId == organization.Id)
                .ToListAsync(cancellationToken);

            Category generalCat;
            Category incidentCat;
            Category billingCat;

            if (existingCategories.Count == 0)
            {
                generalCat = Category.Create(organization.Id, "General Support", "#6366f1", utcNow.AddDays(-14));
                incidentCat = Category.Create(organization.Id, "Technical Incident", "#ef4444", utcNow.AddDays(-14));
                billingCat = Category.Create(organization.Id, "Billing & Account", "#10b981", utcNow.AddDays(-14));
                dbContext.Categories.AddRange(generalCat, incidentCat, billingCat);
            }
            else
            {
                generalCat = existingCategories.First();
                incidentCat = existingCategories.FirstOrDefault(c => c.Name.Contains("Incident")) ?? generalCat;
                billingCat = existingCategories.FirstOrDefault(c => c.Name.Contains("Billing")) ?? generalCat;
            }

            var existingPolicies = await dbContext.SlaPolicies
                .IgnoreQueryFilters()
                .Where(p => p.OrganizationId == organization.Id)
                .ToListAsync(cancellationToken);

            if (existingPolicies.Count == 0)
            {
                existingPolicies = SlaPolicy.CreateDefaults(organization.Id, utcNow.AddDays(-14)).ToList();
                dbContext.SlaPolicies.AddRange(existingPolicies);
            }

            var policyByPriority = existingPolicies.ToDictionary(p => p.Priority);

            var hasTickets = await dbContext.Tickets
                .IgnoreQueryFilters()
                .AnyAsync(t => t.OrganizationId == organization.Id, cancellationToken);

            if (!hasTickets)
            {
                SeedDemoTickets(organization, agent, requester, incidentCat, generalCat, billingCat, policyByPriority, utcNow);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            return new DemoSeedResult(organization, owner, agent, requester);
        }
        finally
        {
            SeedLock.Release();
        }
    }

    private void SeedDemoTickets(
        Organization org,
        User agent,
        User requester,
        Category incidentCat,
        Category generalCat,
        Category billingCat,
        Dictionary<TicketPriority, SlaPolicy> policies,
        DateTimeOffset utcNow)
    {
        // SIG-1001: Critical InProgress with 1 public reply + 1 internal staff note
        var t1Created = utcNow.AddMinutes(-35);
        var t1 = Ticket.Create(
            org.Id,
            org.ConsumeNextTicketSequence(),
            "Production payment webhook returning 502 Bad Gateway",
            "Checkout webhooks to our LATAM gateway started returning intermittent 502 errors after the 14:00 UTC deploy.",
            TicketPriority.Critical,
            incidentCat.Id,
            requester.Id,
            t1Created);
        t1.ApplySlaPolicy(policies[TicketPriority.Critical]);
        t1.Assign(agent.Id, agent.Id, t1Created.AddMinutes(3));
        t1.ChangeStatus(TicketStatus.InProgress, agent.Id, isStaff: true, t1Created.AddMinutes(4));
        t1.RecordPublicReply(authorIsStaff: true, agent.Id, t1Created.AddMinutes(6));
        t1.ClearDomainEvents();

        var t1Internal = TicketComment.Create(
            org.Id, t1.Id, agent.Id,
            "Internal diagnostics: Redis connection pool peaked at 96% on worker-eu-02. Preparing pool scale-up.",
            isInternal: true, t1Created.AddMinutes(5));
        t1Internal.ClearDomainEvents();

        var t1Public = TicketComment.Create(
            org.Id, t1.Id, agent.Id,
            "Hi Sofia, we confirmed the 502 spikes on our edge nodes and are rolling out a mitigation right now.",
            isInternal: false, t1Created.AddMinutes(6));
        t1Public.ClearDomainEvents();

        dbContext.Tickets.Add(t1);
        dbContext.TicketComments.AddRange(t1Internal, t1Public);
        dbContext.TicketActivities.AddRange(
            TicketActivity.Create(org.Id, t1.Id, requester.Id, TicketActivityType.Created, JsonSerializer.Serialize(new { code = t1.Code }), t1Created),
            TicketActivity.Create(org.Id, t1.Id, agent.Id, TicketActivityType.Assigned, JsonSerializer.Serialize(new { assigneeName = agent.FullName }), t1Created.AddMinutes(3)),
            TicketActivity.Create(org.Id, t1.Id, agent.Id, TicketActivityType.InternalNoteAdded, "{}", t1Created.AddMinutes(5)),
            TicketActivity.Create(org.Id, t1.Id, agent.Id, TicketActivityType.CommentAdded, "{}", t1Created.AddMinutes(6)));

        // SIG-1002: High Open unassigned
        var t2Created = utcNow.AddMinutes(-20);
        var t2 = Ticket.Create(
            org.Id,
            org.ConsumeNextTicketSequence(),
            "SSO SAML metadata certificate expires in 48 hours",
            "Please share the updated IdP certificate XML so our security team can rotate it before expiration.",
            TicketPriority.High,
            generalCat.Id,
            requester.Id,
            t2Created);
        t2.ApplySlaPolicy(policies[TicketPriority.High]);
        t2.ClearDomainEvents();
        dbContext.Tickets.Add(t2);
        dbContext.TicketActivities.Add(
            TicketActivity.Create(org.Id, t2.Id, requester.Id, TicketActivityType.Created, JsonSerializer.Serialize(new { code = t2.Code }), t2Created));

        // SIG-1003: Medium WaitingOnCustomer
        var t3Created = utcNow.AddHours(-3);
        var t3 = Ticket.Create(
            org.Id,
            org.ConsumeNextTicketSequence(),
            "Export quarterly SLA compliance report to CSV",
            "We need a breakdown of Q4 response times across regional support queues.",
            TicketPriority.Medium,
            generalCat.Id,
            requester.Id,
            t3Created);
        t3.ApplySlaPolicy(policies[TicketPriority.Medium]);
        t3.Assign(agent.Id, agent.Id, t3Created.AddMinutes(15));
        t3.RecordPublicReply(authorIsStaff: true, agent.Id, t3Created.AddMinutes(20));
        t3.ChangeStatus(TicketStatus.WaitingOnCustomer, agent.Id, isStaff: true, t3Created.AddMinutes(20));
        t3.ClearDomainEvents();
        dbContext.Tickets.Add(t3);
        dbContext.TicketActivities.Add(
            TicketActivity.Create(org.Id, t3.Id, requester.Id, TicketActivityType.Created, JsonSerializer.Serialize(new { code = t3.Code }), t3Created));

        // SIG-1004: Low Resolved within SLA (Met)
        var t4Created = utcNow.AddHours(-6);
        var t4 = Ticket.Create(
            org.Id,
            org.ConsumeNextTicketSequence(),
            "Update billing contact email for LATAM subsidiary",
            "Please update monthly invoice recipients to finance-latam@signaldemo.io.",
            TicketPriority.Low,
            billingCat.Id,
            requester.Id,
            t4Created);
        t4.ApplySlaPolicy(policies[TicketPriority.Low]);
        t4.Assign(agent.Id, agent.Id, t4Created.AddMinutes(20));
        t4.RecordPublicReply(authorIsStaff: true, agent.Id, t4Created.AddMinutes(30));
        t4.ChangeStatus(TicketStatus.Resolved, agent.Id, isStaff: true, t4Created.AddMinutes(55));
        t4.ClearDomainEvents();
        dbContext.Tickets.Add(t4);
        dbContext.TicketActivities.Add(
            TicketActivity.Create(org.Id, t4.Id, requester.Id, TicketActivityType.Created, JsonSerializer.Serialize(new { code = t4.Code }), t4Created));
    }
}
