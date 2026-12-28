internal sealed class StatusCommand
{
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;

    public StatusCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
    }

    public async Task<int> Run(CancellationToken cancellationToken)
    {
        Report.Line("folder", _folder.Root);
        Report.Line("tools", _folder.IsInstalled ? "installed" : "not installed or incomplete");
        if (await _store.Read(cancellationToken) is not { } state)
        {
            Report.Line("check", "none");
            return 0;
        }

        Report.Line("check", $"{(state.IsPhone ? "phone" : "emulator")} {state.Serial}");
        Report.Line("tab", state.PageId is null ? "not open" : "open");
        return 0;
    }
}
