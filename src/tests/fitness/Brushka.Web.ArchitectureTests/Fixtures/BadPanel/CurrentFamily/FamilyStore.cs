using Brushka.Web.ArchitectureTests.Fixtures.BadPanel.Features.Beta;

namespace Brushka.Web.ArchitectureTests.Fixtures.BadPanel.CurrentFamily;

public sealed class FamilyStore
{
    public required BetaService Beta { get; init; }
}
