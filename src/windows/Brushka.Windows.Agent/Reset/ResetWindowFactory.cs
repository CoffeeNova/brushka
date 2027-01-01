namespace Brushka.Windows.Agent.Reset;

internal sealed class ResetWindowFactory : IResetWindowFactory
{
    private readonly IResetViewModel _viewModel;

    public ResetWindowFactory(IResetViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public IResetWindow Create()
    {
        var window = new ResetWindow { DataContext = _viewModel };
        _viewModel.Finished += (_, _) => window.Close();
        return window;
    }
}
