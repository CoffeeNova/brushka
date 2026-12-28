using Brushka.Web.ArchitectureTests.Fixtures.GoodPanel.Addresses;
using Brushka.Web.ArchitectureTests.Fixtures.GoodPanel.Api;
using Brushka.Web.ArchitectureTests.Fixtures.GoodPanel.CurrentFamily;
using Brushka.Web.ArchitectureTests.Fixtures.GoodPanel.Ui;

namespace Brushka.Web.ArchitectureTests.Fixtures.GoodPanel.Features.Alpha;

public sealed class AlphaScreen
{
    public required AlphaCard Own { get; init; }

    public required Card Card { get; init; }

    public required Client Client { get; init; }

    public required Family Family { get; init; }

    public required Address Link { get; init; }
}
