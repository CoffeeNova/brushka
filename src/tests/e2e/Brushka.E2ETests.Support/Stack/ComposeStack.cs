namespace Brushka.E2ETests.Support.Stack;

internal static class ComposeStack
{
    // api and web belong to profiles, and compose does not know them without one.
    private static readonly string[] _options =
    [
        "-f",
        "deploy/compose/docker-compose.dev.yml",
        "-f",
        "deploy/compose/docker-compose.e2e.yml",
        "--profile",
        "web",
    ];

    public static Task Stop(string service, CancellationToken cancellationToken) =>
        Compose(["stop", service], cancellationToken);

    public static async Task StartAndWait(
        string service,
        Uri readyAddress,
        HttpClient http,
        CancellationToken cancellationToken
    )
    {
        await Compose(["start", service], cancellationToken);
        while (await Reachability.FindProblem(readyAddress, http, cancellationToken) is not null)
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
    }

    public static Task<string> ReadLogs(string service, CancellationToken cancellationToken) =>
        Compose(["logs", "--no-color", service], cancellationToken);

    public static async Task<string> ReadFile(string service, string path, CancellationToken cancellationToken)
    {
        var file = Path.GetTempFileName();
        try
        {
            await Compose(["cp", $"{service}:{path}", file], cancellationToken);
            return await File.ReadAllTextAsync(file, cancellationToken);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static Task<string> Compose(string[] command, CancellationToken cancellationToken) =>
        ProcessRunner.Run("docker", ["compose", .. _options, .. command], RepositoryPaths.Root, cancellationToken);
}
