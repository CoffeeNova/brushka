using Avalonia;
using Avalonia.Markup.Xaml;

namespace Brushka.Windows.Agent;

public sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}
