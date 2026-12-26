using Brushka.Web.Host.Provider;

namespace Brushka.Web.Host.Sessions;

internal union CurrentTokensResult(SessionTokens, SessionRefusedError, ProviderUnavailableError);
