using Microsoft.AspNetCore.DataProtection;

namespace Brushka.Web.Host.SessionKeys;

internal sealed class SessionKeyProbe : ISessionKeyProbe
{
    private const string Purpose = "Brushka.Web.Host.SessionKeys.Probe";

    private readonly IDataProtector _protector;

    public SessionKeyProbe(IDataProtectionProvider keys)
    {
        _protector = keys.CreateProtector(Purpose);
    }

    public void EncryptTestValue() => _protector.Protect([0]);
}
