namespace Brushka.Windows.Application.Credentials;

public interface IThreadIdentity
{
    bool IsImpersonating { get; }
}
