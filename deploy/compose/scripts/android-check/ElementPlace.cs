using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

internal readonly record struct PixelPoint(int X, int Y);

internal enum ElementState
{
    Shown,
    Hidden,
    Covered,
}

// The page below the toolbar of Chrome, in pixels of the screen.
internal readonly record struct PageArea(int Left, int Top, int Right, int Bottom)
{
    public static PageArea Parse(Match match)
    {
        int[] values =
        [
            .. match.Groups.Values.Skip(1).Select(group => int.Parse(group.Value, CultureInfo.InvariantCulture)),
        ];
        return new PageArea(values[0], values[1], values[2], values[3]);
    }
}

// In CSS pixels of the screen, relative to the part of the page that is visible now. The keyboard makes it smaller.
internal sealed record ElementPlace(
    double Left,
    double Top,
    double Right,
    double Bottom,
    double VisibleWidth,
    double VisibleHeight,
    double PixelRatio,
    ElementState State
)
{
    // Rounding of the browser: an element at the edge can end a fraction of a pixel outside.
    private const double Tolerance = 1;
    private static readonly TimeSpan AppearTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromSeconds(5);

    public bool IsWholeVisible =>
        State == ElementState.Shown
        && Left >= -Tolerance
        && Top >= -Tolerance
        && Right <= VisibleWidth + Tolerance
        && Bottom <= VisibleHeight + Tolerance;

    public bool IsMiddleVisible =>
        State == ElementState.Shown
        && MiddleX >= 0
        && MiddleY >= 0
        && MiddleX < VisibleWidth
        && MiddleY < VisibleHeight;

    public bool IsPartlyVisible =>
        State == ElementState.Shown && Right > 0 && Bottom > 0 && Left < VisibleWidth && Top < VisibleHeight;

    private double MiddleX => (Left + Right) / 2;

    private double MiddleY => (Top + Bottom) / 2;

    public static async Task<ElementPlace> Find(
        PageTool tool,
        int pageId,
        string selector,
        CancellationToken cancellationToken
    )
    {
        var script = Script(selector);
        // After a touch the next page needs a moment, so a missing element is looked for again.
        var answer = await Poll.For(
            AppearTimeout,
            TimeSpan.FromMilliseconds(500),
            token => tool.Evaluate(pageId, script, token),
            cancellationToken
        );
        return answer is JsonArray numbers ? Read(numbers) : throw new ScriptFailure($"No element matches {selector}.");
    }

    // While the keyboard opens, the page scrolls and shrinks: a place counts when two readings in a row agree.
    public static async Task<ElementPlace> FindSettled(
        PageTool tool,
        int pageId,
        string selector,
        CancellationToken cancellationToken
    )
    {
        ElementPlace? previous = null;
        var settled = await Poll.For(
            SettleTimeout,
            TimeSpan.FromMilliseconds(300),
            async token =>
            {
                var current = await Find(tool, pageId, selector, token);
                var isSame = current == previous;
                previous = current;
                return isSame ? current : null;
            },
            cancellationToken
        );
        return settled ?? throw new ScriptFailure($"{selector} does not stop moving. Nothing was touched.");
    }

    public PixelPoint Middle(PageArea area) =>
        new(area.Left + (int)Math.Round(MiddleX * PixelRatio), area.Top + (int)Math.Round(MiddleY * PixelRatio));

    private static ElementPlace Read(JsonArray numbers)
    {
        double[] values = [.. numbers.Select(number => double.Parse(number!.ToString(), CultureInfo.InvariantCulture))];
        var state = (ElementState)(int)values[7];
        return new ElementPlace(values[0], values[1], values[2], values[3], values[4], values[5], values[6], state);
    }

    private static string Script(string selector) => $$"""
        () => {
          const element = document.querySelector({{JsonValue.Create(selector).ToJsonString()}});
          if (!element) return null;
          const box = element.getBoundingClientRect();
          const view = window.visualViewport;
          const shown = element.checkVisibility({ opacityProperty: true, visibilityProperty: true })
            && box.width > 0 && box.height > 0;
          const hit = document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2);
          const reached = !hit || element.contains(hit)
            || [...element.labels ?? []].some(label => label.contains(hit));
          const state = !shown ? {{(int)ElementState.Hidden}}
            : reached ? {{(int)ElementState.Shown}} : {{(int)ElementState.Covered}};
          const x = value => (value - view.offsetLeft) * view.scale;
          const y = value => (value - view.offsetTop) * view.scale;
          return [x(box.left), y(box.top), x(box.right), y(box.bottom),
            view.width * view.scale, view.height * view.scale, window.devicePixelRatio, state];
        }
        """;
}
