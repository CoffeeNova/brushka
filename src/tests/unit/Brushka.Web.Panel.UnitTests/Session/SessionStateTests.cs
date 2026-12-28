using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Bootstrap;
using Brushka.Web.Panel.Session;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Session;

public sealed class SessionStateTests
{
    private static readonly SessionStatus[] _notSignedIn =
    [
        new SessionStarting(),
        new SignedOut(),
        new SessionEnded(),
        new ServiceUnavailable(),
    ];

    [Test]
    public void SessionLost_EndsSession_WhenParentIsSignedIn()
    {
        // Arrange
        var state = new SessionState();
        state.Set(new SignedIn("Anna"));

        // Act
        state.SessionLost();

        // Assert
        state.Status.ShouldBe(new SessionEnded());
    }

    [Test]
    public void SessionLost_NotifiesOnce_WhenSeveralRequestsFail()
    {
        // Arrange
        var state = new SessionState();
        state.Set(new SignedIn("Anna"));
        var changes = 0;
        state.Changed += (_, _) => changes++;

        // Act
        state.SessionLost();
        state.SessionLost();
        state.SessionLost();

        // Assert
        changes.ShouldBe(1);
    }

    [Test]
    public void SessionLost_ChangesNothing_WhenNobodyIsSignedIn([Range(0, 3)] int index)
    {
        // Arrange
        var state = new SessionState();
        state.Set(_notSignedIn[index]);
        var changes = 0;
        state.Changed += (_, _) => changes++;

        // Act
        state.SessionLost();

        // Assert
        state.Status.ShouldBe(_notSignedIn[index]);
        changes.ShouldBe(0);
    }

    [Test]
    public void SessionLost_EndsSession_WhenListenerComesFromServices()
    {
        // Arrange
        using var services = new ServiceCollection().AddPanel("https://panel.test/").BuildServiceProvider();
        var state = services.GetRequiredService<ISessionState>();
        services.GetRequiredService<ISessionStatusWriter>().Set(new SignedIn("Anna"));

        // Act
        services.GetRequiredService<ISessionLossListener>().SessionLost();

        // Assert
        state.Status.ShouldBe(new SessionEnded());
    }
}
