namespace Brushka.Windows.Agent.Overlay;

internal interface IOverlayViewModel
{
    string Heading { get; }

    string Text { get; }

    string ActionText { get; }

    void Act();
}
