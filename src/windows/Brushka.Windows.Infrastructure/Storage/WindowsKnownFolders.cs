using Brushka.Windows.Application.Storage;

namespace Brushka.Windows.Infrastructure.Storage;

internal sealed class WindowsKnownFolders : IKnownFolders
{
    public string ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
}
