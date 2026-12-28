using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

internal readonly record struct PixelPoint(int X, int Y);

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
    double PixelRatio
)
{
    // Rounding of the browser: an element at the edge can end a fraction of a pixel outside.
    private const double Tolerance = 1;
    private static readonly TimeSpan AppearTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromSeconds(5);

    public bool IsWholeVisible =>
        Left >= -Tolerance
        && Top >= -Tolerance
        && Right <= VisibleWidth + Tolerance
        && Bottom <= VisibleHeight + Tolerance;

    public bool IsMiddleVisible => MiddleX >= 0 && MiddleY >= 0 && MiddleX < VisibleWidth && MiddleY < VisibleHeight;

    public bool IsPartlyVisible => Right > 0 && Bottom > 0 && Left < VisibleWidth && Top < VisibleHeight;

    private double MiddleX => (Left + Right) / 2;

    private double MiddleY => (Top + Bottom) / 2;

    public static async Task<ElementPlace> Find(
        PageTool tool,
        int pageId,
        string selector,
        CancellationToken cancellationToken
    )
    {
        var answer = await WaitForAnswer(tool, pageId, Script(selector), cancellationToken);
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
        var deadline = DateTimeOffset.UtcNow + SettleTimeout;
        var previous = await Find(tool, pageId, selector, cancellationToken);
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
            var current = await Find(tool, pageId, selector, cancellationToken);
            if (current == previous)
                return current;

            previous = current;
        }

        throw new ScriptFailure($"{selector} does not stop moving. Nothing was touched.");
    }

    public PixelPoint Middle(PageArea area) =>
        new(area.Left + (int)Math.Round(MiddleX * PixelRatio), area.Top + (int)Math.Round(MiddleY * PixelRatio));

    // After a touch the next page needs a moment, so a missing element is looked for again.
    private static async Task<JsonNode?> WaitForAnswer(
        PageTool tool,
        int pageId,
        string script,
        CancellationToken cancellationToken
    )
    {
        var deadline = DateTimeOffset.UtcNow + AppearTimeout;
        while (true)
        {
            var answer = await tool.Evaluate(pageId, script, cancellationToken);
            if (answer is not null || DateTimeOffset.UtcNow > deadline)
                return answer;

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
    }

    private static ElementPlace Read(JsonArray numbers)
    {
        double[] values = [.. numbers.Select(number => double.Parse(number!.ToString(), CultureInfo.InvariantCulture))];
        return new ElementPlace(values[0], values[1], values[2], values[3], values[4], values[5], values[6]);
    }

    private static string Script(string selector) => $$"""
        () => {
          const element = document.querySelector({{JsonValue.Create(selector).ToJsonString()}});
          if (!element) return null;
          const box = element.getBoundingClientRect();
          const view = window.visualViewport;
          const x = value => (value - view.offsetLeft) * view.scale;
          const y = value => (value - view.offsetTop) * view.scale;
          return [x(box.left), y(box.top), x(box.right), y(box.bottom),
            view.width * view.scale, view.height * view.scale, window.devicePixelRatio];
        }
        """;
}
