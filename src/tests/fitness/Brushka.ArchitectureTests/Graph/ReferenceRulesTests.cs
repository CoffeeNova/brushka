namespace Brushka.ArchitectureTests.Graph;

public sealed class ReferenceRulesTests
{
    private const string NothingToCheck = "The real graph lacks project kinds this rule checks.";

    // Every project kind whose outgoing references the allowlist in ReferenceRules.IsAllowed constrains.
    private static readonly string[] _allowlistKinds =
    [
        "Host",
        "BuildingBlock.Domain",
        "BuildingBlock.Application",
        "BuildingBlock.Infrastructure",
        "BuildingBlock.Api",
        "Module.Domain",
        "Module.Contracts",
        "Module.Application",
        "Module.Infrastructure",
        "Module.Api",
        "Shared.Contracts",
        "Shared.Policy",
        "Web.Panel",
        "Web.Host",
        "Windows.Domain",
        "Windows.Contracts",
        "Windows.Application",
        "Windows.Infrastructure",
        "Windows.Service",
        "Windows.Agent",
    ];

    private static readonly string[] _webKinds = ["Web.Panel", "Web.Host"];

    private static readonly string[] _portableWindowsKinds = ["Windows.Domain", "Windows.Application"];

    [Test]
    public void DisallowedReferences_ReturnsNone_WhenRealGraphIsLoaded()
    {
        // Arrange
        var graph = RealGraph.Value;
        _allowlistKinds.ShouldBeSubsetOf(graph.KindShapes, NothingToCheck);

        // Act
        var violations = ReferenceRules.DisallowedReferences(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void SharedReachingOutward_ReturnsNone_WhenRealGraphIsLoaded()
    {
        // Arrange
        var graph = RealGraph.Value;
        graph.KindShapes.ShouldContain(shape => shape.StartsWith("Shared.", StringComparison.Ordinal), NothingToCheck);

        // Act
        var violations = ReferenceRules.SharedReachingOutward(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void PlatformLayersReachingWindowsTargets_ReturnsNone_WhenRealGraphIsLoaded()
    {
        // Arrange
        var graph = RealGraph.Value;
        _portableWindowsKinds.ShouldBeSubsetOf(graph.KindShapes, NothingToCheck);

        // Act
        var violations = ReferenceRules.PlatformLayersReachingWindowsTargets(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase("Brushka.Devices.Domain", "Brushka.Devices.Infrastructure")]
    [TestCase("Brushka.Devices.Application", "Brushka.Families.Domain")]
    [TestCase("Brushka.Devices.Application", "Brushka.Families.Infrastructure")]
    [TestCase("Brushka.Devices.Application", "Brushka.Families.Api")]
    [TestCase("Brushka.Devices.Application", "Brushka.Families.Application")]
    [TestCase("Brushka.Devices.Contracts", "Brushka.BuildingBlocks.Domain")]
    [TestCase("Brushka.Devices.Api", "Brushka.BuildingBlocks.Infrastructure")]
    [TestCase("Brushka.BuildingBlocks.Domain", "Brushka.BuildingBlocks.Application")]
    [TestCase("Brushka.BuildingBlocks.Contracts", "Brushka.BuildingBlocks.Domain")]
    [TestCase("Brushka.BuildingBlocks.Application", "Brushka.Devices.Contracts")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Web.Panel")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Devices.Domain")]
    [TestCase("Brushka.Devices.Contracts", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Devices.Infrastructure", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Devices.Api", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Devices.Domain", "Brushka.Shared.Theming")]
    [TestCase("Brushka.Devices.Application", "Brushka.Shared.Theming")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Shared.Contracts")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Shared.Theming")]
    [TestCase("Brushka.Windows.Agent", "Brushka.Windows.Domain")]
    [TestCase("Brushka.Windows.Agent", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Windows.Domain", "Brushka.Windows.Infrastructure")]
    [TestCase("Brushka.Devices.Application", "Brushka.BuildingBlocks.Infrastructure")]
    [TestCase("Brushka.Devices.Application", "Brushka.BuildingBlocks.Api")]
    [TestCase("Brushka.Windows.Contracts", "Brushka.Windows.Domain")]
    [TestCase("Brushka.Windows.Service", "Brushka.Windows.Domain")]
    [TestCase("Brushka.Windows.Service", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Windows.Application", "Brushka.Windows.Infrastructure")]
    [TestCase("Brushka.Windows.Application", "Brushka.BuildingBlocks.Domain")]
    [TestCase("Brushka.Windows.Infrastructure", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Host", "Brushka.Web.Panel")]
    [TestCase("Brushka.Host", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Web.Panel", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Web.Panel", "Brushka.Host")]
    [TestCase("Brushka.Web.Panel", "Brushka.Devices.Contracts")]
    [TestCase("Brushka.Web.Panel", "Brushka.BuildingBlocks.Contracts")]
    [TestCase("Brushka.Web.Panel", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Web.Host", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Web.Host", "Brushka.Host")]
    [TestCase("Brushka.Web.Host", "Brushka.Devices.Contracts")]
    [TestCase("Brushka.Web.Host", "Brushka.BuildingBlocks.Contracts")]
    [TestCase("Brushka.Web.Host", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Web.Panel", "Brushka.Web.Host")]
    public void DisallowedReferences_ReportsViolation_WhenReferenceIsPlanted(string from, string to)
    {
        // Arrange
        var graph = RealGraph.Value.WithReference(from, to);

        // Act
        var violations = ReferenceRules.DisallowedReferences(graph);

        // Assert
        var violation = violations.ShouldHaveSingleItem();
        violation.Project.ShouldBe(from);
        violation.Detail.ShouldContain(to);
    }

    [Test]
    public void DisallowedReferences_ReturnsNone_WhenApplicationReferencesAnotherModulesContracts()
    {
        // Arrange
        var graph = RealGraph.Value.WithReference("Brushka.Devices.Application", "Brushka.Families.Contracts");

        // Act
        var violations = ReferenceRules.DisallowedReferences(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase("Brushka.Windows.Service", "Brushka.Windows.Infrastructure")]
    [TestCase("Brushka.Windows.Infrastructure", "Brushka.Windows.Domain")]
    [TestCase("Brushka.Windows.Application", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Host", "Brushka.Devices.Api")]
    [TestCase("Brushka.Devices.Domain", "Brushka.BuildingBlocks.Contracts")]
    [TestCase("Brushka.Devices.Domain", "Brushka.Shared.Policy")]
    [TestCase("Brushka.Devices.Application", "Brushka.Shared.Policy")]
    public void DisallowedReferences_ReturnsNone_WhenAllowedReferenceIsPlanted(string from, string to)
    {
        // Arrange
        var graph = RealGraph.Value.WithReference(from, to);

        // Act
        var violations = ReferenceRules.DisallowedReferences(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void DisallowedReferences_ReportsViolation_WhenReferencedProjectIsNotUnderSrc()
    {
        // Arrange
        var graph = RealGraph.Value.WithReference("Brushka.Devices.Domain", "Brushka.Nope");

        // Act
        var violations = ReferenceRules.DisallowedReferences(graph);

        // Assert
        var violation = violations.ShouldHaveSingleItem();
        violation.Project.ShouldBe("Brushka.Devices.Domain");
        violation.Detail.ShouldContain("Brushka.Nope");
        violation.Detail.ShouldContain("not a project under src/");
    }

    [TestCase("Brushka.Shared.Policy", "Brushka.Windows.Contracts")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Web.Panel")]
    [TestCase("Brushka.Shared.Policy", "Brushka.Devices.Domain")]
    public void SharedReachingOutward_ReportsViolation_WhenSharedReferencesOutsideShared(string from, string to)
    {
        // Arrange
        var graph = RealGraph.Value.WithReference(from, to);

        // Act
        var violations = ReferenceRules.SharedReachingOutward(graph);

        // Assert
        var violation = violations.ShouldHaveSingleItem();
        violation.Project.ShouldBe(from);
        violation.Detail.ShouldContain(to);
    }

    [Test]
    public void SharedReachingOutward_ReportsSharedProject_WhenOutsideProjectIsReachedThroughAnotherSharedProject()
    {
        // Arrange
        var graph = RealGraph
            .Value.WithReference("Brushka.Shared.Policy", "Brushka.Shared.Theming")
            .WithReference("Brushka.Shared.Theming", "Brushka.Windows.Contracts");

        // Act
        var violations = ReferenceRules.SharedReachingOutward(graph);

        // Assert
        violations.Select(violation => violation.Project).ShouldContain("Brushka.Shared.Policy");
    }

    [Test]
    public void WebReachingForbiddenProjects_ReturnsNone_WhenRealGraphIsLoaded()
    {
        // Arrange
        var graph = RealGraph.Value;
        _webKinds.ShouldBeSubsetOf(graph.KindShapes, NothingToCheck);

        // Act
        var violations = ReferenceRules.WebReachingForbiddenProjects(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase("Brushka.Shared.Policy")]
    [TestCase("Brushka.Devices.Contracts")]
    public void WebReachingForbiddenProjects_ReportsPanelAndHost_WhenSharedContractsReferencesForbiddenProject(
        string forbidden
    )
    {
        // Arrange
        var graph = RealGraph.Value.WithReference("Brushka.Shared.Contracts", forbidden);

        // Act
        var violations = ReferenceRules.WebReachingForbiddenProjects(graph);

        // Assert
        violations
            .Select(violation => violation.Project)
            .ShouldBe(["Brushka.Web.Panel", "Brushka.Web.Host"], ignoreOrder: true);
        violations.ShouldAllBe(violation => violation.Detail.Contains(forbidden));
    }

    [Test]
    public void PlatformLayersReachingWindowsTargets_ReportsApplication_WhenReferencedProjectTargetsWindows()
    {
        // Arrange
        var graph = RealGraph.Value.WithTargetFramework("Brushka.Windows.Contracts", "net11.0-windows");

        // Act
        var violations = ReferenceRules.PlatformLayersReachingWindowsTargets(graph);

        // Assert
        var violation = violations.Single(violation => violation.Project == "Brushka.Windows.Application");
        violation.Detail.ShouldContain("Brushka.Windows.Contracts");
    }

    [Test]
    public void PlatformLayersReachingWindowsTargets_ReportsApplication_WhenWindowsTargetIsReachedTransitively()
    {
        // Arrange
        var graph = RealGraph.Value.WithReference("Brushka.Windows.Contracts", "Brushka.Windows.Infrastructure");

        // Act
        var violations = ReferenceRules.PlatformLayersReachingWindowsTargets(graph);

        // Assert
        var violation = violations.Single(violation => violation.Project == "Brushka.Windows.Application");
        violation.Detail.ShouldContain("Brushka.Windows.Infrastructure");
    }

    [Test]
    public void PlatformLayersReachingWindowsTargets_ReportsDomain_WhenItTargetsWindowsItself()
    {
        // Arrange
        var graph = RealGraph.Value.WithTargetFramework("Brushka.Windows.Domain", "net11.0-windows");

        // Act
        var violations = ReferenceRules.PlatformLayersReachingWindowsTargets(graph);

        // Assert
        violations.Select(violation => violation.Project).ShouldContain("Brushka.Windows.Domain");
    }
}
