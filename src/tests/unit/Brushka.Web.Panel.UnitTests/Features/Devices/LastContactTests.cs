using System.Globalization;
using Brushka.Web.Panel.Features.Devices;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

[SetUICulture("en")]
[SetCulture("en-GB")]
public sealed class LastContactTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 31, 13, 35, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [TestCase(null, "Has not been in contact yet")]
    [TestCase("2026-12-31T13:05Z", "Last contact: today, 14:05")]
    [TestCase("2026-12-30T23:30Z", "Last contact: today, 00:30", Description = "yesterday in UTC")]
    [TestCase("2026-12-30T22:30Z", "Last contact: 30 December, 23:30")]
    [TestCase("2025-12-31T12:00Z", "Last contact: 31/12/2025, 13:00")]
    [TestCase("2026-12-31T13:40Z", "Last contact: today, 14:40", Description = "the clock of the phone is behind")]
    public void Render_ShowsLocalTime_WhenDateDiffers(string? at, string expected)
    {
        // Arrange
        DateTimeOffset? time = at is null ? null : DateTimeOffset.Parse(at, CultureInfo.InvariantCulture);

        // Act
        var contact = _context.Render<LastContact>(parameters =>
            parameters
                .Add(component => component.At, time)
                .Add(component => component.Now, _now)
                .Add(component => component.TimeZone, _berlin)
        );

        // Assert
        contact.Markup.Trim().ShouldBe(expected);
    }
}
