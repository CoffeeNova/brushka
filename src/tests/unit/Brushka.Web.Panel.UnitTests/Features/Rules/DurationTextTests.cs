using Brushka.Shared.Contracts.Usage;
using Brushka.Web.Panel.Features.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

[SetUICulture("en")]
public sealed class DurationTextTests
{
    private PanelContext _context;
    private IDurationText _durations;

    [SetUp]
    public void CreateContext()
    {
        _context = new PanelContext();
        _durations = _context.Services.GetRequiredService<IDurationText>();
    }

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [TestCase(null, "No limit")]
    [TestCase(0, "Not allowed")]
    [TestCase(45, "45 min")]
    [TestCase(60, "1 h")]
    [TestCase(90, "1 h 30 min")]
    [TestCase(1440, "24 h")]
    public void Limit_ReturnsText_WhenLimitDiffers(int? minutes, string expected)
    {
        // Act
        var text = _durations.Limit(minutes);

        // Assert
        text.ShouldBe(expected);
    }

    [TestCase(0, "0 min")]
    [TestCase(1, "less than a minute")]
    [TestCase(59, "less than a minute")]
    [TestCase(60, "1 min")]
    [TestCase(61, "1 min")]
    [TestCase(3599, "59 min")]
    [TestCase(3600, "1 h")]
    [TestCase(3660, "1 h 1 min")]
    public void Used_RoundsDown_WhenSecondsAreLeftOver(long seconds, string expected)
    {
        // Act
        var text = _durations.Used(seconds);

        // Assert
        text.ShouldBe(expected);
    }

    [TestCase(null, "No limit today")]
    [TestCase(0, "No time left today")]
    [TestCase(1, "1 min left today")]
    [TestCase(59, "1 min left today")]
    [TestCase(60, "1 min left today")]
    [TestCase(61, "2 min left today")]
    [TestCase(3599, "1 h left today")]
    [TestCase(3600, "1 h left today")]
    public void Left_RoundsUp_WhenSecondsAreLeftOver(int? seconds, string expected)
    {
        // Act
        var text = _durations.Left(Device(seconds));

        // Assert
        text.ShouldBe(expected);
    }

    [Test]
    [SetUICulture("ru")]
    public void Limit_ReturnsRussianText_WhenBrowserIsRussian()
    {
        // Act
        var text = _durations.Limit(90);

        // Assert
        text.ShouldBe("1 ч 30 мин");
    }

    [Test]
    [SetUICulture("ru")]
    public void Used_ReturnsRussianText_WhenBrowserIsRussian()
    {
        // Act
        var text = _durations.Used(59);

        // Assert
        text.ShouldBe("меньше минуты");
    }

    [Test]
    [SetUICulture("ru")]
    public void Left_ReturnsRussianText_WhenBrowserIsRussian()
    {
        // Act
        var text = _durations.Left(Device(61));

        // Assert
        text.ShouldBe("Осталось сегодня: 2 мин");
    }

    private static DeviceStatusResponse Device(long? secondsLeft) =>
        new(Guid.NewGuid(), 0, secondsLeft is null, secondsLeft, true, DateTimeOffset.UnixEpoch);
}
