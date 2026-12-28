using System.Text.Json;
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

internal sealed record ScreenRotation(string Automatic, string User);

internal sealed class CheckStore
{
    private const string Busy = "Another android-check command is still working. Try again when it has finished.";
    private readonly CheckFolder _folder;

    public CheckStore(CheckFolder folder) => _folder = folder;

    public Task<FileStream> Lock(CancellationToken cancellationToken) =>
        FileLock.Acquire(_folder.LockPath, Busy, cancellationToken);

    public async Task<CheckState?> Read(CancellationToken cancellationToken)
    {
        if (!File.Exists(_folder.StatePath))
            return null;

        var json = await File.ReadAllTextAsync(_folder.StatePath, cancellationToken);
        return JsonSerializer.Deserialize(json, CheckStateJson.Default.CheckState);
    }

    public async Task<CheckState> Require(CancellationToken cancellationToken) =>
        await Read(cancellationToken) ?? throw new ScriptFailure("No check is running. Start one with the up command.");

    // Takes no token: whatever was started must reach the file, also after Ctrl+C.
    public async Task Save(CheckState state)
    {
        var temporary = $"{_folder.StatePath}.tmp";
        var json = JsonSerializer.Serialize(state, CheckStateJson.Default.CheckState);
        await File.WriteAllTextAsync(temporary, json, CancellationToken.None);
        File.Move(temporary, _folder.StatePath, overwrite: true);
    }

    public void Delete() => File.Delete(_folder.StatePath);
}

// File-based apps turn reflection-based serialization off, so the serializer needs a generated context.
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(CheckState))]
internal sealed partial class CheckStateJson : JsonSerializerContext;
