using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace Brushka.ArchitectureTests.Code;

/// <summary>The fixture types of this test assembly, loaded as an architecture for the same rules the real code goes through.</summary>
public static class FixtureArchitecture
{
    public const string Root = "Brushka.ArchitectureTests.Fixtures";
    public const string QueryFilterRoot = "Brushka.ArchitectureTests.QueryFilterFixtures";
    public const string HandlerRoot = "Brushka.ArchitectureTests.HandlerFixtures";
    public const string AssemblyName = "Brushka.ArchitectureTests";
    public const string HostAssemblyName = AssemblyName;

    private static readonly Lazy<Architecture> _instance = new(() =>
        new ArchLoader().LoadAssemblies(typeof(FixtureArchitecture).Assembly).Build()
    );

    public static Architecture Instance => _instance.Value;
}
