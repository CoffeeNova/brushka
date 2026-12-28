using ArchUnitNET.Domain;

namespace Brushka.Web.ArchitectureTests;

internal static class FolderRules
{
    // Razor writes helpers for generic components into __Blazor.<namespace>.<component>.
    private const string GeneratedPrefix = "__Blazor.";

    public static IReadOnlyList<string> Violations(Architecture architecture, FolderTable table)
    {
        var types = architecture.Types.Where(type => IsChecked(type, table)).ToList();
        if (types.Count == 0)
            throw new InvalidOperationException($"No type was found for {table.Root}.");

        return
        [
            .. types.Where(type => !IsRootType(type, table)).SelectMany(type => ViolationsOf(type, table)).Distinct(),
        ];
    }

    // The table of an assembly also covers types that the assembly keeps in a foreign namespace.
    private static bool IsChecked(IType type, FolderTable table) =>
        IsBelow(NamespaceOf(type), table.Root) || type.Assembly.Name.Split(',')[0] == table.Root;

    private static bool IsRootType(IType type, FolderTable table) =>
        table.RootTypes.Contains(type.FullName) || table.RootTypes.Contains(NamespaceOf(type));

    private static IEnumerable<string> ViolationsOf(IType type, FolderTable table)
    {
        if (FolderOf(type, table) is not { } folder)
            return [$"{type.FullName} is outside the folders of the table"];

        if (RowOf(folder, table) is not { } row)
            return [$"{type.FullName} is in the folder {folder}, which the table does not name"];

        var targets = type.Dependencies.Select(dependency => dependency.Target).ToList();
        return
        [
            .. targets
                .Where(target => IsForbiddenFolder(target, folder, row, table))
                .Select(target => $"{type.FullName} in {folder} uses {target.FullName} in {FolderOf(target, table)}"),
            .. targets
                .Where(target => row.ForbiddenNamespace is { } forbidden && IsBelow(NamespaceOf(target), forbidden))
                .Select(target => $"{type.FullName} in {folder} uses {target.FullName}"),
        ];
    }

    private static bool IsForbiddenFolder(IType target, string folder, FolderRow row, FolderTable table)
    {
        if (!IsBelow(NamespaceOf(target), table.Root) || row.Uses.Contains(FolderRow.EveryFolder))
            return false;

        var used = FolderOf(target, table);
        return used is null || (used != folder && !row.Uses.Contains(used));
    }

    private static FolderRow? RowOf(string folder, FolderTable table)
    {
        var name = folder.StartsWith($"{FolderRow.Features}.", StringComparison.Ordinal) ? FolderRow.Features : folder;
        return folder == FolderRow.Features ? null : table.Rows.SingleOrDefault(row => row.Folder == name);
    }

    // Null for a type that is in no folder of the table's root.
    private static string? FolderOf(IType type, FolderTable table)
    {
        var name = NamespaceOf(type);
        if (name == table.Root || !IsBelow(name, table.Root))
            return null;

        var segments = name[(table.Root.Length + 1)..].Split('.');
        return segments is [FolderRow.Features, var feature, ..] ? $"{FolderRow.Features}.{feature}" : segments[0];
    }

    private static bool IsBelow(string name, string root) =>
        name == root || name.StartsWith($"{root}.", StringComparison.Ordinal);

    private static string NamespaceOf(IType type)
    {
        var name = type.Namespace.FullName;
        return name.StartsWith(GeneratedPrefix, StringComparison.Ordinal) ? name[GeneratedPrefix.Length..] : name;
    }
}
