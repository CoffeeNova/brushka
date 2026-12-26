using System.Security.Principal;
using Brushka.Windows.Application.Credentials;

namespace Brushka.Windows.Infrastructure.Credentials;

internal sealed class WindowsThreadIdentity : IThreadIdentity
{
    public bool IsImpersonating
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent(ifImpersonating: true);
            return identity is not null;
        }
    }
}
