using System.Text.Json;

internal sealed class StateStore
{
    private const string Busy = "Another dev-test command is still working. Try again when it has finished.";
    private readonly string _lockPath;

    public StateStore(Checkout checkout)
    {
        var scratch = Path.Combine(checkout.MainRoot, ".scratch");
        Folder = Path.Combine(scratch, "dev-test");
        // Outside the folder, so that down can delete the folder while it holds the lock.
        _lockPath = Path.Combine(scratch, "dev-test.lock");
    }

    public string Folder { get; }

    public string LogPath => Path.Combine(Folder, "api.log");

    public async Task<LockedState> Lock(CancellationToken cancellationToken)
    {
        var lockFile = await FileLock.Acquire(_lockPath, Busy, cancellationToken);
        return await LockedState.Open(Folder, lockFile, cancellationToken);
    }

    public async Task<TestState> Read(CancellationToken cancellationToken)
    {
        using var locked = await Lock(cancellationToken);
        return locked.Existing;
    }

    public async Task<T> Update<T>(Func<TestState, Task<T>> change, CancellationToken cancellationToken)
    {
        using var locked = await Lock(cancellationToken);
        var state = locked.Existing;
        var result = await change(state);
        await locked.Save(state);
        return result;
    }

    public Task Update(Action<TestState> change, CancellationToken cancellationToken) =>
        Update(
            state =>
            {
                change(state);
                return Task.FromResult(true);
            },
            cancellationToken
        );
}

internal sealed class LockedState : IDisposable
{
    private readonly string _folder;
    private readonly FileStream _lockFile;

    private LockedState(string folder, FileStream lockFile)
    {
        _folder = folder;
        _lockFile = lockFile;
    }

    public TestState? State { get; private set; }

    public TestState Existing =>
        State ?? throw new ScriptFailure("No test environment. Start one with the up command.");

    private string StatePath => Path.Combine(_folder, "state.json");

    public static async Task<LockedState> Open(string folder, FileStream lockFile, CancellationToken cancellationToken)
    {
        var locked = new LockedState(folder, lockFile);
        try
        {
            await locked.Load(cancellationToken);
            return locked;
        }
        catch
        {
            locked.Dispose();
            throw;
        }
    }

    // Takes no token: whatever was created must reach the file, also after Ctrl+C.
    public async Task Save(TestState state)
    {
        CreateFolder();
        var temporary = Path.Combine(_folder, "state.json.tmp");
        var json = JsonSerializer.Serialize(state, TestStateJson.Default.TestState);
        await File.WriteAllTextAsync(temporary, json, CancellationToken.None);
        File.Move(temporary, StatePath, overwrite: true);
        State = state;
    }

    // The state goes last: when a file is in use, for example by a running cleanup, down has to find it again.
    public void DeleteFolder()
    {
        foreach (var folder in Directory.GetDirectories(_folder))
            Directory.Delete(folder, recursive: true);
        foreach (var file in Directory.GetFiles(_folder).Where(file => file != StatePath))
            File.Delete(file);
        Directory.Delete(_folder, recursive: true);
        State = null;
    }

    public void Dispose() => _lockFile.Dispose();

    // The folder holds tokens and private keys. On Windows it takes the permissions of the checkout.
    private void CreateFolder()
    {
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(_folder);
        else
            Directory.CreateDirectory(
                _folder,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            );
    }

    private async Task Load(CancellationToken cancellationToken)
    {
        if (!File.Exists(StatePath))
            return;

        var json = await File.ReadAllTextAsync(StatePath, cancellationToken);
        State = JsonSerializer.Deserialize(json, TestStateJson.Default.TestState);
    }
}
