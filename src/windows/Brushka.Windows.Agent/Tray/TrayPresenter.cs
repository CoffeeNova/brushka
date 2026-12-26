using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Brushka.Windows.Agent.Tray;

internal sealed class TrayPresenter : ITrayPresenter
{
    private readonly ITrayViewModel _viewModel;
    private TrayIcon? _icon;

    public TrayPresenter(ITrayViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public void Start() => _viewModel.PropertyChanged += OnChanged;

    private void OnChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (_viewModel.IsShown)
            _icon ??= Create();

        _icon?.ToolTipText = _viewModel.Tooltip;
    }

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
