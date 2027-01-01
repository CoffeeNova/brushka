using Brushka.Windows.Agent.Windowing;

namespace Brushka.Windows.Agent.Pairing;

internal interface IPairingWindow : IShownWindow
{
    IPairingViewModel ViewModel { get; }
}
