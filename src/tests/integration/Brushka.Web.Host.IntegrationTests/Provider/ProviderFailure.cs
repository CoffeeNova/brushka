namespace Brushka.Web.Host.IntegrationTests.Provider;

internal enum ProviderFailure
{
    None,
    RefuseAuthorization,
    NoRefreshToken,
    RefuseRenewal,
    Unavailable,
    RefuseRevocation,
}
