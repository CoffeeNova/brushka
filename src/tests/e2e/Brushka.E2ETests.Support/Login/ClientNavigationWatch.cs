using Brushka.E2ETests.Support.Stack;
using Microsoft.Playwright;

namespace Brushka.E2ETests.Support.Login;

internal sealed class ClientNavigationWatch : IDisposable
{
    private readonly IPage _page;
    private int _clientFailed;

    public ClientNavigationWatch(IPage page)
    {
        _page = page;
        _page.RequestFailed += OnRequestFailed;
    }

    public bool ClientFailed => Volatile.Read(ref _clientFailed) != 0;

    public void Dispose()
    {
        _page.RequestFailed -= OnRequestFailed;
    }

    private void OnRequestFailed(object? sender, IRequest request)
    {
        if (!request.IsNavigationRequest || request.Frame != _page.MainFrame)
            return;
        Interlocked.Exchange(ref _clientFailed, ClientAddress.IsClientUrl(request.Url) ? 1 : 0);
    }
}
