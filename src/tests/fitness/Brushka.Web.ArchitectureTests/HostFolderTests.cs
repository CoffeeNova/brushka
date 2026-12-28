using System.Reflection;
using ArchUnitNET.Loader;

namespace Brushka.Web.ArchitectureTests;

public sealed class HostFolderTests
{
    private const string Host = "Brushka.Web.Host";

    // The types that stbychkov.AutoLoggerMessage emits (ADR-0014, Enforcement).
    private static readonly string[] _generatedLoggingTypes =
    [
        "Microsoft.Extensions.Logging.AutoLoggerMessage.AutoLoggerMessage",
        "Microsoft.Extensions.Logging.AutoLoggerMessage.LoggerInterceptors",
        "System.Runtime.CompilerServices.InterceptsLocationAttribute",
    ];

    [Test]
    public void Violations_ReportsNothing_WhenHostIsScanned()
    {
        // Arrange
        var host = new ArchLoader().LoadAssemblies(Assembly.Load(Host)).Build();

        // Act
        var violations = FolderRules.Violations(host, Table(Host));

        // Assert
        violations.ShouldBeEmpty();
    }

    // ADR-0016, Host structure.
    internal static FolderTable Table(string root) =>
        new(
            root,
            [
                new("Bootstrap", [FolderRow.EveryFolder]),
                new("SignIn", ["Sessions", "Provider", "Csrf", "Configuration"]),
                new("Forwarding", ["Sessions", "Csrf", "Configuration", "ErrorHandling"]),
                new("PanelFiles", ["Csrf", "Configuration"]),
                new("Sessions", ["Provider", "ErrorHandling"]),
                new("Provider", ["Configuration"]),
                new("SessionKeys", ["Configuration"]),
                new("Csrf", ["Configuration", "ErrorHandling"]),
                new("Configuration", []),
                new("ErrorHandling", []),
            ],
            ["Program", .. _generatedLoggingTypes]
        );
}
