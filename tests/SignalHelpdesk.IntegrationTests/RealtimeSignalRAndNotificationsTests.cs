using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using SignalHelpdesk.Application.Abstractions.Realtime;
using SignalHelpdesk.Application.Features.Auth.Common;
using SignalHelpdesk.Application.Features.Auth.Login;
using SignalHelpdesk.Application.Features.Auth.RegisterOrganization;
using SignalHelpdesk.Application.Features.Dashboard;
using SignalHelpdesk.Application.Features.Notifications;
using SignalHelpdesk.Application.Features.Organizations.CreateMember;
using SignalHelpdesk.Application.Features.Tickets.Common;
using SignalHelpdesk.Domain.Authorization;
using Xunit;

namespace SignalHelpdesk.IntegrationTests;

public sealed class RealtimeSignalRAndNotificationsTests(CustomWebApplicationFactory factory)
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

    private HubConnection CreateHubConnection(string accessToken)
    {
        var hubUri = new Uri(factory.Server.BaseAddress, "/hubs/helpdesk");
        return new HubConnectionBuilder()
            .WithUrl(hubUri, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();
    }

    [Fact]
    public async Task SignalRHub_ShouldEnforceTenantIsolation_TrackLivePresence_HideInternalNotes_AndDeliverNotifications()
    {
        using var anon = factory.CreateClient();

        // 1. Setup Org A (Owner, Agent, Requester) and Org B (Owner)
        var orgAAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Realtime Org A", UniqueSlug("rt-a"), "Alice Owner", UniqueEmail("rt-owner-a"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        var orgBAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Realtime Org B", UniqueSlug("rt-b"), "Bob Other", UniqueEmail("rt-owner-b"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var ownerClient = CreateAuthClient(orgAAuth.AccessToken);

        var agentEmail = UniqueEmail("rt-agent");
        await ownerClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Elena Agent", agentEmail, "SecurePass123", SystemRoles.Agent));

        var reqEmail = UniqueEmail("rt-req");
        await ownerClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Carlos Requester", reqEmail, "SecurePass123", SystemRoles.Requester));

        var agentAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(agentEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;
        var reqAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(reqEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var agentClient = CreateAuthClient(agentAuth.AccessToken);
        using var reqClient = CreateAuthClient(reqAuth.AccessToken);

        // 2. Requester creates a ticket
        var ticket = (await (await reqClient.PostAsJsonAsync(
            "/api/v1/tickets",
            new { title = "Live chat incident", description = "Testing SignalR real-time collaboration.", priority = "High" }))
            .Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions))!;

        // 3. Connect 4 real SignalR clients
        await using var ownerConn = CreateHubConnection(orgAAuth.AccessToken);
        await using var agentConn = CreateHubConnection(agentAuth.AccessToken);
        await using var reqConn = CreateHubConnection(reqAuth.AccessToken);
        await using var orgBConn = CreateHubConnection(orgBAuth.AccessToken);

        var ownerComments = new ConcurrentBag<TicketCommentRealtimePayload>();
        var reqComments = new ConcurrentBag<TicketCommentRealtimePayload>();
        var reqNotificationTcs = new TaskCompletionSource<NotificationDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reqTypingTrueTcs = new TaskCompletionSource<TicketTypingPayload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reqTypingFalseTcs = new TaskCompletionSource<TicketTypingPayload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ownerInternalNoteTcs = new TaskCompletionSource<TicketCommentRealtimePayload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reqPublicReplyTcs = new TaskCompletionSource<TicketCommentRealtimePayload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var presenceTwoViewersTcs = new TaskCompletionSource<TicketPresenceUpdatedPayload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var presenceOneViewerTcs = new TaskCompletionSource<TicketPresenceUpdatedPayload>(TaskCreationOptions.RunContinuationsAsynchronously);

        ownerConn.On<TicketCommentRealtimePayload>("TicketCommentAdded", payload =>
        {
            ownerComments.Add(payload);
            if (payload.IsInternal)
            {
                ownerInternalNoteTcs.TrySetResult(payload);
            }
        });

        ownerConn.On<TicketPresenceUpdatedPayload>("TicketPresenceUpdated", payload =>
        {
            if (payload.Viewers.Count == 2)
            {
                presenceTwoViewersTcs.TrySetResult(payload);
            }
            else if (presenceTwoViewersTcs.Task.IsCompleted && payload.Viewers.Count == 1)
            {
                presenceOneViewerTcs.TrySetResult(payload);
            }
        });

        reqConn.On<TicketCommentRealtimePayload>("TicketCommentAdded", payload =>
        {
            reqComments.Add(payload);
            if (!payload.IsInternal)
            {
                reqPublicReplyTcs.TrySetResult(payload);
            }
        });

        reqConn.On<NotificationDto>("NotificationReceived", notification =>
        {
            reqNotificationTcs.TrySetResult(notification);
        });

        reqConn.On<TicketTypingPayload>("UserTyping", payload =>
        {
            if (payload.IsTyping)
            {
                reqTypingTrueTcs.TrySetResult(payload);
            }
            else if (reqTypingTrueTcs.Task.IsCompleted)
            {
                reqTypingFalseTcs.TrySetResult(payload);
            }
        });

        await Task.WhenAll(ownerConn.StartAsync(), agentConn.StartAsync(), reqConn.StartAsync(), orgBConn.StartAsync());

        // 4. Cross-tenant room join MUST fail with HubException
        var crossTenantJoin = () => orgBConn.InvokeAsync<IReadOnlyList<TicketPresenceViewer>>("JoinTicketRoom", ticket.Id);
        await crossTenantJoin.Should().ThrowAsync<HubException>();

        // 5. Agent Collision Detection: Owner + Agent join ticket room
        await ownerConn.InvokeAsync<IReadOnlyList<TicketPresenceViewer>>("JoinTicketRoom", ticket.Id);
        await agentConn.InvokeAsync<IReadOnlyList<TicketPresenceViewer>>("JoinTicketRoom", ticket.Id);
        await reqConn.InvokeAsync<IReadOnlyList<TicketPresenceViewer>>("JoinTicketRoom", ticket.Id);

        var twoViewers = await presenceTwoViewersTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        twoViewers.Viewers.Select(v => v.FullName).Should().BeEquivalentTo(["Alice Owner", "Elena Agent"]);

        // 5b. Agent typing Public Reply is shown to Requester; switching to Internal Note hides typing from Requester
        await agentConn.InvokeAsync("NotifyTyping", ticket.Id, true, false);
        var typingVisible = await reqTypingTrueTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        typingVisible.FullName.Should().Be("Elena Agent");
        typingVisible.IsTyping.Should().BeTrue();

        await agentConn.InvokeAsync("NotifyTyping", ticket.Id, true, true);
        var typingHidden = await reqTypingFalseTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        typingHidden.IsTyping.Should().BeFalse();

        // 6. Agent posts Internal Note -> Owner receives it in real time; Requester MUST NOT receive it
        (await agentClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket.Id}/comments",
            new { body = "Internal staff coordination", isInternal = true }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var internalPayload = await ownerInternalNoteTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        internalPayload.IsInternal.Should().BeTrue();

        // 7. Agent posts Public Reply -> Requester receives real-time comment + real-time notification
        (await agentClient.PostAsJsonAsync(
            $"/api/v1/tickets/{ticket.Id}/comments",
            new { body = "Hello Carlos, we are working on this right now.", isInternal = false }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var publicPayload = await reqPublicReplyTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        publicPayload.IsInternal.Should().BeFalse();

        var pushedNotification = await reqNotificationTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        pushedNotification.TicketId.Should().Be(ticket.Id);
        pushedNotification.Type.Should().Be("TicketReplyReceived");

        // Confirm requester NEVER received the internal note
        reqComments.Should().NotContain(c => c.IsInternal);

        // 8. Agent leaves ticket room -> Owner receives live presence update with only 1 viewer
        await agentConn.InvokeAsync("LeaveTicketRoom", ticket.Id);
        var afterLeave = await presenceOneViewerTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        afterLeave.Viewers.Should().ContainSingle(v => v.FullName == "Alice Owner");

        // 9. Verify persisted Notifications REST API + Mark All Read
        var notifList = await reqClient.GetFromJsonAsync<NotificationsListResponse>("/api/v1/notifications");
        notifList.Should().NotBeNull();
        notifList!.UnreadCount.Should().BeGreaterThanOrEqualTo(1);

        (await reqClient.PostAsync("/api/v1/notifications/read-all", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterReadAll = await reqClient.GetFromJsonAsync<NotificationsListResponse>("/api/v1/notifications");
        afterReadAll!.UnreadCount.Should().Be(0);
    }

    [Fact]
    public async Task RequesterCreatesTicket_ShouldNotifyStaffViaSignalR_PersistNotifications_AndInvalidateDashboardSummary()
    {
        using var anon = factory.CreateClient();

        var ownerAuth = (await (await anon.PostAsJsonAsync(
            "/api/v1/auth/register-organization",
            new RegisterOrganizationCommand("Notif Org", UniqueSlug("ntf"), "Owner One", UniqueEmail("ntf-owner"), "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var ownerClient = CreateAuthClient(ownerAuth.AccessToken);

        var agentEmail = UniqueEmail("ntf-agent");
        await ownerClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Agent One", agentEmail, "SecurePass123", SystemRoles.Agent));

        var reqEmail = UniqueEmail("ntf-req");
        await ownerClient.PostAsJsonAsync(
            "/api/v1/organization/members",
            new CreateOrganizationMemberCommand("Requester One", reqEmail, "SecurePass123", SystemRoles.Requester));

        var agentAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(agentEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;
        var reqAuth = (await (await anon.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(reqEmail, "SecurePass123")))
            .Content.ReadFromJsonAsync<AuthResponse>())!;

        using var agentClient = CreateAuthClient(agentAuth.AccessToken);
        using var reqClient = CreateAuthClient(reqAuth.AccessToken);

        // Warm dashboard cache while org has 0 tickets
        var initialSummary = await agentClient.GetFromJsonAsync<DashboardSummaryDto>("/api/v1/dashboard/summary");
        initialSummary!.TotalTickets.Should().Be(0);

        await using var agentConn = CreateHubConnection(agentAuth.AccessToken);
        var agentNotifTcs = new TaskCompletionSource<NotificationDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var agentReplyNotifTcs = new TaskCompletionSource<NotificationDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var dashboardInvalidatedTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        agentConn.On<NotificationDto>("NotificationReceived", notification =>
        {
            if (notification.Type == "TicketCreated")
            {
                agentNotifTcs.TrySetResult(notification);
            }
            else if (notification.Type == "TicketReplyReceived")
            {
                agentReplyNotifTcs.TrySetResult(notification);
            }
        });
        agentConn.On("DashboardInvalidated", () =>
        {
            dashboardInvalidatedTcs.TrySetResult(true);
        });

        await agentConn.StartAsync();

        // Requester creates a Critical ticket (unassigned)
        var createdResp = await reqClient.PostAsJsonAsync(
            "/api/v1/tickets",
            new { title = "Checkout API returning 500", description = "All production checkout requests fail.", priority = "Critical" });
        createdResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdTicket = (await createdResp.Content.ReadFromJsonAsync<TicketDetailDto>(JsonOptions))!;

        // Agent receives real-time TicketCreated notification + DashboardInvalidated signal
        var notif = await agentNotifTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        notif.Type.Should().Be("TicketCreated");
        notif.TicketId.Should().Be(createdTicket.Id);
        notif.Title.Should().Contain(createdTicket.Code);
        notif.Message.Should().Be("Checkout API returning 500");

        (await dashboardInvalidatedTcs.Task.WaitAsync(TimeSpan.FromSeconds(5))).Should().BeTrue();

        // Requester posts a public comment on the unassigned ticket -> staff (Agent) receives TicketReplyReceived
        var commentResp = await reqClient.PostAsJsonAsync(
            $"/api/v1/tickets/{createdTicket.Id}/comments",
            new { body = "Any update on this checkout outage?", isInternal = false });
        commentResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var replyNotif = await agentReplyNotifTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        replyNotif.Type.Should().Be("TicketReplyReceived");
        replyNotif.TicketId.Should().Be(createdTicket.Id);

        // Persisted notifications are visible in Agent's notification bell endpoint
        var persistedNotifs = await agentClient.GetFromJsonAsync<NotificationsListResponse>("/api/v1/notifications");
        persistedNotifs!.UnreadCount.Should().Be(2);
        persistedNotifs.Items.Should().Contain(n => n.Type == "TicketCreated" && n.TicketId == createdTicket.Id);
        persistedNotifs.Items.Should().Contain(n => n.Type == "TicketReplyReceived" && n.TicketId == createdTicket.Id);

        // Dashboard summary cache was invalidated and priority chart reflects the new Critical ticket
        var updatedSummary = await agentClient.GetFromJsonAsync<DashboardSummaryDto>("/api/v1/dashboard/summary");
        updatedSummary!.ServedFromCache.Should().BeFalse();
        updatedSummary.TotalTickets.Should().Be(1);
        updatedSummary.ByPriority.Should().ContainSingle(p => p.Priority == "Critical" && p.Count == 1);
    }
}
