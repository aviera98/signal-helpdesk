using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Domain.Errors;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials",
        "The provided email or password is incorrect.");

    public static readonly Error EmailAlreadyInUse = Error.Conflict(
        "Auth.EmailAlreadyInUse",
        "An account with this email address already exists.");

    public static readonly Error UserInactive = Error.Forbidden(
        "Auth.UserInactive",
        "This user account is inactive.");

    public static readonly Error MembershipNotFound = Error.Forbidden(
        "Auth.MembershipNotFound",
        "The user does not belong to an active organization.");

    public static readonly Error InvalidRefreshToken = Error.Unauthorized(
        "Auth.InvalidRefreshToken",
        "The refresh token is invalid or has expired.");

    public static readonly Error RefreshTokenReuseDetected = Error.Unauthorized(
        "Auth.RefreshTokenReuseDetected",
        "Refresh token reuse was detected. All active sessions have been revoked.");

    public static readonly Error Unauthenticated = Error.Unauthorized(
        "Auth.Unauthenticated",
        "Authentication is required to access this resource.");
}
