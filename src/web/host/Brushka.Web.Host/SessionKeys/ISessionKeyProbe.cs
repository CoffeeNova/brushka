namespace Brushka.Web.Host.SessionKeys;

internal interface ISessionKeyProbe
{
    /// <exception cref="System.Security.Cryptography.CryptographicException">No session key is usable.</exception>
    void EncryptTestValue();
}
