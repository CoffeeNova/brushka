using System.Globalization;
using System.Resources;

namespace Brushka.Windows.Agent.Resources;

internal static class AgentText
{
    public static readonly ResourceManager Resources = new(typeof(AgentText));

    public static string GetCurrent(string key) => Get(key, CultureInfo.CurrentUICulture);

    public static string Get(string key, CultureInfo culture) => Resources.GetString(key, culture)!;

    public static string Format(string key, CultureInfo culture, params ReadOnlySpan<object> values) =>
        string.Format(culture, Get(key, culture), values);
}
