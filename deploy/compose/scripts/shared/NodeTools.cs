internal static class NodeTools
{
    public const string Node = "node";
    public const string Npm = "npm";
    public const string Npx = "npx";

    // npx.cmd looks for its files next to itself, and started without a path it takes the working directory for that.
    public static string Find(string name)
    {
        var file = FileName(name);
        var folders = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        return folders.Select(folder => Path.Combine(folder, file)).FirstOrDefault(File.Exists)
            ?? throw new ScriptFailure($"{file} is not on PATH. Install Node.js.");
    }

    private static string FileName(string name)
    {
        if (!OperatingSystem.IsWindows())
            return name;

        return name == Node ? $"{name}.exe" : $"{name}.cmd";
    }
}
