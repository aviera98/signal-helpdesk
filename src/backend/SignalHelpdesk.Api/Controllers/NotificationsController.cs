using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SignalHelpdesk.Api.Infrastructure;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Features.Notifications;
using SignalHelpdesk.Application.Features.Notifications.GetNotifications;
using SignalHelpdesk.Application.Features.Notifications.MarkAllNotificationsRead;
using SignalHelpdesk.Application.Features.Notifications.MarkNotificationRead;

namespace SignalHelpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController(
    IQueryHandler<GetNotificationsQuery, NotificationsListResponse> getNotificationsHandler,
    ICommandHandler<MarkNotificationReadCommand> markReadHandler,
    ICommandHandler<MarkAllNotificationsReadCommand> markAllReadHandler)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<NotificationsListResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int limit = 30,
        CancellationToken cancellationToken = default)
    {
        var result = await getNotificationsHandler.HandleAsync(new GetNotificationsQuery(limit), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : result.ToProblemDetails(HttpContext);
    }

    [HttpPatch("{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid notificationId, CancellationToken cancellationToken)
    {
        var result = await markReadHandler.HandleAsync(new MarkNotificationReadCommand(notificationId), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblemDetails(HttpContext);
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var result = await markAllReadHandler.HandleAsync(new MarkAllNotificationsReadCommand(), cancellationToken);
        return result.IsSuccess ? NoContent() : result.ToProblemDetails(HttpContext);
    }
}
