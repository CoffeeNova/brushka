namespace Brushka.Web.ArchitectureTests;

internal sealed record FolderTable(string Root, IReadOnlyList<FolderRow> Rows, IReadOnlyCollection<string> RootTypes);
