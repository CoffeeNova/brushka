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
        Report.Line("keyboard", await DescribeKeyboard(state, cancellationToken));
        return 0;
    }

    private async Task<string> DescribeKeyboard(CheckState state, CancellationToken cancellationToken)
    {
        var adb = new Adb(_folder, state.Serial);
        if (!await adb.IsConnected(cancellationToken))
            return "unknown, the device is not connected";

        return await new Screen(adb).IsKeyboardOpen(cancellationToken) ? "open" : "closed";
    }
}
