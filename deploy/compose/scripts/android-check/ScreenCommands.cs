internal sealed class ScreenCommands
{
    private static readonly TimeSpan TurnTimeout = TimeSpan.FromSeconds(15);
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;
    private readonly PageTool _tool;

    public ScreenCommands(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
        _tool = new PageTool(folder);
    }

    public async Task<int> Rotate(Orientation orientation, CancellationToken cancellationToken)
    {
        using var check = await RunningCheck.Open(_folder, _store, _tool, cancellationToken);
        var state = check.State;
        var screen = new Screen(new Adb(_folder, state.Serial));
        if (state.OriginalRotation is null)
        {
            state.OriginalRotation = await screen.ReadRotation(cancellationToken);
            await _store.Save(state);
        }

        var user = orientation == Orientation.Landscape ? "1" : "0";
        await screen.SetRotation(new ScreenRotation(Automatic: "0", user), cancellationToken);
        await WaitForPage(state.OpenPage, orientation, cancellationToken);
        var size = await _tool.Evaluate(state.OpenPage, "() => `${innerWidth}x${innerHeight}`", cancellationToken);
        Report.Line("page", $"{size}");
        return 0;
    }

    public async Task<int> Capture(string name, CancellationToken cancellationToken)
    {
        using var check = await RunningCheck.Open(_folder, _store, _tool, cancellationToken);
        var state = check.State;
        Directory.CreateDirectory(_folder.Screenshots);
        var file = Path.Combine(_folder.Screenshots, $"{name}.png");
        if (state.IsPhone)
            await CapturePage(state.OpenPage, file, cancellationToken);
        else
            await new Screen(new Adb(_folder, state.Serial)).Capture(file, cancellationToken);

        Report.Line("screenshot", file);
        return 0;
    }

    // The size of the screen and not of the page: the open keyboard makes the page wider than high.
    private async Task WaitForPage(int pageId, Orientation orientation, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + TurnTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            var isWide = await _tool.Evaluate(pageId, "() => screen.width > screen.height", cancellationToken);
            if (isWide?.GetValue<bool>() == (orientation == Orientation.Landscape))
                return;

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }

        throw new ScriptFailure("The page did not turn with the screen.");
    }

    // Android returns a black picture of an incognito tab, so on a phone only the page is captured.
    private async Task CapturePage(int pageId, string file, CancellationToken cancellationToken)
    {
        var result = await _tool.Run(["take_screenshot", $"{pageId}", "--filePath", file], cancellationToken);
        if (result.ExitCode != 0)
            throw new ScriptFailure($"The page was not captured: {(result.Output + result.Error).Trim()}");
    }
}
