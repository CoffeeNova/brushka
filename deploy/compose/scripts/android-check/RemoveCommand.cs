internal sealed class RemoveCommand
{
    private static readonly TimeSpan DeleteTimeout = TimeSpan.FromSeconds(30);
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;

    public RemoveCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
    }

    public async Task<int> Run(CancellationToken cancellationToken)
    {
        if (await StopCheck(cancellationToken) is var result and not 0)
            return result;

        using (await _store.Lock(cancellationToken))
        {
            // The adb server keeps its file in use.
            await OwnProcesses.Kill(Path.GetDirectoryName(_folder.Adb)!, cancellationToken);
            await DeleteFolder(cancellationToken);
        }

        File.Delete(_folder.LockPath);
        Report.Line("folder", "deleted");
        return 0;
    }

    private async Task<int> StopCheck(CancellationToken cancellationToken) =>
        _folder.IsInstalled || File.Exists(_folder.StatePath)
            ? await new DownCommand(_folder, _store).Run(newAddress: null, cancellationToken)
            : 0;

    // Windows releases the files of a stopped emulator with a delay.
    private async Task DeleteFolder(CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + DeleteTimeout;
        while (Directory.Exists(_folder.Root))
        {
            try
            {
                Directory.Delete(_folder.Root, recursive: true);
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException && DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
    }
}
