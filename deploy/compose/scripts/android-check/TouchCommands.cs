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
        var state = await _store.Require(cancellationToken);
        var screen = new Screen(new Adb(_folder, state.Serial));
        await screen.RequireChromeInFront(cancellationToken);
        var place = await ElementPlace.Find(_tool, state.OpenPage, selector, cancellationToken);
        if (!place.IsMiddleVisible)
            throw new ScriptFailure(
                $"{selector} is not in the visible part of the page ({await Keyboard(screen, cancellationToken)})."
            );

        var point = place.Middle(await screen.PageOrigin(cancellationToken));
        await screen.Tap(point, cancellationToken);
        Report.Line("tapped", $"{point.X},{point.Y}");
        return 0;
    }

    public async Task<int> ShowVisibility(string selector, CancellationToken cancellationToken)
    {
        var state = await _store.Require(cancellationToken);
        var screen = new Screen(new Adb(_folder, state.Serial));
        await screen.RequireChromeInFront(cancellationToken);
        var place = await ElementPlace.Find(_tool, state.OpenPage, selector, cancellationToken);
        Report.Line("visible", $"{Describe(place)} ({await Keyboard(screen, cancellationToken)})");
        return place.IsWholeVisible ? 0 : 1;
    }

    private static string Describe(ElementPlace place)
    {
        if (place.IsWholeVisible)
            return "yes";

        return place.IsPartlyVisible ? "partly" : "no";
    }

    private static async Task<string> Keyboard(Screen screen, CancellationToken cancellationToken) =>
        await screen.IsKeyboardOpen(cancellationToken) ? "keyboard open" : "keyboard closed";
}
