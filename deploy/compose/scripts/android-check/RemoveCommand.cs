internal sealed class RemoveCommand
{
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;

    public RemoveCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
    }

    public async Task<int> Run(CancellationToken cancellationToken)
    {
        using (await _store.Lock(cancellationToken))
        {
            if (Directory.Exists(_folder.Root))
                Directory.Delete(_folder.Root, recursive: true);
        }

        File.Delete(_folder.LockPath);
        Report.Line("folder", "deleted");
        return 0;
    }
}
