using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Brushka.Windows.Agent.Tray;

internal sealed class TrayPresenter : ITrayPresenter
{
    private readonly ITrayViewModel _viewModel;
    private readonly NativeMenuItem _pairing = new();
    private TrayIcon? _icon;

    public TrayPresenter(ITrayViewModel viewModel)
    {
        _viewModel = viewModel;
        _pairing.Click += OnPairingClicked;
    }

    public void Start() => _viewModel.PropertyChanged += OnChanged;

    private void OnChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (_viewModel.IsShown)
            _icon ??= Create();

        if (_icon is not { Menu: { } menu } icon)
            return;

        icon.ToolTipText = _viewModel.Tooltip;
        ShowPairing(menu);
    }

    private void ShowPairing(NativeMenu menu)
    {
        var text = _viewModel.PairingText;
        _pairing.Header = text;
        if (text is null)
            menu.Items.Remove(_pairing);
        else if (!menu.Items.Contains(_pairing))
            menu.Items.Insert(0, _pairing);
    }

    // An event handler cannot return the task. A failure ends the agent, and the service starts it again.
    private async void OnPairingClicked(object? sender, EventArgs e) => await _viewModel.Pair();

    private TrayIcon Create()
    {
        var about = new NativeMenuItem(_viewModel.AboutText);
        about.Click += (_, _) => _viewModel.OpenAbout();
        using var image = AssetLoader.Open(AgentAssets.Icon);
        var icon = new TrayIcon { Icon = new WindowIcon(image), Menu = [about] };
        TrayIcon.SetIcons(Application.Current!, [icon]);
        return icon;
    }
}
