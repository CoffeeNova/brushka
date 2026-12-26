using System.Security.Cryptography;
using Brushka.Windows.Application.Credentials;

namespace Brushka.Windows.Infrastructure.Credentials;

internal sealed class DpapiUserDataProtection : IUserDataProtection
{
    public byte[] Protect(byte[] secret) => ProtectedData.Protect(secret, null, DataProtectionScope.CurrentUser);

    public UnprotectResult Unprotect(byte[] blob)
    {
        try
        {
            return ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException)
        {
            // Tampered, truncated, or bound to another account.
            return new CredentialUnreadableError();
        }
    }
}
