using System.Globalization;
using SignalHelpdesk.Application.Abstractions.Localization;
using SignalHelpdesk.Domain.Localization;

namespace SignalHelpdesk.Infrastructure.Localization;

internal sealed class CurrentCultureProvider : ICurrentCultureProvider
{
    public string CurrentLocale => SupportedLocales.Normalize(CultureInfo.CurrentUICulture.Name);
}
