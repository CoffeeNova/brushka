using System.Text.Json.Serialization;

internal sealed class CheckState
{
    // The address of a phone, which changes from time to time.
    public required string Serial { get; set; }
    public required bool IsPhone { get; init; }
    public string? HardwareId { get; set; }
    public int? DebugPort { get; set; }
    public string? BrowserContextId { get; set; }
    public string? TargetId { get; set; }
    public int? PageId { get; set; }
    public ScreenRotation? OriginalRotation { get; set; }

    [JsonIgnore]
    public int OpenPage =>
        PageId ?? throw new ScriptFailure("The panel is not open. Run the down command, then the up command.");
}

internal sealed record ScreenRotation(string Automatic, string User)
{
    public static ScreenRotation Portrait { get; } = new(Automatic: "0", User: "0");

    public static ScreenRotation Landscape { get; } = new(Automatic: "0", User: "1");
}

internal sealed class CheckStore
{
    private const string Busy = "Another android-check command is still working. Try again when it has finished.";
    private readonly CheckFolder _folder;

    public CheckStore(CheckFolder folder) => _folder = folder;

    public Task<FileStream> Lock(CancellationToken cancellationToken) =>
        FileLock.Acquire(_folder.LockPath, Busy, cancellationToken);

    public Task<CheckState?> Read(CancellationToken cancellationToken) =>
        JsonFile.Read(_folder.StatePath, CheckStateJson.Default.CheckState, cancellationToken);

    public async Task<CheckState> Require(CancellationToken cancellationToken) =>
        await Read(cancellationToken) ?? throw new ScriptFailure("No check is running. Start one with the up command.");

    public Task Save(CheckState state) => JsonFile.Save(_folder.StatePath, state, CheckStateJson.Default.CheckState);

    public void Delete() => File.Delete(_folder.StatePath);
}

// File-based apps turn reflection-based serialization off, so the serializer needs a generated context.
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(CheckState))]
internal sealed partial class CheckStateJson : JsonSerializerContext;
