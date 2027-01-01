using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Scenarios;

internal static class SessionCookieChecks
{
    private static readonly TimeSpan _lifetime = TimeSpan.FromDays(14);
    private static readonly TimeSpan _tolerance = TimeSpan.FromMinutes(5);

    public static void AssertExpireInTwoWeeks(IReadOnlyList<BrowserContextCookiesResult> cookies)
    {
        cookies.Count.ShouldBeGreaterThan(0);
        var expected = DateTimeOffset.UtcNow + _lifetime;
        foreach (var cookie in cookies)
            DateTimeOffset.FromUnixTimeSeconds((long)cookie.Expires).ShouldBe(expected, _tolerance);
    }
}
