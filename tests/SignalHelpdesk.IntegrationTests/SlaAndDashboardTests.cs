using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using SignalHelpdesk.Application.Abstractions.Sla;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Auth.Login;
using SignalHelpdesk.Application.Features.Auth.RegisterOrganization;
using SignalHelpdesk.Application.Features.Dashboard;
using SignalHelpdesk.Application.Features.Notifications;
using SignalHelpdesk.Application.Features.Organizations.CreateMember;
using SignalHelpdesk.Application.Features.SlaPolicies;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Enums;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class SlaAndDashboardTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static string UniqueEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@signalhelpdesk.test";
    private static string UniqueSlug(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..24];

    private HttpClient CreateAuthClient(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task SlaPolicies_MonitorWorker_AndRedisCachedDashboardWithEventInvalidation_ShouldWorkEndToEnd()
    {
        using var anon = factory.CreateClient();

        // 1. Register organization -> 4 default SLA policies should be auto-seeded
        var ownerAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("SLA Ops Corp", UniqueSlug("sla-ops"), "Marta Owner", UniqueEmail("sla-owner"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var ownerClient = CreateAuthClient(ownerAuth.AccessToken);

        var policies = await ownerClient.GetFromJsonAsync<List<SlaPolicyDto>>("/api/v1/sla-policies");
        policies.Should().NotBeNull();
        policies!.Should().HaveCount(4);
        policies.Should().Contain(p => p.Priority == "Critical" && p.FirstResponseTargetMinutes == 15);

        // 2. Create Agent and verify Agent gets 403 on PUT /sla-policies while Owner succeeds
        var agentEmail = UniqueEmail("sla-agent");
        await ownerClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Leo Agent", agentEmail, "SecurePass123", SystemRoles.Agent));

        var agentAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(agentEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;
        using var agentClient = CreateAuthClient(agentAuth.AccessToken);

        var updateBody = new
        {
            policies = new[]
            {
                new { priority = "Critical", firstResponseTargetMinutes = 10, resolutionTargetMinutes = 60, atRiskThresholdPercent = 70 },
                new { priority = "Low", firstResponseTargetMinutes = 1, resolutionTargetMinutes = 60, atRiskThresholdPercent = 85 }
            }
        };

        (await agentClient.PutAsJsonAsync("/api/v1/sla-policies", updateBody)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ownerClient.PutAsJsonAsync("/api/v1/sla-policies", updateBody)).StatusCode.Should().Be(HttpStatusCode.OK);

        var invalidBody = new
        {
            policies = new[]
            {
                new { priority = "Low", firstResponseTargetMinutes = 0, resolutionTargetMinutes = 60, atRiskThresholdPercent = 85 }
            }
        };
        (await ownerClient.PutAsJsonAsync("/api/v1/sla-policies", invalidBody)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 3. Create Critical ticket -> inherits updated 10m / 60m SLA targets
        var ticket = (await (await ownerClient.PostAsJsonAsync(
            "/api/v1/tickets",
            new { title = "Core API outage", description = "Production cluster down.", priority = "Critical" }))
            .Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions))!;

        ticket.SlaStatus.Should().Be("OnTrack");
        ticket.FirstResponseDueAtUtc.Should().NotBeNull();
        ticket.ResolutionDueAtUtc.Should().NotBeNull();

        // 4. Dashboard summary caching: Call 1 = DB (ServedFromCache=false), Call 2 = Cache Hit (ServedFromCache=true)
        var dash1 = await ownerClient.GetFromJsonAsync<DashboardSummaryDto>("/api/v1/dashboard/summary");
        dash1!.TotalTickets.Should().Be(1);
        dash1.ServedFromCache.Should().BeFalse();

        var dash2 = await ownerClient.GetFromJsonAsync<DashboardSummaryDto>("/api/v1/dashboard/summary");
        dash2!.TotalTickets.Should().Be(1);
        dash2.ServedFromCache.Should().BeTrue();

        // 5. Run SLA Monitor Worker at +8 min (80% >= 70% threshold -> AtRisk) and +15 min (-> Breached)
        var slaMonitor = factory.Services.GetRequiredService<ISlaMonitorService>();
        var atRiskChanges = await slaMonitor.EvaluateActiveTicketsAsync(ticket.CreatedAtUtc.AddMinutes(8));
        atRiskChanges.Should().BeGreaterThanOrEqualTo(1);

        var afterAtRisk = await ownerClient.GetFromJsonAsync<TicketDetailDto>($"/api/v1/tickets/{ticket.Id}");
        afterAtRisk!.SlaStatus.Should().Be(SlaStatus.AtRisk.ToString());

        var breachedChanges = await slaMonitor.EvaluateActiveTicketsAsync(ticket.CreatedAtUtc.AddMinutes(15));
        breachedChanges.Should().BeGreaterThanOrEqualTo(1);

        var afterBreach = await ownerClient.GetFromJsonAsync<TicketDetailDto>($"/api/v1/tickets/{ticket.Id}");
        afterBreach!.SlaStatus.Should().Be(SlaStatus.Breached.ToString());

        // Verify System audit entries (Actor == null) and staff SLA notification were persisted
        var activities = await ownerClient.GetFromJsonAsync<List<TicketActivityDto>>($"/api/v1/tickets/{ticket.Id}/activities");
        activities!.Should().Contain(a => a.ActivityType == TicketActivityType.SlaAtRisk.ToString() && a.Actor == null);
        activities.Should().Contain(a => a.ActivityType == TicketActivityType.SlaBreached.ToString() && a.Actor == null);

        var notifications = await agentClient.GetFromJsonAsync<NotificationsListResponse>("/api/v1/notifications");
        notifications!.Items.Should().Contain(n => n.Type == "SlaBreached" && n.TicketId == ticket.Id);

        // 6. Verify SLA change automatically invalidated Dashboard cache and reflects SlaBreachedCount == 1
        var dash3 = await ownerClient.GetFromJsonAsync<DashboardSummaryDto>("/api/v1/dashboard/summary");
        dash3!.ServedFromCache.Should().BeFalse();
        dash3.SlaBreachedCount.Should().Be(1);
        dash3.SlaCompliancePercent.Should().Be(0.0);
    }
}
