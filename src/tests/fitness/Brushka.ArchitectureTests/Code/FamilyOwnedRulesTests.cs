using ArchUnitNET.Loader;

namespace Brushka.ArchitectureTests.Code;

public sealed class FamilyOwnedRulesTests
{
    private const string Root = "Brushka.FamilyOwnedFixtures.Domain";

    [Test]
    public void FamilyOwnedMarkerViolations_ReturnsNone_WhenRealCodeIsScanned()
    {
        // Act
        var violations = CodeRules.FamilyOwnedMarkerViolations(ServerArchitecture.Instance, "Brushka");

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void FamilyOwnedMarkerViolations_ReportsOnlyUnmarkedDomainTypes_WhenFixturesAreScanned()
    {
        // Act
        var violations = CodeRules.FamilyOwnedMarkerViolations(FixtureArchitecture.Instance, "Brushka");

        // Assert
        violations
            .Select(violation => violation.Project)
            .Order()
            .ShouldBe([$"{Root}.EntityEvent", $"{Root}.UnmarkedEntity", $"{Root}.UnmarkedHolder+UnmarkedNested"]);
    }

    [Test]
    public void FamilyOwnedMarkerViolations_Throws_WhenArchitectureHasNoTypes()
    {
        // Arrange
        var empty = new ArchLoader().Build();

        // Act
        var act = () => CodeRules.FamilyOwnedMarkerViolations(empty, "Brushka");

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    [Test]
    public void FamilyRootViolations_ReturnsNone_WhenRealCodeIsScanned()
    {
        // Act
        var violations = CodeRules.FamilyRootViolations(ServerArchitecture.Instance, "Brushka");

        // Assert
        violations.ShouldBeEmpty();
    }

    [Test]
    public void FamilyRootViolations_ReportsOnlyRootsOutsideFamiliesDomain_WhenFixturesAreScanned()
    {
        // Act
        var violations = CodeRules.FamilyRootViolations(FixtureArchitecture.Instance, "Brushka.FamilyOwnedFixtures");

        // Assert
        violations.Select(violation => violation.Project).ShouldBe([$"{Root}.MisplacedFamilyRoot"]);
    }

    [Test]
    public void FamilyRootViolations_Throws_WhenArchitectureHasNoTypes()
    {
        // Arrange
        var empty = new ArchLoader().Build();

        // Act
        var act = () => CodeRules.FamilyRootViolations(empty, "Brushka");

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    [TestCase("Brushka.Identity.Domain.Devices.DeviceIdentity", true)]
    [TestCase("Brushka.Identity.Domain.Devices.OtherIdentity", false)]
    [TestCase("Brushka.Families.Domain.Members.FamilyMember", false)]
    [TestCase("Brushka.Identity.Domain.Devices.DeviceIdentity+Nested", false)]
    public void IsFamilyOwnedExemption_MatchesOnlyDeviceIdentity_WhenTypeNameIsGiven(string typeFullName, bool expected)
    {
        // Act
        var result = CodeRules.IsFamilyOwnedExemption(typeFullName);

        // Assert
        result.ShouldBe(expected);
    }
}
