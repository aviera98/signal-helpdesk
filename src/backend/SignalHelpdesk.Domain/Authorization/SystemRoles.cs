namespace SignalHelpdesk.Domain.Authorization;

public static class SystemRoles
{
    public const string Owner = "Owner";
    public const string Admin = "Admin";
    public const string Agent = "Agent";
    public const string Requester = "Requester";

    public static readonly IReadOnlyList<string> All = [Owner, Admin, Agent, Requester];
    public static readonly IReadOnlyList<string> Staff = [Owner, Admin, Agent];
}
