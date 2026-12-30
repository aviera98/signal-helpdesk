namespace SignalHelpdesk.Application.Abstractions.Localization;

public interface ICurrentCultureProvider
{
    string CurrentLocale { get; }
}
