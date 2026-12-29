internal sealed class TouchCommands
{
    private readonly CheckFolder _folder;
    private readonly CheckStore _store;
    private readonly PageTool _tool;

    public TouchCommands(CheckFolder folder, CheckStore store)
    {
        _folder = folder;
        _store = store;
        _tool = new PageTool(folder);
    }

    public async Task<int> Tap(string selector, CancellationToken cancellationToken)
    {
        using var check = await RunningCheck.Open(_folder, _store, _tool, cancellationToken);
        var adb = new Adb(_folder, check.State.Serial);
        var tab = new FrontTab(adb, _tool, check.State.OpenPage);
        var (place, area) = await Find(check.State, adb, tab, selector, cancellationToken);
        if (!place.IsMiddleVisible)
        {
            await tab.Unmark(cancellationToken);
            var keyboard = await DescribeKeyboard(adb, cancellationToken);
            throw new ScriptFailure($"{selector} {Refusal(place.State)} ({keyboard}). Nothing was touched.");
        }

        var point = place.Middle(area);
        await tab.Tap(area, point, cancellationToken);
        Report.Line("tapped", $"{point.X},{point.Y}");
        return 0;
    }

    public async Task<int> ShowVisibility(string selector, CancellationToken cancellationToken)
    {
        using var check = await RunningCheck.Open(_folder, _store, _tool, cancellationToken);
        var adb = new Adb(_folder, check.State.Serial);
        var tab = new FrontTab(adb, _tool, check.State.OpenPage);
        var (place, _) = await Find(check.State, adb, tab, selector, cancellationToken);
        await tab.Unmark(cancellationToken);
        Report.Line("visible", $"{Describe(place)} ({await DescribeKeyboard(adb, cancellationToken)})");
        return place.IsWholeVisible ? 0 : 1;
    }

    // Waits for the element first, because a new page would lose the mark of the tab. Measures it last, because the
    // page can move until then.
    private async Task<(ElementPlace Place, PageArea Area)> Find(
        CheckState state,
        Adb adb,
        FrontTab tab,
        string selector,
        CancellationToken cancellationToken
    )
    {
        await new Screen(adb).RequireChromeInFront(cancellationToken);
        await ElementPlace.Find(_tool, state.OpenPage, selector, cancellationToken);
        var area = await tab.Locate(cancellationToken);
        return (await ElementPlace.FindSettled(_tool, state.OpenPage, selector, cancellationToken), area);
    }

    private static string Refusal(ElementState state) =>
        state switch
        {
            ElementState.Hidden => "is hidden",
            ElementState.Covered => "is covered by another element",
            _ => "is not in the visible part of the page",
        };

    private static string Describe(ElementPlace place)
    {
        if (place.IsWholeVisible)
            return "yes";

        return place.IsPartlyVisible ? "partly" : "no";
    }

    private static async Task<string> DescribeKeyboard(Adb adb, CancellationToken cancellationToken) =>
        await new Screen(adb).IsKeyboardOpen(cancellationToken) ? "keyboard open" : "keyboard closed";
}
