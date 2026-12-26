using ArchUnitNET.Loader;

namespace Brushka.ArchitectureTests.Code;

public sealed class EntityKeyRulesTests
{
    private const string DomainRoot = "Brushka.EntityKeyFixtures.Domain";
    private const string MappingRoot = "Brushka.EntityKeyFixtures.Mapping";

    private static readonly string[] _brokenMappingFixtures =
    [
        $"{MappingRoot}.GenericOverloadCaller",
        $"{MappingRoot}.HasDefaultValueSqlCaller",
        $"{MappingRoot}.LambdaCaller",
        $"{MappingRoot}.UseHiLoCaller",
        $"{MappingRoot}.UseIdentityAlwaysColumnCaller",
        $"{MappingRoot}.UseIdentityByDefaultColumnCaller",
        $"{MappingRoot}.UseIdentityColumnCaller",
        $"{MappingRoot}.UseSequenceCaller",
        $"{MappingRoot}.UseSerialColumnCaller",
        $"{MappingRoot}.ValueGeneratedOnAddCaller",
    ];

    [Test]
    public void EntityBaseViolations_ReturnsNone_WhenRealCodeIsScanned()
    {
        // Act
        var violations = CodeRules.EntityBaseViolations(ServerArchitecture.Instance, "Brushka");

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void EntityBaseViolations_ReportsOnlyDomainTypesWithIdAndNoEntityBase_WhenFixturesAreScanned()
    {
        // Act
        var violations = CodeRules.EntityBaseViolations(FixtureArchitecture.Instance, "Brushka");

        // Assert
        violations
            .Select(violation => violation.Project)
            .Order()
            .ShouldBe([$"{DomainRoot}.IdHolder+IdNested", $"{DomainRoot}.IdWithoutEntity"]);
    }

    [Test]
    public void EntityBaseViolations_Throws_WhenArchitectureHasNoTypes()
    {
        // Arrange
        var empty = new ArchLoader().Build();

        // Act
        var act = () => CodeRules.EntityBaseViolations(empty, "Brushka");

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    [Test]
    public void DatabaseGeneratedKeyViolations_ReturnsNone_WhenRealCodeIsScanned()
    {
        // Act
        var violations = CodeRules.DatabaseGeneratedKeyViolations(ServerArchitecture.Instance);

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void DatabaseGeneratedKeyViolations_ReportsOnlyBrokenFixtures_WhenFixturesAreScanned()
    {
        // Act
        var violations = CodeRules.DatabaseGeneratedKeyViolations(FixtureArchitecture.Instance);

        // Assert
        violations.Select(violation => violation.Project).Distinct().Order().ShouldBe(_brokenMappingFixtures);
    }

    [Test]
    public void DatabaseGeneratedKeyViolations_Throws_WhenArchitectureHasNoTypes()
    {
        // Arrange
        var empty = new ArchLoader().Build();

        // Act
        var act = () => CodeRules.DatabaseGeneratedKeyViolations(empty);

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }
}
