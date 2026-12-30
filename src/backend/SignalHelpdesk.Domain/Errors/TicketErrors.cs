using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Errors;

public static class TicketErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Ticket.NotFound",
        "The requested ticket was not found.");

    public static readonly Error AccessDenied = Error.Forbidden(
        "Ticket.AccessDenied",
        "You do not have permission to access this ticket.");

    public static readonly Error InvalidStatusTransition = Error.Validation(
        "Ticket.InvalidStatusTransition",
        "The requested ticket status transition is not permitted.");

    public static readonly Error InternalNotesForbidden = Error.Forbidden(
        "Ticket.InternalNotesForbidden",
        "Only organization staff can create or view internal notes.");

    public static readonly Error AssigneeNotStaff = Error.Validation(
        "Ticket.AssigneeNotStaff",
        "The selected assignee must be a Staff member of this organization.");

    public static readonly Error CategoryNotFound = Error.NotFound(
        "Ticket.CategoryNotFound",
        "The selected category does not exist in this organization.");

    public static readonly Error CategoryNameAlreadyExists = Error.Conflict(
        "Category.NameAlreadyExists",
        "A category with this name already exists in the organization.");
}
