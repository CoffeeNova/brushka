namespace Brushka.Windows.Application.Credentials;

public interface ICredentialProtection
{
    byte[] Protect(byte[] secret);

    UnprotectResult Unprotect(byte[] blob);
}
