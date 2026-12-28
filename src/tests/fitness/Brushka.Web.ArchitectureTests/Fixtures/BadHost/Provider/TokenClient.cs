using Brushka.Web.ArchitectureTests.Fixtures.BadHost.SignIn;

namespace Brushka.Web.ArchitectureTests.Fixtures.BadHost.Provider;

public sealed class TokenClient
{
    public required Endpoints Endpoints { get; init; }
}
