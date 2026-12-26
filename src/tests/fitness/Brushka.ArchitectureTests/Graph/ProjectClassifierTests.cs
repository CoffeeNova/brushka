namespace Brushka.ArchitectureTests.Graph;

public sealed class ProjectClassifierTests
{
    [TestCaseSource(nameof(KnownProjects))]
    public void Classify_ReturnsExpectedKind_WhenPathAndNameMatch(string directory, string name, ProjectKind expected)
    {
        // Act
        var kind = ProjectClassifier.Classify(directory, name);

        // Assert
        kind.ShouldBe(expected);
    }

    [TestCaseSource(nameof(OffPatternProjects))]
    public void Classify_ReturnsUnknown_WhenNameOrPathIsOffPattern(string directory, string name)
    {
        // Act
        var kind = ProjectClassifier.Classify(directory, name);

        // Assert
        kind.ShouldBeOfType<UnknownKind>();
    }

    private static IEnumerable<TestCaseData> KnownProjects()
    {
        yield return new TestCaseData("server/host/Brushka.Host", "Brushka.Host", new HostKind());
        yield return new TestCaseData(
            "server/building-blocks/Brushka.BuildingBlocks.Domain",
            "Brushka.BuildingBlocks.Domain",
            new BuildingBlockKind("Domain")
        );
        yield return new TestCaseData(
            "server/modules/devices/Brushka.Devices.Api",
            "Brushka.Devices.Api",
            new ModuleLayerKind("Devices", "Api")
        );
        yield return new TestCaseData(
            "server/modules/audit-log/Brushka.AuditLog.Api",
            "Brushka.AuditLog.Api",
            new ModuleLayerKind("AuditLog", "Api")
        );
        yield return new TestCaseData(
            "shared/policy/Brushka.Shared.Policy",
            "Brushka.Shared.Policy",
            new SharedKind("Policy")
        );
        yield return new TestCaseData("web/panel/Brushka.Web.Panel", "Brushka.Web.Panel", new WebKind("Panel"));
        yield return new TestCaseData("web/host/Brushka.Web.Host", "Brushka.Web.Host", new WebKind("Host"));
        yield return new TestCaseData(
            "windows/Brushka.Windows.Agent",
            "Brushka.Windows.Agent",
            new WindowsLayerKind("Agent")
        );
    }

    private static IEnumerable<TestCaseData> OffPatternProjects()
    {
        yield return new TestCaseData("server/modules/devices/Brushka.Devices.Services", "Brushka.Devices.Services");
        yield return new TestCaseData("server/modules/devices/Brushka.Families.Api", "Brushka.Families.Api");
        yield return new TestCaseData("tools/Brushka.Tools", "Brushka.Tools");
        yield return new TestCaseData("windows/Brushka.Windows.Foo", "Brushka.Windows.Foo");
        yield return new TestCaseData(
            "server/building-blocks/Brushka.BuildingBlocks.Foo",
            "Brushka.BuildingBlocks.Foo"
        );
        yield return new TestCaseData("server/modules/devices/Brushka.Devices.Api", "Brushka.Devices.Domain");
        yield return new TestCaseData("server/host/Brushka.Other", "Brushka.Other");
        yield return new TestCaseData("shared/policy/Brushka.Shared.Other", "Brushka.Shared.Other");
        yield return new TestCaseData("web/panel/Brushka.Web.Other", "Brushka.Web.Other");
        yield return new TestCaseData("tools/server/host/Brushka.Host", "Brushka.Host");
        yield return new TestCaseData("windows/extra/Brushka.Windows.Agent", "Brushka.Windows.Agent");
        yield return new TestCaseData("server/modules/devices/Brushka.devices.Api", "Brushka.devices.Api");
        yield return new TestCaseData("server/modules/Devices/Brushka.Devices.Api", "Brushka.Devices.Api");
        yield return new TestCaseData("server/modules/auditlog/Brushka.AuditLog.Api", "Brushka.AuditLog.Api");
        yield return new TestCaseData(
            "server/BuildingBlocks/Brushka.BuildingBlocks.Domain",
            "Brushka.BuildingBlocks.Domain"
        );
        yield return new TestCaseData("Server/host/Brushka.Host", "Brushka.Host");
        yield return new TestCaseData("shared/Policy/Brushka.Shared.Policy", "Brushka.Shared.Policy");
        yield return new TestCaseData("Windows/Brushka.Windows.Agent", "Brushka.Windows.Agent");
        yield return new TestCaseData("src/server/host/Brushka.Host", "Brushka.Host");
    }
}
