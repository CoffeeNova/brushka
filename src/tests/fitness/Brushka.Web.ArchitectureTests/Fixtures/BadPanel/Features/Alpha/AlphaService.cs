using Brushka.Web.ArchitectureTests.Fixtures.BadPanel.Features.Beta;

namespace Brushka.Web.ArchitectureTests.Fixtures.BadPanel.Features.Alpha;

public sealed class AlphaService
{
    public static int Count() => BetaService.Count();
}
