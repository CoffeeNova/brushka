namespace Brushka.Web.ArchitectureTests;

internal sealed record FolderRow(string Folder, IReadOnlyCollection<string> Uses)
{
    public const string EveryFolder = "*";

    // Each folder below it is a row of its own.
    public const string Features = "Features";

    public string? ForbiddenNamespace { get; init; }
}
