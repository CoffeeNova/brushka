namespace Brushka.Windows.Application.Time;

internal interface IServiceClock
{
    ClockReading Read();

    // Once the time is verified, it only supplies a missing time zone.
    void Restore(DateTimeOffset? lastKnownAt, string? timeZoneId);

    void Synchronize(DateTimeOffset serverTime, string timeZoneId);

    /// <summary>The day is unknown until the next time zone arrives.</summary>
    void ForgetTimeZone();
}
