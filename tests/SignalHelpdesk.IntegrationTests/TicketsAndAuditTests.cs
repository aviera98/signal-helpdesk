using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Auth.Login;
using SignalHelpdesk.Application.Features.Auth.RegisterOrganization;
using SignalHelpdesk.Application.Features.Categories;
using SignalHelpdesk.Application.Features.Organizations.CreateMember;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Authorization;
using SignalHelpdesk.Domain.Enums;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class TicketsAndAuditTests(CustomWebApplicationFactory factory)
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
    public async Task TicketLifecycle_InternalNoteIsolation_AuditTimeline_AndMultiTenancy_ShouldHold()
    {
        using var anon = factory.CreateClient();

        // 1. Onboard Org A and Org B
        var orgAAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Acme Support", UniqueSlug("acme-tkt"), "Acme Owner", UniqueEmail("acme-own"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        var orgBAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Other Tenant", UniqueSlug("other-tkt"), "Other Owner", UniqueEmail("other-own"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var orgAOwner = CreateAuthClient(orgAAuth.AccessToken);
        using var orgBOwner = CreateAuthClient(orgBAuth.AccessToken);

        // Verify starter categories were auto-seeded on onboarding
        var categories = await orgAOwner.GetFromJsonAsync<List<CategoryDto>>("/api/v1/categories");
        categories.Should().NotBeNull();
        categories!.Should().HaveCount(3);
        var incidentCategory = categories!.First(c => c.Name == "Technical Incident");

        // 2. Create Agent, Requester A, and Requester B inside Org A
        var agentEmail = UniqueEmail("agent");
        await orgAOwner.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Elena Agent", agentEmail, "SecurePass123", SystemRoles.Agent));

        var reqAEmail = UniqueEmail("req-a");
        await orgAOwner.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Carlos Customer", reqAEmail, "SecurePass123", SystemRoles.Requester));

        var reqBEmail = UniqueEmail("req-b");
        await orgAOwner.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Diana Customer", reqBEmail, "SecurePass123", SystemRoles.Requester));

        var agentAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(agentEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;
        var reqAAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(reqAEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;
        var reqBAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(reqBEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var agentClient = CreateAuthClient(agentAuth.AccessToken);
        using var reqAClient = CreateAuthClient(reqAAuth.AccessToken);
        using var reqBClient = CreateAuthClient(reqBAuth.AccessToken);

        // 3. Requester A creates SIG-1001 and Requester B creates SIG-1002
        var createT1 = await reqAClient.PostAsJsonAsync(
            "/api/v1/tickets",
            new { title = "API Gateway 502 error", description = "Production webhook calls returning 502.", priority = "Critical", categoryId = incidentCategory.Id });
        createT1.StatusCode.Should().Be(HttpStatusCode.Created);
        var ticket1 = (await createT1.Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions))!;
        ticket1.Code.Should().Be("SIG-1001");
        ticket1.Status.Should().Be("Open");

        var createT2 = await reqBClient.PostAsJsonAsync(
            "/api/v1/tickets",
            new { title = "Export CSV slow", description = "Monthly report export takes 40 seconds.", priority = "Low" });
        createT2.StatusCode.Should().Be(HttpStatusCode.Created);
        var ticket2 = (await createT2.Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions))!;
        ticket2.Code.Should().Be("SIG-1002");

        // 4. Requester A sees ONLY own ticket in list and gets 403 on Requester B's ticket
        var reqAList = await reqAClient.GetFromJsonAsync<PagedTicketsResponse>("/api/v1/tickets");
        reqAList!.Items.Should().ContainSingle(t => t.Code == "SIG-1001");

        (await reqAClient.GetAsync($"/api/v1/tickets/{ticket2.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 5. Multi-tenant isolation: Org B sees 0 tickets and gets 404 on Org A's ticket
        var orgBList = await orgBOwner.GetFromJsonAsync<PagedTicketsResponse>("/api/v1/tickets");
        orgBList!.Items.Should().BeEmpty();
        (await orgBOwner.GetAsync($"/api/v1/tickets/{ticket1.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // 6. Staff search & filter across all Org A tickets
        var criticalTickets = await agentClient.GetFromJsonAsync<PagedTicketsResponse>("/api/v1/tickets?priority=Critical&search=502");
        criticalTickets!.Items.Should().ContainSingle(t => t.Code == "SIG-1001");

        // 7. Agent assigns self, posts a private Internal Note and a Public Reply
        (await agentClient.PatchAsJsonAsync($"/api/v1/tickets/{ticket1.Id}/assign", new { assignedAgentId = agentAuth.User.Id }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await agentClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket1.Id}/comments",
            new { body = "SECRET: Root cause is Redis pool exhaustion on node 2.", isInternal = true }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        (await agentClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket1.Id}/comments",
            new { body = "We are investigating the 502 error and need your latest request ID.", isInternal = false }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        // 8. Internal Note security: Requester A CANNOT post internal notes (403) and NEVER sees internal notes or internal audit entries
        (await reqAClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket1.Id}/comments",
            new { body = "Trying internal note", isInternal = true }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var reqAComments = await reqAClient.GetFromJsonAsync<List<TicketCommentDto>>($"/api/v1/tickets/{ticket1.Id}/comments");
        reqAComments!.Should().ContainSingle();
        reqAComments.Should().NotContain(c => c.IsInternal || c.Body.Contains("SECRET"));

        var agentComments = await agentClient.GetFromJsonAsync<List<TicketCommentDto>>($"/api/v1/tickets/{ticket1.Id}/comments");
        agentComments!.Should().HaveCount(2);
        agentComments.Should().ContainSingle(c => c.IsInternal);

        // 9. Lifecycle: WaitingOnCustomer -> Requester replies -> auto InProgress -> Agent Resolved -> Requester Closed
        (await agentClient.PatchAsJsonAsync($"/api/v1/tickets/{ticket1.Id}/status", new { status = "WaitingOnCustomer" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await reqAClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket1.Id}/comments",
            new { body = "Here is the request ID: req-998877.", isInternal = false }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var afterReqReply = await agentClient.GetFromJsonAsync<TicketDetailDto>($"/api/v1/tickets/{ticket1.Id}");
        afterReqReply!.Status.Should().Be(TicketStatus.InProgress.ToString());
        afterReqReply.FirstRespondedAtUtc.Should().NotBeNull();

        (await agentClient.PatchAsJsonAsync($"/api/v1/tickets/{ticket1.Id}/status", new { status = "Resolved" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await reqAClient.PatchAsJsonAsync($"/api/v1/tickets/{ticket1.Id}/status", new { status = "Closed" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // 10. Audit Timeline verification: Agent sees InternalNoteAdded; Requester does NOT
        var agentActivities = await agentClient.GetFromJsonAsync<List<TicketActivityDto>>($"/api/v1/tickets/{ticket1.Id}/activities");
        agentActivities!.Should().Contain(a => a.ActivityType == TicketActivityType.Created.ToString());
        agentActivities.Should().Contain(a => a.ActivityType == TicketActivityType.Assigned.ToString());
        agentActivities.Should().Contain(a => a.ActivityType == TicketActivityType.InternalNoteAdded.ToString());
        agentActivities.Should().Contain(a => a.ActivityType == TicketActivityType.StatusChanged.ToString());

        var reqAActivities = await reqAClient.GetFromJsonAsync<List<TicketActivityDto>>($"/api/v1/tickets/{ticket1.Id}/activities");
        reqAActivities!.Should().NotContain(a => a.ActivityType == TicketActivityType.InternalNoteAdded.ToString());
    }
}
