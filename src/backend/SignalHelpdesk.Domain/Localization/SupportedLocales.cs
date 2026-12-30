namespace SignalHelpdesk.Domain.Localization;

public static class SupportedLocales
{
    public const string English = "en";
    public const string Spanish = "es";
    public const string Portuguese = "pt";
    public const string MandarinChinese = "zh-CN";

    public const string Default = English;

    public static readonly IReadOnlyList<string> All =
    [
        English,
        Spanish,
        Portuguese,
        MandarinChinese
    ];

    public static string Normalize(string? cultureCode)
    {
        if (string.IsNullOrWhiteSpace(cultureCode))
        {
            return Default;
        }

        var trimmed = cultureCode.Trim();

        if (trimmed.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return MandarinChinese;
        }

        if (trimmed.StartsWith("es", StringComparison.OrdinalIgnoreCase))
        {
            return Spanish;
        }

        if (trimmed.StartsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            return Portuguese;
        }

        if (trimmed.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return English;
        }

        return Default;
    }
}
