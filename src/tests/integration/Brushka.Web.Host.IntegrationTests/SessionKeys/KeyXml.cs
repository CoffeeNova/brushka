using System.Xml.Linq;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

internal static class KeyXml
{
    public static IEnumerable<string> SecretValues(string key) =>
        XElement.Parse(key).Descendants("value").Select(value => value.Value);
}
