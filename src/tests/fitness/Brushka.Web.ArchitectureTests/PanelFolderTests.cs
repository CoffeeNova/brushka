using System.Reflection;
using ArchUnitNET.Loader;

namespace Brushka.Web.ArchitectureTests;

public sealed class PanelFolderTests
{
    private const string Panel = "Brushka.Web.Panel";

    [Test]
    public void Violations_ReportsNothing_WhenPanelIsScanned()
    {
        // Arrange
        var panel = new ArchLoader().LoadAssemblies(Assembly.Load(Panel)).Build();

        // Act
        var violations = FolderRules.Violations(panel, Table(Panel));

        // Assert
        violations.ShouldBeEmpty();
    }

    // ADR-0032, Folders.
    internal static FolderTable Table(string root) =>
        new(
            root,
            [
                new("Bootstrap", [FolderRow.EveryFolder]),
                new("Shell", ["Session", "Live", "Api", "Addresses", "Ui"]),
                new(FolderRow.Features, ["CurrentFamily", "Session", "Live", "Api", "Addresses", "Ui"]),
                new("CurrentFamily", ["Session", "Api", "Addresses", "Ui"]),
                new("Session", ["Api"]),
                new("Live", ["Session", "Api"]),
                new("Api", []),
                new("Addresses", []),
                new("Ui", []) { ForbiddenNamespace = "Brushka.Shared.Contracts" },
            ],
            [$"{root}.App", $"{root}._Imports", "Program", .. GeneratedLoggingTypes.All]
        );
}
