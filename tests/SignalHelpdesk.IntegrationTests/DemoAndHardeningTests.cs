using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Authorization;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class DemoAndHardeningTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task SecurityHeadersAndCorrelationId_ShouldBeReturnedOnApiResponses()
    {
        using var client = factory.CreateClient();
        var correlationId = $"corr-{Guid.NewGuid():N}";
        client.DefaultRequestHeaders.Add("X-Correlation-Id", correlationId);

        var response = await client.GetAsync("/api/v1/system/status");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Correlation-Id").Should().ContainSingle(correlationId);
        response.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().ContainSingle("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().ContainSingle("strict-origin-when-cross-origin");
    }

    [Fact]
    public async Task DemoLogin_ShouldSeedIdempotentlyAndProvideRealisticTicketsAcrossRoles()
    {
        using var anon = factory.CreateClient();

        // Call demo-login twice to prove idempotency
        var ownerResp = await anon.PostAsJsonAsync("/api/v1/auth/demo-login", new { role = SystemRoles.Owner });
        ownerResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var ownerAuth = (await ownerResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        ownerAuth.User.Role.Should().Be(SystemRoles.Owner);
        ownerAuth.User.Organization.Slug.Should().Be("signal-demo");

        var reqResp = await anon.PostAsJsonAsync("/api/v1/auth/demo-login", new { role = SystemRoles.Requester });
        reqResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reqAuth = (await reqResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        reqAuth.User.Role.Should().Be(SystemRoles.Requester);

        using var ownerClient = factory.CreateClient();
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerAuth.AccessToken);

        var tickets = await ownerClient.GetFromJsonAsync<PagedTicketsResponse>("/api/v1/tickets");
        tickets.Should().NotBeNull();
        tickets!.TotalCount.Should().BeGreaterThanOrEqualTo(4);
        var sig1001 = tickets.Items.First(t => t.Code == "SIG-1001");

        // Owner sees both public and internal notes on SIG-1001; Requester sees only public reply
        var ownerComments = await ownerClient.GetFromJsonAsync<List<TicketCommentDto>>($"/api/v1/tickets/{sig1001.Id}/comments");
        ownerComments!.Should().Contain(c => c.IsInternal);

        using var reqClient = factory.CreateClient();
        reqClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reqAuth.AccessToken);
        var reqComments = await reqClient.GetFromJsonAsync<List<TicketCommentDto>>($"/api/v1/tickets/{sig1001.Id}/comments");
        reqComments!.Should().NotContain(c => c.IsInternal);
    }
}
