using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Features.Rules;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class PolicyEditTests
{
    private static readonly Guid _laptop = Guid.NewGuid();
    private static readonly Guid _den = Guid.NewGuid();
    private static readonly WeekdayLimits _shared = new(120, 120, 120, 120, 120, 120, 120);
    private static readonly WeekdayLimits _laptopLimits = new(10, 20, 30, 40, 50, null, 0);
    private static readonly WeekdayLimits _denLimits = new(1, 2, 3, 4, 5, null, 0);
    private static readonly ChildPolicyResponse _policy = new(
        _shared,
        [new DeviceLimitsResponse(_laptop, _laptopLimits), new DeviceLimitsResponse(_den, _denLimits)]
    );

    [TestCase(75)]
    [TestCase(null)]
    public void Apply_ChangesOnlyChosenDays_WhenPolicyHasOtherLimits(int? minutes)
    {
        // Act
        var request = PolicyEdit.Apply(_policy, _den, Days(DayOfWeek.Monday, DayOfWeek.Wednesday), minutes);

        // Assert
        request.Shared.ShouldBe(_shared);
        request.Devices.ShouldBe([
            new DeviceLimitsRequest(_laptop, _laptopLimits),
            new DeviceLimitsRequest(_den, new WeekdayLimits(minutes, 2, minutes, 4, 5, null, 0)),
        ]);
    }

    [Test]
    public void Apply_ChangesEveryDay_WhenAllAreChosen()
    {
        // Act
        var request = PolicyEdit.Apply(_policy, _den, Days([.. Weekdays.All]), 30);

        // Assert
        request.Devices[1].Limits.ShouldBe(new WeekdayLimits(30, 30, 30, 30, 30, 30, 30));
    }

    [TestCase(1, true, DayOfWeek.Monday)]
    [TestCase(1, false, DayOfWeek.Monday, DayOfWeek.Tuesday)]
    [TestCase(null, true, DayOfWeek.Saturday)]
    [TestCase(null, false, DayOfWeek.Sunday)]
    [TestCase(0, false, DayOfWeek.Saturday)]
    [TestCase(10, false, DayOfWeek.Monday, Description = "the value of the other device")]
    public void Has_ComparesEveryChosenDay_WhenPolicyIsRead(int? minutes, bool expected, params DayOfWeek[] days)
    {
        // Act
        var has = PolicyEdit.Has(_policy, _den, Days(days), minutes);

        // Assert
        has.ShouldBe(expected);
    }

    [Test]
    public void Has_ReturnsFalse_WhenDeviceIsMissing()
    {
        // Act
        var has = PolicyEdit.Has(_policy, Guid.NewGuid(), Days(DayOfWeek.Monday), 1);

        // Assert
        has.ShouldBeFalse();
    }

    private static HashSet<DayOfWeek> Days(params DayOfWeek[] days) => [.. days];
}
