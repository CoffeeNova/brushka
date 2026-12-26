namespace Brushka.Windows.Agent.About;

internal interface IBrowser
{
    Task Open(Uri address);
}
