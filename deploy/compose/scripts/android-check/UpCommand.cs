using System.Security.Cryptography;

internal sealed class UpCommand
{
    // Older versions ignore the address filter of the page tool.
    private const int MinimumChrome = 149;
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;
    private readonly PageTool _tool;

    public UpCommand(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
        _tool = new PageTool(folder);
    }

    // Saves after every step that starts something, so that down finds it after a failure.
    public async Task<int> Run(UpInvocation invocation, CancellationToken cancellationToken)
    {
        _folder.RequireInstalled();
        using var locked = await _store.Lock(cancellationToken);
        if (await _store.Read(cancellationToken) is { } running)
            throw new ScriptFailure($"A check already runs on {running.Serial}. Run the down command first.");

        await RequirePanel(cancellationToken);
        var state = invocation.Phone is { } address
            ? await ConnectPhone(address, cancellationToken)
            : await StartEmulator(cancellationToken);
        var devTools = await OpenChrome(state, cancellationToken);
        await OpenPanel(state, devTools, cancellationToken);
        Report.Line("panel", $"{DevEnvironment.PanelHostUrl} is open on {state.Serial}");
        return 0;
    }

    private static async Task RequirePanel(CancellationToken cancellationToken)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        if (!await http.IsReady(new Uri($"{DevEnvironment.PanelHostUrl}/health/ready"), cancellationToken))
            throw new ScriptFailure(
                $"The panel does not answer at {DevEnvironment.PanelHostUrl}. Start it from src/ in the background: "
                    + "dotnet run --project web/host/Brushka.Web.Host"
            );
    }

    private async Task<CheckState> ConnectPhone(string address, CancellationToken cancellationToken)
    {
        await Adb.Connect(_folder, address, cancellationToken);
        var state = new CheckState { Serial = address, IsPhone = true };
        await _store.Save(state);
        state.HardwareId = await new Adb(_folder, address).ReadHardwareId(cancellationToken);
        await _store.Save(state);
        Report.Line("phone", "connected");
        return state;
    }

    private async Task<CheckState> StartEmulator(CancellationToken cancellationToken)
    {
        Console.WriteLine("Starting the emulator. The first start takes several minutes.");
        var serial = await new VirtualPhone(_folder).Start(cancellationToken);
        var state = new CheckState { Serial = serial, IsPhone = false };
        await _store.Save(state);
        var adb = new Adb(_folder, serial);
        await VirtualPhone.WaitUntilSettled(adb, cancellationToken);
        await Reset(adb, cancellationToken);
        await PrepareChrome(adb, cancellationToken);
        Report.Line("emulator", "started");
        return state;
    }

    // The last check can have ended without the cleanup of down.
    private static async Task Reset(Adb adb, CancellationToken cancellationToken)
    {
        await VirtualPhone.ClearChrome(adb, cancellationToken);
        await new Screen(adb).SetRotation(ScreenRotation.Portrait, cancellationToken);
    }

    // Shows the keyboard although the PC has one, and skips the welcome pages and questions of Chrome.
    private static async Task PrepareChrome(Adb adb, CancellationToken cancellationToken)
    {
        const string Flags = "_ --disable-fre --no-default-browser-check --no-first-run";
        string[] commands =
        [
            "settings put secure show_ime_with_hard_keyboard 1",
            $"echo '{Flags}' > /data/local/tmp/chrome-command-line",
            $"am set-debug-app --persistent {Adb.ChromePackage}",
            $"pm grant {Adb.ChromePackage} android.permission.POST_NOTIFICATIONS",
        ];
        foreach (var command in commands)
            await adb.Shell(command, cancellationToken);
    }

    private async Task<DevTools> OpenChrome(CheckState state, CancellationToken cancellationToken)
    {
        var adb = new Adb(_folder, state.Serial);
        foreach (var port in CheckPorts.All)
            await adb.Reverse(port, cancellationToken);

        await adb.StartChrome(cancellationToken);
        state.DebugPort = await adb.ForwardToChrome(cancellationToken);
        await _store.Save(state);

        var devTools = new DevTools(state.DebugPort.Value);
        var version = await devTools.WaitUntilReady(cancellationToken);
        return version.Major >= MinimumChrome
            ? devTools
            : throw new ScriptFailure($"Chrome {version} is too old: {MinimumChrome} or later is needed.");
    }

    // The marker finds the tab in the page tool, whose numbers differ from the IDs of Chrome.
    private async Task OpenPanel(CheckState state, DevTools devTools, CancellationToken cancellationToken)
    {
        var marker = $"androidCheck={RandomNumberGenerator.GetHexString(8, lowercase: true)}";
        var kind = state.IsPhone ? TabKind.Isolated : TabKind.Normal;
        var tab = await devTools.OpenTab($"{DevEnvironment.PanelHostUrl}/?{marker}", kind);
        state.TargetId = tab.TargetId;
        state.BrowserContextId = tab.ContextId;
        await _store.Save(state);

        await _tool.Start(devTools, cancellationToken);
        var pageId = await _tool.FindPage(marker, cancellationToken);
        await _tool.Navigate(pageId, DevEnvironment.PanelHostUrl, cancellationToken);
        state.PageId = pageId;
        await _store.Save(state);
    }
}
