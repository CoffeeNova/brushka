using Brushka.Windows.Agent.About;

namespace Brushka.Windows.Agent.UnitTests.Tray;

internal sealed class FakeAboutPresenter : IAboutPresenter
{
    public int Shown { get; private set; }

    public void Show() => Shown++;
}
