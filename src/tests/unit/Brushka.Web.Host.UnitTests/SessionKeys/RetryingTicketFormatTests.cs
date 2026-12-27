using System.Security.Claims;
using Brushka.Web.Host.SessionKeys;
using Microsoft.AspNetCore.Authentication;

namespace Brushka.Web.Host.UnitTests.SessionKeys;

public sealed class RetryingTicketFormatTests
{
    private const string Text = "protected";
    private const string Purpose = "purpose";

    private static readonly AuthenticationTicket _ticket = new(new ClaimsPrincipal(), "Cookie");

    private ISecureDataFormat<AuthenticationTicket> _inner;
    private RetryingTicketFormat _format;

    [SetUp]
    public void CreateFormat()
    {
        _inner = Substitute.For<ISecureDataFormat<AuthenticationTicket>>();
        _format = new RetryingTicketFormat(_inner);
    }

    [Test]
    public void Unprotect_ReturnsTicket_WhenFirstAttemptFails([Values] bool withPurpose)
    {
        // Arrange
        SetAttempts(null, _ticket);

        // Act
        var ticket = Unprotect(withPurpose);

        // Assert
        ticket.ShouldBeSameAs(_ticket);
    }

    [Test]
    public void Unprotect_ReturnsNull_WhenBothAttemptsFail([Values] bool withPurpose)
    {
        // Arrange
        SetAttempts(null, null, _ticket);

        // Act
        var ticket = Unprotect(withPurpose);

        // Assert
        ticket.ShouldBeNull();
        _inner.ReceivedCalls().Count().ShouldBe(2);
    }

    [Test]
    public void Unprotect_CallsInnerOnce_WhenTicketIsRead([Values] bool withPurpose)
    {
        // Arrange
        SetAttempts(_ticket);

        // Act
        var ticket = Unprotect(withPurpose);

        // Assert
        ticket.ShouldBeSameAs(_ticket);
        _inner.ReceivedCalls().Count().ShouldBe(1);
    }

    private AuthenticationTicket? Unprotect(bool withPurpose) =>
        withPurpose ? _format.Unprotect(Text, Purpose) : _format.Unprotect(Text);

    private void SetAttempts(params AuthenticationTicket?[] results)
    {
        _inner.Unprotect(Text).Returns(results[0], results[1..]);
        _inner.Unprotect(Text, Purpose).Returns(results[0], results[1..]);
        _inner.ClearReceivedCalls();
    }
}
