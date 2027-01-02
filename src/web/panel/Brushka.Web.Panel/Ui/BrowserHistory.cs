using Microsoft.JSInterop;

namespace Brushka.Web.Panel.Ui;

internal sealed class BrowserHistory : IBrowserHistory
{
    private readonly IJSRuntime _browser;
    private readonly ILogger<BrowserHistory> _logger;

    public BrowserHistory(IJSRuntime browser, ILogger<BrowserHistory> logger)
    {
        _browser = browser;
        _logger = logger;
    }

    public async Task<bool> GoBack(CancellationToken cancellationToken)
    {
        try
        {
            await _browser.InvokeVoidAsync("history.back", cancellationToken);
            return true;
        }
        catch (JSException exception)
        {
            _logger.LogWarning(exception, "The browser did not go back.");
            return false;
        }
    }
}
