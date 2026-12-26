namespace Brushka.Windows.Application.Storage;

public interface IDataRootProtection
{
    EnsureDataRootResult Ensure(string dataRoot);
}
