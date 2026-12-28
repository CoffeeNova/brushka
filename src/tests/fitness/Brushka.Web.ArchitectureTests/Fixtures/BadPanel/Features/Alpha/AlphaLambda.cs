using Brushka.Web.ArchitectureTests.Fixtures.BadPanel.Features.Beta;

namespace Brushka.Web.ArchitectureTests.Fixtures.BadPanel.Features.Alpha;

public sealed class AlphaLambda
{
    public static Func<Task<int>> Count(int first) =>
        async () =>
        {
            await Task.Yield();
            return first + BetaService.Count();
        };
}
