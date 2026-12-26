using Brushka.Windows.Application.Security;
using Brushka.Windows.Application.Storage;
using Brushka.Windows.Infrastructure.Security;
using Brushka.Windows.Infrastructure.Storage;

namespace Brushka.Windows.Infrastructure.Bootstrap;

// Adapters needed before the container exists.
public static class StartupAdapters
{
    public static IRedirectionGuard CreateRedirectionGuard() => new RedirectionGuard();

    public static IFileSystem CreateFileSystem() => new WindowsFileSystem();

    public static IKnownFolders CreateKnownFolders() => new WindowsKnownFolders();
}
