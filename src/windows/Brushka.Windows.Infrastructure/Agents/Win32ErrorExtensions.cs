namespace Brushka.Windows.Infrastructure.Agents;

internal static class Win32ErrorExtensions
{
    private const int CodeMask = 0xFFFF;

    extension(Exception exception)
    {
        // The Win32 code of an I/O or access failure sits in the low word of its HResult.
        public int Win32Error => exception.HResult & CodeMask;
    }
}
