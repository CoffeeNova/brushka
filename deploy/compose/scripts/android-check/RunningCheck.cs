// Holds the lock, so that down cannot remove the check while a command works in it.
internal sealed class RunningCheck : IDisposable
{
    private const string LostTab = "The tab of the check is lost. Run the down command, then the up command.";
    private static readonly TimeSpan FindTimeout = TimeSpan.FromSeconds(30);
    private readonly FileStream _lockFile;

    private RunningCheck(FileStream lockFile, CheckState state)
    {
        _lockFile = lockFile;
        State = state;
    }

    public CheckState State { get; }

    public static async Task<RunningCheck> Open(
        CheckFolder folder,
        CheckStore store,
        PageTool tool,
        CancellationToken cancellationToken
    )
    {
        var lockFile = await store.Lock(cancellationToken);
        try
        {
            var state = await store.Require(cancellationToken);
            await Restore(folder, store, tool, state, cancellationToken);
            return new RunningCheck(lockFile, state);
        }
        catch
        {
            await lockFile.DisposeAsync();
            throw;
        }
    }

    public void Dispose() => _lockFile.Dispose();

    private static async Task Restore(
        CheckFolder folder,
        CheckStore store,
        PageTool tool,
        CheckState state,
        CancellationToken cancellationToken
    )
    {
        await tool.RequireRunning(cancellationToken);
        await RestoreConnection(folder, state, cancellationToken);
        if (await tool.HasPage(state.OpenPage, cancellationToken))
            return;

        state.PageId = await FindPageAgain(state, tool, cancellationToken);
        await store.Save(state);
    }

    // A phone in Wi-Fi drops the connection from time to time. adb comes back by itself, but without the ports. The
    // page tool knows the old port of Chrome, so the same one is opened again.
    private static async Task RestoreConnection(
        CheckFolder folder,
        CheckState state,
        CancellationToken cancellationToken
    )
    {
        var adb = new Adb(folder, state.Serial);
        if (state.IsPhone && !await adb.IsConnected(cancellationToken))
            await Adb.Connect(folder, state.Serial, cancellationToken);
        if (state.DebugPort is not { } debugPort || await adb.HasForward(debugPort, cancellationToken))
            return;

        foreach (var port in CheckPorts.All)
            await adb.Reverse(port, cancellationToken);
        await adb.ForwardToChrome(debugPort, cancellationToken);
        Console.Error.WriteLine(
            "The connection to the device was lost and is restored. The page may have missed requests: reload it."
        );
    }

    // The page tool can lose a page and give it a new number, seen on a real phone. The ID in Chrome stays the same.
    private static async Task<int> FindPageAgain(CheckState state, PageTool tool, CancellationToken cancellationToken)
    {
        if (state is not { TargetId: { } targetId, DebugPort: { } port })
            throw new ScriptFailure(LostTab);

        var devTools = new DevTools(port);
        var mark = new TitleMark();
        int? pageId = null;
        await Poll.Until(
            FindTimeout,
            TimeSpan.FromSeconds(1),
            async token => (pageId = await TryFindPage(devTools, targetId, mark, tool, token)) is not null,
            cancellationToken
        );
        return pageId ?? throw new ScriptFailure(LostTab);
    }

    private static async Task<int?> TryFindPage(
        DevTools devTools,
        string targetId,
        TitleMark mark,
        PageTool tool,
        CancellationToken cancellationToken
    )
    {
        await devTools.RunScript(targetId, mark.SetScript, cancellationToken);
        var pageId = await tool.TryFindPage(mark.Text, cancellationToken);
        await devTools.RunScript(targetId, TitleMark.RemoveScript, cancellationToken);
        return pageId;
    }
}
