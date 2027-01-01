namespace Brushka.Windows.Agent.Browsing;

internal interface IBrowser
{
    Task Open(Uri address);
}
