namespace Brushka.Windows.Agent.Pairing;

// Outlives the window, so a code that changed while the window was closed is noticed.
internal interface IShownCode
{
    string? Last { get; set; }
}
