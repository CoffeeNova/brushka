using Brushka.Windows.Application.Time;

namespace Brushka.Windows.UnitTests.Time;

internal sealed class FakeUptimeClock : IUptimeClock
{
    public TimeSpan Elapsed { get; private set; } = TimeSpan.FromHours(2);

    public void Advance(TimeSpan by) => Elapsed += by;
}
