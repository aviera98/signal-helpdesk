using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Errors;

public static class OrganizationErrors
{
    public static readonly Error SlugAlreadyInUse = Error.Conflict(
        "Organization.SlugAlreadyInUse",
        "An organization with this slug already exists.");

    public static readonly Error NotFound = Error.NotFound(
        "Organization.NotFound",
        "The requested organization was not found.");

    public static readonly Error TenantNotResolved = Error.Forbidden(
        "Organization.TenantNotResolved",
        "Organization context could not be resolved for this request.");

    public static readonly Error MemberNotFound = Error.NotFound(
        "Organization.MemberNotFound",
        "The requested organization member was not found.");

    public static readonly Error MemberAlreadyExists = Error.Conflict(
        "Organization.MemberAlreadyExists",
        "A member with this email already exists in the organization.");

    public static readonly Error InvalidRole = Error.Validation(
        "Organization.InvalidRole",
        "The specified organization role is invalid.");

    public static readonly Error CannotChangeOwnerRole = Error.Forbidden(
        "Organization.CannotChangeOwnerRole",
        "The organization owner's role cannot be modified.");

    public static readonly Error CannotAssignOwnerRole = Error.Forbidden(
        "Organization.CannotAssignOwnerRole",
        "The Owner role cannot be assigned through member management.");

    public static readonly Error CannotChangeOwnRole = Error.Forbidden(
        "Organization.CannotChangeOwnRole",
        "You cannot modify your own organization role.");
}
