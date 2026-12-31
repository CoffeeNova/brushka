using Brushka.Web.Panel.Features.Family;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Web.Panel.UnitTests.Features.Family;

public sealed class BrowserTimeZonesTests
{
    private const string Berlin = "Europe/Berlin";

    private static readonly DateTimeOffset _winter = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _summer = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public void LocalId_IsZoneOfBrowser_WhenRead()
    {
        // Arrange
        var zones = Create(_winter, TimeZoneInfo.FindSystemTimeZoneById(Berlin));

        // Act
        var id = zones.LocalId;

        // Assert
        id.ShouldBe(Berlin);
    }

    [Test]
    public void List_ShowsOffsetOfToday_WhenClocksChange([Values] bool isSummer)
    {
        // Arrange
        var zones = Create(isSummer ? _summer : _winter, TimeZoneInfo.FindSystemTimeZoneById(Berlin));

        // Act
        var list = zones.List();

        // Assert
        list.Where(zone => zone.Id == Berlin)
            .ShouldHaveSingleItem()
            .Label.ShouldBe(isSummer ? "Europe/Berlin (UTC+02:00)" : "Europe/Berlin (UTC+01:00)");
    }

    [Test]
    public void List_ShowsNegativeOffset_WhenZoneIsWestOfGreenwich()
    {
        // Arrange
        const string StJohns = "America/St_Johns";
        var zones = Create(_winter, TimeZoneInfo.FindSystemTimeZoneById(StJohns));

        // Act
        var list = zones.List();

        // Assert
        list.Where(zone => zone.Id == StJohns).ShouldHaveSingleItem().Label.ShouldBe("America/St_Johns (UTC-03:30)");
    }

    [Test]
    public void List_HasLocalZoneOnce_WhenSystemDoesNotKnowIt()
    {
        // Arrange
        var local = TimeZoneInfo.CreateCustomTimeZone("Test/Zone", TimeSpan.FromHours(3), "Test", "Test");
        var zones = Create(_winter, local);

        // Act
        var list = zones.List();

        // Assert
        list.Where(zone => zone.Id == "Test/Zone").ShouldHaveSingleItem().Label.ShouldBe("Test/Zone (UTC+03:00)");
        list.Count.ShouldBe(TimeZoneInfo.GetSystemTimeZones().Count + 1);
    }

    [Test]
    public void List_IsSortedById_WhenRead()
    {
        // Arrange
        var zones = Create(_winter, TimeZoneInfo.FindSystemTimeZoneById(Berlin));

        // Act
        var ids = zones.List().Select(zone => zone.Id).ToList();

        // Assert
        ids.ShouldBe(ids.Order(StringComparer.Ordinal));
        ids.ShouldBeUnique();
    }

    private static BrowserTimeZones Create(DateTimeOffset now, TimeZoneInfo local)
    {
        var time = new FakeTimeProvider(now);
        time.SetLocalTimeZone(local);
        return new BrowserTimeZones(time);
    }
}
