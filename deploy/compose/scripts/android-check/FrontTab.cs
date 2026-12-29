using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// Proves that the tab of the check is the one on the screen. The page itself cannot tell: the page tool makes it
// believe that it is visible even while another tab covers it. So the page gets an element with a random name, and
// Android has to show it. The title does not work for this: Chrome does not give the title of an incognito tab to
// Android.
internal sealed partial class FrontTab
{
    private const string LayoutFile = "/data/local/tmp/brushka-check.xml";
    private const string Tapped = "tapped";
    private const string OfferClosed = "offer closed";
    private const string ElementId = "brushka-check-mark";
    private const string PageNode = $"<node[^>]*class=\"android.webkit.WebView\" package=\"{Adb.ChromePackage}\"[^>]*";

    private static readonly TimeSpan LocateTimeout = TimeSpan.FromSeconds(30);
    private readonly Adb _adb;
    private readonly PageTool _tool;
    private readonly int _pageId;
    private readonly string _mark = CheckMark.New();

    public FrontTab(Adb adb, PageTool tool, int pageId)
    {
        _adb = adb;
        _tool = tool;
        _pageId = pageId;
    }

    public async Task<PageArea> Locate(CancellationToken cancellationToken)
    {
        var command = OnMarkedPage(
            $"grep -oE '{PageNode}' {LayoutFile}",
            otherwise: $"grep -qE '{PasswordOffer}' {LayoutFile} && input keyevent BACK && echo {OfferClosed}"
        );
        PageArea? area = null;
        var found = await Poll.Until(
            LocateTimeout,
            TimeSpan.FromSeconds(1),
            async token => (area = await TryLocate(command, token)) is not null,
            cancellationToken
        );
        if (found)
            return area!.Value;

        await Unmark(cancellationToken);
        throw new ScriptFailure("The tab of the check is not in front on the device. Nothing was touched.");
    }

    // One command on the device looks again and touches, so that nobody can change the tab in between.
    public async Task Tap(PageArea area, PixelPoint point, CancellationToken cancellationToken)
    {
        var bounds = $@"\[{area.Left},{area.Top}\]\[{area.Right},{area.Bottom}\]";
        var command = OnMarkedPage(
            $"grep -qE '{PageNode}bounds=\"{bounds}\"' {LayoutFile} "
                + $"&& input tap {point.X} {point.Y} && echo {Tapped}"
        );
        var output = await _adb.Shell(command, cancellationToken);
        if (output != Tapped)
        {
            await Unmark(cancellationToken);
            throw new ScriptFailure("The screen changed before the touch. Nothing was touched. Try again.");
        }
    }

    public Task Unmark(CancellationToken cancellationToken) =>
        _tool.Evaluate(
            _pageId,
            $"() => {{ document.getElementById('{ElementId}')?.remove(); return true; }}",
            cancellationToken
        );

    // Chrome covers the page with an offer to sign in with a saved account of the owner. Only an offer for the
    // addresses of the panel and Zitadel is closed: another one belongs to another tab.
    private static string PasswordOffer =>
        $"<node[^>]*text=\"[^\"]*localhost:({string.Join('|', CheckPorts.All)})[^0-9][^>]*:id/touch_to_fill_sheet_subtitle\"";

    // The device decides, because another app or tab can be in front: nothing about it leaves the device. With two
    // pages on the screen it is not clear which one has the mark.
    private string OnMarkedPage(string action, string otherwise = "true") =>
        $"uiautomator dump {LayoutFile} > /dev/null 2>&1; "
        + $"if grep -q '=\"{_mark}\"' {LayoutFile} && [ $(grep -oE '{PageNode}' {LayoutFile} | wc -l) -eq 1 ]; "
        + $"then {action}; else {otherwise}; fi; rm -f {LayoutFile}";

    private async Task<PageArea?> TryLocate(string command, CancellationToken cancellationToken)
    {
        await Mark(cancellationToken);
        // Chrome describes its page only after the first request, so the first answer can lack it.
        var node = await _adb.Shell(command, cancellationToken);
        if (Bounds().Match(node) is { Success: true } match)
            return PageArea.Parse(match);
        if (node == OfferClosed)
            Console.Error.WriteLine("Chrome offered a password saved on the device. The offer was closed.");

        return null;
    }

    // Android leaves out what is outside the visible part, which the keyboard moves and makes smaller. The touch
    // removes the element by itself, because after it the page can be another one.
    private Task<JsonNode?> Mark(CancellationToken cancellationToken) =>
        _tool.Evaluate(
            _pageId,
            $$"""
            () => {
              document.getElementById('{{ElementId}}')?.remove();
              const mark = document.createElement('div');
              mark.id = '{{ElementId}}';
              mark.setAttribute('role', 'img');
              mark.setAttribute('aria-label', '{{_mark}}');
              mark.style.cssText = 'position:fixed;width:4px;height:4px;pointer-events:none;z-index:2147483647';
              mark.style.left = `${visualViewport.offsetLeft + 4}px`;
              mark.style.top = `${visualViewport.offsetTop + 4}px`;
              document.body.append(mark);
              window.addEventListener('pointerdown', () => mark.remove(), { once: true, capture: true });
              return true;
            }
            """,
            cancellationToken
        );

    [GeneratedRegex("""bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]""")]
    private static partial Regex Bounds();
}
