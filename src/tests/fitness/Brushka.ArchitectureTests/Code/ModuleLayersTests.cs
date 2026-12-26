namespace Brushka.ArchitectureTests.Code;

public sealed class ModuleLayersTests
{
    [TestCase("Brushka.BuildingBlocks.Domain")]
    [TestCase("Brushka.Shared.Contracts")]
    [TestCase("Brushka.Host.Application")]
    [TestCase("Brushka.Web.Api")]
    [TestCase("Brushka.Windows.Domain")]
    public void ModuleOf_ReturnsNull_WhenNamespaceIsNotAModule(string namespaceFullName)
    {
        // Act
        var module = ModuleLayers.ModuleOf(namespaceFullName, "Brushka");

        // Assert
        module.ShouldBeNull();
    }

    [Test]
    public void ModuleOf_ReturnsModule_WhenNamespaceIsAModuleLayer()
    {
        // Act
        var module = ModuleLayers.ModuleOf("Brushka.Devices.Domain.Pairing", "Brushka");

        // Assert
        module.ShouldBe("Devices");
    }

    [TestCase("Brushka.Host.Infrastructure")]
    [TestCase("Brushka.Shared.Domain.Models")]
    [TestCase("Brushka.BuildingBlocks.Infrastructure.Data")]
    [TestCase("Brushka.Devices.Bootstrap")]
    public void LayerOf_ReturnsNull_WhenNamespaceIsNotAModuleLayer(string namespaceFullName)
    {
        // Act
        var layer = ModuleLayers.LayerOf(namespaceFullName, "Brushka");

        // Assert
        layer.ShouldBeNull();
    }

    [Test]
    public void LayerOf_ReturnsModuleAndLayer_WhenNamespaceIsAModuleLayer()
    {
        // Act
        var layer = ModuleLayers.LayerOf("Brushka.Devices.Infrastructure.Data", "Brushka");

        // Assert
        layer.ShouldBe(new ModuleLayer("Devices", "Infrastructure"));
    }

    [Test]
    public void Discover_SkipsBuildingBlocksAndShared_WhenFixturesAreScanned()
    {
        // Act
        var layers = ModuleLayers.Discover(FixtureArchitecture.Instance, FixtureArchitecture.Root);

        // Assert
        layers.Select(layer => layer.Module).Distinct().Order().ShouldBe(["Billing", "Shop"]);
    }
}
