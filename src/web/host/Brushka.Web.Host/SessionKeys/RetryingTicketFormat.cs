using Microsoft.AspNetCore.Authentication;

namespace Brushka.Web.Host.SessionKeys;

internal sealed class RetryingTicketFormat : ISecureDataFormat<AuthenticationTicket>
{
    private readonly ISecureDataFormat<AuthenticationTicket> _inner;

    public RetryingTicketFormat(ISecureDataFormat<AuthenticationTicket> inner)
    {
        _inner = inner;
    }

    public string Protect(AuthenticationTicket data) => _inner.Protect(data);

    public string Protect(AuthenticationTicket data, string? purpose) => _inner.Protect(data, purpose);

    public AuthenticationTicket? Unprotect(string? protectedText) =>
        _inner.Unprotect(protectedText) ?? _inner.Unprotect(protectedText);

    public AuthenticationTicket? Unprotect(string? protectedText, string? purpose) =>
        _inner.Unprotect(protectedText, purpose) ?? _inner.Unprotect(protectedText, purpose);
}
