namespace SignalHelpdesk.Application.Abstractions.Realtime;

public interface ITicketPresenceTracker
{
    Task<IReadOnlyList<TicketPresenceViewer>> JoinTicketAsync(
        Guid organizationId,
        Guid ticketId,
        string connectionId,
        TicketPresenceViewer viewer,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketPresenceViewer>> LeaveTicketAsync(
        Guid organizationId,
        Guid ticketId,
        string connectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(Guid OrganizationId, Guid TicketId, IReadOnlyList<TicketPresenceViewer> Viewers)>> RemoveConnectionAsync(
        string connectionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TicketPresenceViewer>> GetViewersAsync(
        Guid organizationId,
        Guid ticketId,
        CancellationToken cancellationToken = default);
}
