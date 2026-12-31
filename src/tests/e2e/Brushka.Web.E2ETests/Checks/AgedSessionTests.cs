using Brushka.E2ETests.Support.Login;
using Brushka.Web.E2ETests.Browsing;
using Brushka.Web.E2ETests.Scenarios;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Checks;

public sealed class AgedSessionTests
{
    private readonly InvalidOperationException _failure = new("sign-in failed");

    [Test]
    public async Task Begin_DoesNotThrow_WhenSignInFails()
    {
        // Arrange
        await using var session = new AgedSession(_ => Task.FromException<PanelBrowser>(_failure), TimeProvider.System);

        // Act
        var begin = session.Begin(CancellationToken.None);

        // Assert
        await Should.NotThrowAsync(begin);
    }

    [Test]
    public async Task WaitUntilRenewalIsDue_ThrowsSignInError_WhenSignInFailed()
    {
        // Arrange
        await using var session = new AgedSession(_ => Task.FromException<PanelBrowser>(_failure), TimeProvider.System);
        await session.Begin(CancellationToken.None);

        // Act and Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            session.WaitUntilRenewalIsDue(CancellationToken.None)
        );
        error.InnerException.ShouldBeSameAs(_failure);
    }

    [Test]
    public async Task WaitUntilRenewalIsDue_Waits_WhenSessionIsYoung()
    {
        // Arrange
        var clock = new FakeTimeProvider();
        await using var session = new AgedSession(OpenBrowser, clock);
        await session.Begin(CancellationToken.None);

        // Act
        var wait = session.WaitUntilRenewalIsDue(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(629));

        // Assert
        wait.IsCompleted.ShouldBeFalse();
    }

    [Test]
    public async Task WaitUntilRenewalIsDue_ReturnsBrowser_WhenRenewalIsDue()
    {
        // Arrange
        var clock = new FakeTimeProvider();
        await using var session = new AgedSession(OpenBrowser, clock);
        await session.Begin(CancellationToken.None);

        // Act
        var wait = session.WaitUntilRenewalIsDue(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(630));
        var browser = await wait.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        browser.ShouldNotBeNull();
    }

    [Test]
    public async Task WaitUntilRenewalIsDue_SignsInAgain_WhenSessionIsTooOld()
    {
        // Arrange
        var clock = new FakeTimeProvider();
        var signIns = 0;
        await using var session = new AgedSession(
            token =>
            {
                signIns++;
                return OpenBrowser(token);
            },
            clock
        );
        await session.Begin(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(841));

        // Act
        var wait = session.WaitUntilRenewalIsDue(CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(629));

        // Assert
        signIns.ShouldBe(2);
        wait.IsCompleted.ShouldBeFalse();
    }

    private static Task<PanelBrowser> OpenBrowser(CancellationToken cancellationToken) =>
        PanelBrowser.Open(
            Substitute.For<IBrowser>(),
            new PasswordPacer(TimeProvider.System),
            new FailureEvidence(null, nameof(AgedSessionTests))
        );
}
