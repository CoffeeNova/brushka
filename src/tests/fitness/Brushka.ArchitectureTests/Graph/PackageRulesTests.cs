namespace Brushka.ArchitectureTests.Graph;

public sealed class PackageRulesTests
{
    // Every project kind that ForbiddenPackages constrains.
    private static readonly string[] _checkedKinds =
    [
        "BuildingBlock.Domain",
        "Module.Domain",
        "Module.Application",
        "Module.Contracts",
        "Windows.Domain",
        "Windows.Application",
        "Windows.Contracts",
        "Windows.Service",
        "Windows.Agent",
        "Shared.Policy",
    ];

    [Test]
    public void ForbiddenPackages_ReturnsNone_WhenRealGraphIsLoaded()
    {
        // Arrange
        var graph = RealGraph.Value;
        _checkedKinds.ShouldBeSubsetOf(graph.KindShapes, "The real graph lacks project kinds this rule checks.");

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase("Brushka.BuildingBlocks.Domain", "Any.Package")]
    [TestCase("Brushka.Devices.Domain", "Microsoft.EntityFrameworkCore")]
    [TestCase("Brushka.Devices.Domain", "Npgsql.EntityFrameworkCore.PostgreSQL")]
    [TestCase("Brushka.Devices.Domain", "Mediator.Abstractions")]
    [TestCase("Brushka.Devices.Domain", "Ardalis.Specification")]
    [TestCase("Brushka.Devices.Domain", "Microsoft.AspNetCore.Http")]
    [TestCase("Brushka.Devices.Application", "Microsoft.EntityFrameworkCore.Relational")]
    [TestCase("Brushka.Devices.Application", "Microsoft.AspNetCore.Mvc.Core")]
    [TestCase("Brushka.Devices.Application", "Npgsql")]
    [TestCase("Brushka.Devices.Contracts", "Microsoft.EntityFrameworkCore")]
    [TestCase("Brushka.Devices.Contracts", "Any.Package")]
    [TestCase("Brushka.Windows.Domain", "Microsoft.Extensions.Http.Resilience")]
    [TestCase("Brushka.Windows.Application", "Microsoft.Extensions.Http.Resilience")]
    [TestCase("Brushka.Windows.Contracts", "Microsoft.Extensions.Http.Resilience")]
    [TestCase("Brushka.Windows.Service", "Microsoft.Extensions.Http.Resilience")]
    [TestCase("Brushka.Windows.Agent", "Microsoft.Extensions.Http.Resilience")]
    [TestCase("Brushka.Shared.Policy", "Any.Package")]
    [TestCase("Brushka.Shared.Policy", "NodaTime.Serialization.SystemTextJson")]
    public void ForbiddenPackages_ReportsViolation_WhenPackageIsPlanted(string project, string package)
    {
        // Arrange
        var graph = RealGraph.Value.WithPackage(project, package);

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        var violation = violations.ShouldHaveSingleItem();
        violation.Project.ShouldBe(project);
        violation.Detail.ShouldContain(package);
    }

    [TestCase("Brushka.BuildingBlocks.Domain")]
    [TestCase("Brushka.Devices.Domain")]
    [TestCase("Brushka.Devices.Application")]
    [TestCase("Brushka.Devices.Contracts")]
    [TestCase("Brushka.Shared.Policy")]
    public void ForbiddenPackages_ReportsViolation_WhenAspNetCoreFrameworkIsPlanted(string project)
    {
        // Arrange
        var graph = RealGraph.Value.WithFrameworkReference(project, "Microsoft.AspNetCore.App");

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        var violation = violations.ShouldHaveSingleItem();
        violation.Project.ShouldBe(project);
        violation.Detail.ShouldContain("Microsoft.AspNetCore.App");
    }

    [TestCase("Ardalis.Specification")]
    [TestCase("Mediator.Abstractions")]
    public void ForbiddenPackages_ReturnsNone_WhenApplicationUsesAllowedPackage(string package)
    {
        // Arrange
        var graph = RealGraph.Value.WithPackage("Brushka.Devices.Application", package);

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [TestCase("Brushka.Devices.Infrastructure")]
    [TestCase("Brushka.Devices.Api")]
    public void ForbiddenPackages_ReturnsNone_WhenOuterLayerUsesAnyPackage(string project)
    {
        // Arrange
        var graph = RealGraph.Value.WithPackage(project, "Any.Package");

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void ForbiddenPackages_ReturnsNone_WhenWindowsInfrastructureUsesResiliencePackage()
    {
        // Arrange
        var graph = RealGraph.Value.WithPackage(
            "Brushka.Windows.Infrastructure",
            "Microsoft.Extensions.Http.Resilience"
        );

        // Act
        var violations = PackageRules.ForbiddenPackages(graph);

        // Assert
        violations.ShouldBeEmpty();
    }
}
