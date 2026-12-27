using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Brushka.Web.Host.IntegrationTests.SessionKeys;

// Session keys that work until FailNextUnprotects or StopWorking is called.
internal sealed class UnreliableKeys
{
    private readonly IDataProtector _inner = new EphemeralDataProtectionProvider().CreateProtector("test");
    private int _failures;
    private bool _stopped;

    public UnreliableKeys()
    {
        var protector = Substitute.For<IDataProtector>();
        protector.CreateProtector(Arg.Any<string>()).Returns(protector);
        protector.Protect(Arg.Any<byte[]>()).Returns(call => Protect(call.Arg<byte[]>()));
        protector.Unprotect(Arg.Any<byte[]>()).Returns(call => Unprotect(call.Arg<byte[]>()));
        Provider = protector;
    }

    public IDataProtectionProvider Provider { get; }

    public void FailNextUnprotects(int count) => _failures = count;

    public void StopWorking() => _stopped = true;

    private byte[] Protect(byte[] data) => _stopped ? throw new CryptographicException() : _inner.Protect(data);

    private byte[] Unprotect(byte[] data) =>
        _stopped || _failures-- > 0 ? throw new CryptographicException() : _inner.Unprotect(data);
}
