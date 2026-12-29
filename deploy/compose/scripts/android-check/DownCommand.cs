internal sealed class DownCommand
{
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;
    private readonly PageTool _tool;
    private readonly VirtualPhone _emulator;

    public DownCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
        _tool = new PageTool(folder);
        _emulator = new VirtualPhone(folder);
    }

    public async Task<int> Run(string? newAddress, CancellationToken cancellationToken)
    {
        using var locked = await _store.Lock(cancellationToken);
        if (await _store.Read(cancellationToken) is not { } state)
            return await StopLostEmulator(cancellationToken);

        if (newAddress is not null)
            await MoveTo(newAddress, state, cancellationToken);

        var cleaned = state.IsPhone
            ? await CleanPhone(state, cancellationToken)
            : await CleanEmulator(state, cancellationToken);
        if (cleaned)
        {
            _store.Delete();
            return 0;
        }

        Console.Error.WriteLine("Not everything was cleaned up. Run the down command again.");
        return 1;
    }

    // The steps change settings and close a tab, so they must not reach another phone.
    private async Task MoveTo(string address, CheckState state, CancellationToken cancellationToken)
    {
        if (!state.IsPhone)
            throw new ScriptFailure("The check runs on the emulator. Run the down command without an address.");

        await Adb.Connect(_folder, address, cancellationToken);
        var adb = new Adb(_folder, address);
        if (state.HardwareId is { } expected && await adb.ReadHardwareId(cancellationToken) != expected)
        {
            await adb.Disconnect(cancellationToken);
            throw new ScriptFailure($"{address} is another phone than the one of the check. Nothing was changed.");
        }

        state.Serial = address;
        await _store.Save(state);
    }

    // An up that was interrupted while the emulator started has no state yet.
    private async Task<int> StopLostEmulator(CancellationToken cancellationToken)
    {
        if (!_emulator.IsRunning())
        {
            Console.WriteLine("No check is running.");
            return 0;
        }

        return await Step("emulator", StopEmulator, cancellationToken) ? 0 : 1;
    }

    private async Task<bool> CleanEmulator(CheckState state, CancellationToken cancellationToken)
    {
        var stopped = await Step("page tool", StopPageTool, cancellationToken);
        var cleaned = !_emulator.IsRunning() || await CleanRunningEmulator(state, cancellationToken);
        return await Step("emulator", StopEmulator, cancellationToken) && stopped && cleaned;
    }

    // The tab needs no step of its own: Chrome is cleared.
    private async Task<bool> CleanRunningEmulator(CheckState state, CancellationToken cancellationToken)
    {
        var adb = new Adb(_folder, state.Serial);
        var connected = false;
        if (!await Step("connection", async token => connected = await adb.IsConnected(token), cancellationToken))
            return false;
        if (!connected)
            return true;

        List<bool> results =
        [
            await Step("rotation", token => RestoreRotation(state, adb, token), cancellationToken),
            await Step("ports", token => RemovePorts(state, adb, token), cancellationToken),
            await Step("Chrome", token => ClearChrome(adb, token), cancellationToken),
        ];
        return results.TrueForAll(succeeded => succeeded);
    }

    private async Task<bool> CleanPhone(CheckState state, CancellationToken cancellationToken)
    {
        var adb = new Adb(_folder, state.Serial);
        var stopped = await Step("page tool", StopPageTool, cancellationToken);
        if (!await Step("connection", token => Reconnect(state, adb, token), cancellationToken))
        {
            ReportUnreachablePhone();
            return false;
        }

        var restored = await RestorePhone(state, adb, cancellationToken);
        return stopped && restored && await Step("phone", token => Disconnect(adb, token), cancellationToken);
    }

    private static void ReportUnreachablePhone() =>
        Console.Error.WriteLine(
            "The tab and the rotation setting of the phone were not restored. If its address has changed, run "
                + "down --phone <address:port>. If the phone is gone for good, see Troubleshooting in "
                + "docs/operations/android-check.md."
        );

    private static async Task<bool> RestorePhone(CheckState state, Adb adb, CancellationToken cancellationToken)
    {
        List<bool> results =
        [
            await Step("tab", token => CloseTab(state, adb, token), cancellationToken),
            await Step("rotation", token => RestoreRotation(state, adb, token), cancellationToken),
            await Step("ports", token => RemovePorts(state, adb, token), cancellationToken),
        ];
        return results.TrueForAll(succeeded => succeeded);
    }

    private static Task<bool> Step(
        string item,
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken
    ) => CleanupStep.Run(item, () => action(cancellationToken), cancellationToken);

    private async Task StopPageTool(CancellationToken cancellationToken)
    {
        await _tool.Stop(cancellationToken);
        Report.Line("page tool", "stopped");
    }

    private async Task Reconnect(CheckState state, Adb adb, CancellationToken cancellationToken)
    {
        if (!await adb.IsConnected(cancellationToken))
            await Adb.Connect(_folder, state.Serial, cancellationToken);
    }

    // Takes a new forward, because a phone that was away has lost the old one.
    private static async Task CloseTab(CheckState state, Adb adb, CancellationToken cancellationToken)
    {
        // An incognito tab does not survive the end of Chrome.
        if (state.TargetId is null || !await adb.IsChromeRunning(cancellationToken))
        {
            Report.Line("tab", "not open");
            return;
        }

        var port = await adb.ForwardToChrome(cancellationToken);
        try
        {
            await new DevTools(port).CloseTab(state.TargetId, state.BrowserContextId, cancellationToken);
            Report.Line("tab", "closed");
        }
        finally
        {
            await adb.RemoveForward(port, CancellationToken.None);
        }
    }

    private static async Task RestoreRotation(CheckState state, Adb adb, CancellationToken cancellationToken)
    {
        if (state.OriginalRotation is not { } rotation)
            return;

        await new Screen(adb).SetRotation(rotation, cancellationToken);
        Report.Line("rotation", "restored");
    }

    private static async Task RemovePorts(CheckState state, Adb adb, CancellationToken cancellationToken)
    {
        foreach (var port in CheckPorts.All)
            await adb.RemoveReverse(port, cancellationToken);
        if (state.DebugPort is { } debugPort)
            await adb.RemoveForward(debugPort, cancellationToken);
        Report.Line("ports", "removed");
    }

    // The emulator cannot save its state while Chrome runs, and the next check has to start signed out.
    private static async Task ClearChrome(Adb adb, CancellationToken cancellationToken)
    {
        await adb.Shell($"am force-stop {Adb.ChromePackage}", cancellationToken);
        await adb.Shell($"pm clear {Adb.ChromePackage}", cancellationToken);
        await adb.Shell("input keyevent 3", cancellationToken);
        await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        Report.Line("Chrome", "cleared");
    }

    private async Task StopEmulator(CancellationToken cancellationToken)
    {
        await _emulator.Stop(cancellationToken);
        Report.Line("emulator", "stopped");
    }

    // A server that was started for the pairing can hold a second connection, which it opened by itself.
    private async Task Disconnect(Adb adb, CancellationToken cancellationToken)
    {
        await adb.Disconnect(cancellationToken);
        await OwnProcesses.Kill(Path.GetDirectoryName(_folder.Adb)!, cancellationToken);
        Report.Line("phone", "disconnected");
    }
}
