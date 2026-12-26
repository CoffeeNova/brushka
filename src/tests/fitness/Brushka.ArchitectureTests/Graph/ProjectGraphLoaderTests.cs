namespace Brushka.ArchitectureTests.Graph;

public sealed class ProjectGraphLoaderTests
{
    private string _tempRoot = null!;

    [SetUp]
    public void SetUp()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "brushka-arch-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_tempRoot, recursive: true);

    [Test]
    public void Load_FindsEveryProductionProject_WhenSourceRootIsScanned()
    {
        // Arrange
        var root = ProjectGraph.FindSourceRoot();
        var tests = Path.Combine(root, "tests") + Path.DirectorySeparatorChar;
        var expected = Directory
            .EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(tests, StringComparison.Ordinal))
            .Select(Path.GetFileNameWithoutExtension)
            .Order()
            .ToList();

        // Act
        var graph = ProjectGraph.Load(root);

        // Assert
        graph.Projects.Keys.Order().ShouldBe(expected);
    }

    [Test]
    public void EveryProject_IsClassified()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());

        // Act
        var unclassified = graph.Unclassified();

        // Assert
        unclassified.ShouldBeEmpty();
    }

    [Test]
    public void Load_ReadsNet11WindowsTarget_ForWindowsAgent()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());

        // Act
        var agent = graph["Brushka.Windows.Agent"];
        var domain = graph["Brushka.Windows.Domain"];

        // Assert
        agent.TargetFrameworks.ShouldBe(["net11.0-windows"]);
        domain.TargetFrameworks.ShouldBe(["net11.0"]);
    }

    [Test]
    public void Load_ReadsReferencesPackagesAndFrameworks_ForDevicesApi()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());

        // Act
        var api = graph["Brushka.Devices.Api"];
        var buildingBlock = graph["Brushka.BuildingBlocks.Application"];

        // Assert
        api.ProjectReferences.ShouldContain("Brushka.Devices.Infrastructure");
        api.FrameworkReferences.ShouldContain("Microsoft.AspNetCore.App");
        buildingBlock.PackageReferences.ShouldContain("Ardalis.Specification");
        api.Kind.ShouldBe(new ModuleLayerKind("Devices", "Api"));
    }

    [Test]
    public void Load_ParsesTargetFrameworksList_WhenProjectUsesPluralProperty()
    {
        // Arrange
        WriteProject("multi/Multi.csproj", "<TargetFrameworks>net11.0;net11.0-windows</TargetFrameworks>");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph["Multi"].TargetFrameworks.ShouldBe(["net11.0", "net11.0-windows"], ignoreOrder: true);
    }

    [Test]
    public void Load_InheritsTargetFramework_WhenProjectDeclaresNone()
    {
        // Arrange
        File.WriteAllText(
            Path.Combine(_tempRoot, "Directory.Build.props"),
            "<Project><PropertyGroup><TargetFramework>net11.0</TargetFramework></PropertyGroup></Project>"
        );
        WriteProject("plain/Plain.csproj");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph["Plain"].TargetFrameworks.ShouldBe(["net11.0"]);
    }

    // On Windows, Path.GetFileNameWithoutExtension already splits on '\', so only the Linux run (linux.slnf) can
    // detect a missing separator normalization in ProjectGraph.ReadProject.
    [Test]
    public void Load_AcceptsBackslashSeparators_WhenRunOnAnyOs()
    {
        // Arrange
        WriteProject("a/A.csproj", items: """<ProjectReference Include="..\b\B.csproj" />""");
        WriteProject("b/B.csproj");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph["A"].ProjectReferences.ShouldBe(["B"]);
    }

    [Test]
    public void Load_SplitsIncludeList_WhenItemNamesSeveralPackages()
    {
        // Arrange
        WriteProject("a/A.csproj", items: """<PackageReference Include="NUnit; Npgsql" />""");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph["A"].PackageReferences.ShouldBe(["NUnit", "Npgsql"]);
    }

    [Test]
    public void Load_SkipsBinAndObjDirectories_WhenScanning()
    {
        // Arrange
        WriteProject("a/A.csproj");
        WriteProject("a/obj/Stray/Stray.csproj");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph.Projects.Keys.ShouldBe(["A"]);
    }

    [Test]
    public void Load_SkipsProjectsUnderTests_WhenScanning()
    {
        // Arrange
        WriteProject("server/host/Brushka.Host/Brushka.Host.csproj");
        WriteProject("tests/unit/Brushka.Host.UnitTests/Brushka.Host.UnitTests.csproj");

        // Act
        var graph = ProjectGraph.Load(_tempRoot);

        // Assert
        graph.Projects.Keys.ShouldBe(["Brushka.Host"]);
    }

    [Test]
    public void ReferenceClosure_ReturnsTransitiveProjects_ForDevicesApi()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());

        // Act
        var closure = graph.ReferenceClosure("Brushka.Devices.Api");

        // Assert
        closure.ShouldContain("Brushka.BuildingBlocks.Domain");
        closure.ShouldNotContain("Brushka.Devices.Api");
    }

    [Test]
    public void ReferenceClosure_ExcludesStart_WhenGraphHasCycle()
    {
        // Arrange
        var graph = ProjectGraph
            .Load(ProjectGraph.FindSourceRoot())
            .WithReference("Brushka.Shared.Policy", "Brushka.Shared.Theming")
            .WithReference("Brushka.Shared.Theming", "Brushka.Shared.Policy");

        // Act
        var closure = graph.ReferenceClosure("Brushka.Shared.Policy");

        // Assert
        closure.ShouldContain("Brushka.Shared.Theming");
        closure.ShouldNotContain("Brushka.Shared.Policy");
    }

    [Test]
    public void WithReference_ReturnsNewGraph_WithoutChangingOriginal()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());

        // Act
        var changed = graph.WithReference("Brushka.Devices.Domain", "Brushka.Devices.Infrastructure");

        // Assert
        changed["Brushka.Devices.Domain"].ProjectReferences.ShouldContain("Brushka.Devices.Infrastructure");
        graph["Brushka.Devices.Domain"].ProjectReferences.ShouldNotContain("Brushka.Devices.Infrastructure");
    }

    [Test]
    public void Unclassified_ReportsProject_WhenUnknownKindIsAdded()
    {
        // Arrange
        var graph = ProjectGraph.Load(ProjectGraph.FindSourceRoot());
        var stray = new ProjectInfo(
            "Brushka.Stray",
            "tools/Brushka.Stray",
            new UnknownKind("planted"),
            new HashSet<string>(),
            [],
            [],
            []
        );

        // Act
        var unclassified = graph.WithProject(stray).Unclassified();

        // Assert
        unclassified.ShouldHaveSingleItem().Project.ShouldBe("Brushka.Stray");
    }

    private void WriteProject(string relativePath, string properties = "", string items = "")
    {
        var path = Path.Combine(_tempRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(
            path,
            $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>{properties}</PropertyGroup><ItemGroup>{items}</ItemGroup></Project>"
        );
    }
}
