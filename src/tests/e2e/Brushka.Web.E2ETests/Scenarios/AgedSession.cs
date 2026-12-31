using Brushka.Web.E2ETests.Browsing;

namespace Brushka.Web.E2ETests.Scenarios;

// Signed in when the run starts, so a part of the wait passes while other scenarios run.
internal sealed class AgedSession : IAsyncDisposable
{
    // The host renews a token of 15 minutes when less than 5 minutes are left.
    private static readonly TimeSpan _minAge = TimeSpan.FromSeconds(630);
    private static readonly TimeSpan _maxAge = TimeSpan.FromMinutes(14);

    private readonly Func<CancellationToken, Task<PanelBrowser>> _signIn;
    private readonly TimeProvider _time;
    private PanelBrowser? _browser;
    private Exception? _failure;
    private long _signedInAt;

    public AgedSession(Func<CancellationToken, Task<PanelBrowser>> signIn, TimeProvider time)
    {
        _signIn = signIn;
        _time = time;
    }

    // Never throws: a failure here must fail only the scenario that waits for the session, which reports it.
    public async Task Begin(CancellationToken cancellationToken)
    {
        try
        {
            _browser = await _signIn(cancellationToken);
            _signedInAt = _time.GetTimestamp();
        }
        catch (Exception exception)
        {
            _failure = exception;
        }
    }

    public async Task<PanelBrowser> WaitUntilRenewalIsDue(CancellationToken cancellationToken)
    {
        if (_browser is null)
            throw new InvalidOperationException("The sign-in at the start of the run failed.", _failure);
        var remaining = _minAge - _time.GetElapsedTime(_signedInAt);
        if (remaining > TimeSpan.Zero)
            await Task.Delay(remaining, _time, cancellationToken);
        if (_time.GetElapsedTime(_signedInAt) > _maxAge)
            throw new InvalidOperationException("The run took too long: the session is older than 14 minutes.");
        return _browser;
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.DisposeAsync();
    }
}
