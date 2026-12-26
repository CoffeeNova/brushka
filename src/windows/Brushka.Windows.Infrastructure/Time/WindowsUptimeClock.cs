using System.Runtime.InteropServices;
using Brushka.Windows.Application.Time;

namespace Brushka.Windows.Infrastructure.Time;

internal sealed partial class WindowsUptimeClock : IUptimeClock
{
    public TimeSpan Elapsed => TimeSpan.FromMilliseconds((long)GetTickCount64());

    [LibraryImport("kernel32.dll")]
    private static partial ulong GetTickCount64();
}
