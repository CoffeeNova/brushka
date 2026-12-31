using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Browsing;

internal sealed class ProviderRequestWatch : IDisposable
{
    private readonly IPage _page;
    private readonly Uri _authority;
    private int _hasRequest;

    public ProviderRequestWatch(IPage page, Uri authority)
    {
        _page = page;
        _authority = authority;
        _page.Request += OnRequest;
    }

    public bool HasRequest => Volatile.Read(ref _hasRequest) != 0;

    public void Dispose()
    {
        _page.Request -= OnRequest;
    }

    private void OnRequest(object? sender, IRequest request)
    {
        if (_authority.IsBaseOf(new Uri(request.Url)))
            Interlocked.Exchange(ref _hasRequest, 1);
    }
}
