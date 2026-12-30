using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Auth.Login;
using SignalHelpdesk.Application.Features.Auth.Refresh;
using SignalHelpdesk.Application.Features.Auth.RegisterOrganization;
using SignalHelpdesk.Application.Features.Organizations.Common;
using SignalHelpdesk.Application.Features.Organizations.CreateMember;
using SignalHelpdesk.Domain.Authorization;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class AuthAndMultiTenancyTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private static string UniqueEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@signalhelpdesk.test";
    private static string UniqueSlug(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..24];

    private static HttpClient CreateAuthenticatedClient(CustomWebApplicationFactory factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    [Fact]
    public async Task RegisterLoginRefreshAndMe_ShouldWorkEndToEndAndDetectTokenReuse()
    {
        using var client = factory.CreateClient();
        var email = UniqueEmail("owner");
        var slug = UniqueSlug("acme");

        // 1. Register Organization
        var registerResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Acme Operations", slug, "Alice Owner", email, "SecurePass123"));

        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var registerAuth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>();
        registerAuth.Should().NotBeNull();
        registerAuth!.User.Role.Should().Be(SystemRoles.Owner);
        registerAuth.User.Organization.Slug.Should().Be(slug);

        // 2. Get /me with Access Token
        using var authedClient = CreateAuthenticatedClient(factory, registerAuth.AccessToken);
        var meResponse = await authedClient.GetAsync("/api/v1/auth/me");
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var me = await meResponse.Content.ReadFromJsonAsync<AuthenticatedUserDto>();
        me!.Email.Should().Be(email);
        me.Organization.Slug.Should().Be(slug);

        // 3. Login with valid credentials
        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(email, "SecurePass123"));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginAuth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        loginAuth.Should().NotBeNull();

        // 4. Refresh Token rotation succeeds
        var firstRefreshToken = loginAuth!.RefreshToken;
        var refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(firstRefreshToken));
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotatedAuth = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>();
        rotatedAuth!.RefreshToken.Should().NotBe(firstRefreshToken);

        // 5. Reusing an already rotated refresh token triggers reuse detection & revokes active tokens
        var reuseResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(firstRefreshToken));
        reuseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // 6. The previously rotated token must now also be revoked due to reuse detection
        var revokedAfterReuseResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(rotatedAuth.RefreshToken));
        revokedAfterReuseResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MultiTenancyAndRbac_ShouldIsolateOrganizationsAndEnforceRoles()
    {
        using var anonClient = factory.CreateClient();

        // Register Organization A
        var orgAResponse = await anonClient.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Org Alpha", UniqueSlug("alpha"), "Alpha Owner", UniqueEmail("alpha-owner"), "SecurePass123"));
        orgAResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var orgAAuth = (await orgAResponse.Content.ReadFromJsonAsync<AuthResponse>())!;

        // Register Organization B
        var orgBResponse = await anonClient.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Org Beta", UniqueSlug("beta"), "Beta Owner", UniqueEmail("beta-owner"), "SecurePass123"));
        orgBResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var orgBAuth = (await orgBResponse.Content.ReadFromJsonAsync<AuthResponse>())!;

        using var orgAClient = CreateAuthenticatedClient(factory, orgAAuth.AccessToken);
        using var orgBClient = CreateAuthenticatedClient(factory, orgBAuth.AccessToken);

        // Org A Owner creates an Agent and a Requester
        var agentEmail = UniqueEmail("alpha-agent");
        var createAgentResponse = await orgAClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Alpha Agent", agentEmail, "SecurePass123", SystemRoles.Agent));
        createAgentResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var alphaAgent = (await createAgentResponse.Content.ReadFromJsonAsync<OrganizationMemberDto>())!;

        var requesterEmail = UniqueEmail("alpha-customer");
        var createRequesterResponse = await orgAClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Alpha Customer", requesterEmail, "SecurePass123", SystemRoles.Requester));
        createRequesterResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Verify Tenant Isolation: Org B only sees Org B members (1 member), NEVER Org A's members
        var orgBMembers = await orgBClient.GetFromJsonAsync<List<OrganizationMemberDto>>("/api/v1/organization/members");
        orgBMembers.Should().NotBeNull();
        orgBMembers!.Should().HaveCount(1);
        orgBMembers.Should().NotContain(m => m.Email == agentEmail || m.Email == requesterEmail);

        // Verify Cross-Tenant Mutation Isolation: Org B Owner cannot modify Org A's member (Global Query Filter returns 404)
        var crossTenantPatch = await orgBClient.PatchAsJsonAsync(
            $"/api/v1/organization/members/{alphaAgent.MemberId}/role",
            new { role = SystemRoles.Admin });
        crossTenantPatch.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Verify RBAC: Requester cannot list or create organization members (403 Forbidden)
        var requesterLogin = await (await anonClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(requesterEmail, "SecurePass123"))).Content.ReadFromJsonAsync<AuthResponse>();

        using var requesterClient = CreateAuthenticatedClient(factory, requesterLogin!.AccessToken);
        var requesterListAttempt = await requesterClient.GetAsync("/api/v1/organization/members");
        requesterListAttempt.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Verify RBAC: Agent can read members (200) but cannot create members (403)
        var agentLogin = await (await anonClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(agentEmail, "SecurePass123"))).Content.ReadFromJsonAsync<AuthResponse>();

        using var agentClient = CreateAuthenticatedClient(factory, agentLogin!.AccessToken);
        (await agentClient.GetAsync("/api/v1/organization/members")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await agentClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Unauthorized Add", UniqueEmail("unauth"), "SecurePass123", SystemRoles.Requester)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Verify Org A Owner can promote Alpha Agent -> Admin (200 OK)
        var promoteResponse = await orgAClient.PatchAsJsonAsync(
            $"/api/v1/organization/members/{alphaAgent.MemberId}/role",
            new { role = SystemRoles.Admin });
        promoteResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var promoted = await promoteResponse.Content.ReadFromJsonAsync<OrganizationMemberDto>();
        promoted!.Role.Should().Be(SystemRoles.Admin);
    }
}
