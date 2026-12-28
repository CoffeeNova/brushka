using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace Brushka.Web.ArchitectureTests;

public sealed class PlantedViolationTests
{
    private const string Fixtures = "Brushka.Web.ArchitectureTests.Fixtures";
    private const string BadPanel = $"{Fixtures}.BadPanel";
    private const string BadHost = $"{Fixtures}.BadHost";
    private const string Beta = $"{BadPanel}.Features.Beta";

    private static readonly Architecture _fixtures = new ArchLoader()
        .LoadAssemblies(typeof(PlantedViolationTests).Assembly)
        .Build();

    [TestCase("AlphaService", "BetaService", TestName = "Violations_ReportsUse_WhenFeatureUsesOtherFeatureInCode")]
    [TestCase("AlphaLambda", "BetaService", TestName = "Violations_ReportsUse_WhenFeatureUsesOtherFeatureInLambda")]
    [TestCase("AlphaScreen", "BetaCard", TestName = "Violations_ReportsUse_WhenFeatureUsesOtherFeatureInMarkup")]
    [TestCase("AlphaList", "BetaCard", TestName = "Violations_ReportsUse_WhenFeatureUsesOtherFeatureInChildContent")]
    public void Violations_ReportsUse_WhenFeatureUsesOtherFeature(string user, string used)
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(
            $"{BadPanel}.Features.Alpha.{user} in Features.Alpha uses {Beta}.{used} in Features.Beta"
        );
    }

    // Razor puts the use of a generic component into a generated type outside the namespace of the panel.
    [Test]
    public void Violations_ReportsUse_WhenFeatureUsesGenericComponentOfOtherFeature()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(violation =>
            violation.Contains(".Features.Alpha.AlphaTable.TypeInference in Features.Alpha uses")
            && violation.Contains($"{Beta}.BetaTable")
        );
    }

    [Test]
    public void Violations_ReportsUse_WhenHostFolderUsesForbiddenFolder()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, HostFolderTests.Table(BadHost));

        // Assert
        violations.ShouldBe([$"{BadHost}.Provider.TokenClient in Provider uses {BadHost}.SignIn.Endpoints in SignIn"]);
    }

    [Test]
    public void Violations_ReportsUse_WhenUiUsesContracts()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(
            $"{BadPanel}.Ui.UiCard in Ui uses Brushka.Shared.Contracts.Panel.SignedInParentResponse"
        );
    }

    [Test]
    public void Violations_ReportsUse_WhenCurrentFamilyUsesFeature()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(
            $"{BadPanel}.CurrentFamily.FamilyStore in CurrentFamily uses {Beta}.BetaService in Features.Beta"
        );
    }

    [Test]
    public void Violations_ReportsUse_WhenSessionUsesCurrentFamily()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(
            $"{BadPanel}.Session.Starter in Session uses {BadPanel}.CurrentFamily.FamilyStore in CurrentFamily"
        );
    }

    [Test]
    public void Violations_ReportsType_WhenFolderIsUnknown()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain(
            $"{BadPanel}.Services.Helper is in the folder Services, which the table does not name"
        );
    }

    [Test]
    public void Violations_ReportsType_WhenTypeIsInTheRoot()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable(BadPanel));

        // Assert
        violations.ShouldContain($"{BadPanel}.Stray is outside the folders of the table");
    }

    [Test]
    public void Violations_ReportsNothing_WhenDependenciesAreAllowed()
    {
        // Act
        var violations = FolderRules.Violations(_fixtures, PanelTable($"{Fixtures}.GoodPanel"));

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void Violations_Throws_WhenTableMatchesNoType()
    {
        // Act and Assert
        Should.Throw<InvalidOperationException>(() =>
            FolderRules.Violations(_fixtures, PanelTable($"{Fixtures}.NoPanel"))
        );
    }

    private static FolderTable PanelTable(string root) => PanelFolderTests.Table(root);
}
