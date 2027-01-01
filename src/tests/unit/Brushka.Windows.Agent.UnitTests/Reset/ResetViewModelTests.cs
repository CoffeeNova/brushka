using Brushka.Windows.Agent.Reset;

namespace Brushka.Windows.Agent.UnitTests.Reset;

[SetUICulture("en-US")]
public sealed class ResetViewModelTests
{
    private const string Problem = "It did not work. Nothing was confirmed by Brushka on this PC.";

    private IResetClient _client = null!;
    private TaskCompletionSource<ResetResult> _answer = null!;
    private ResetViewModel _viewModel = null!;
    private int _finished;

    [SetUp]
    public void SetUp()
    {
        _answer = new TaskCompletionSource<ResetResult>();
        _client = Substitute.For<IResetClient>();
        _client.Reset(default).ReturnsForAnyArgs(_ => _answer.Task);
        _viewModel = new ResetViewModel(_client);
        _finished = 0;
        _viewModel.Finished += (_, _) => _finished++;
    }

    [Test]
    public void ConfirmText_AsksForConfirmation_WhenWindowOpens()
    {
        // Assert
        _viewModel.Title.ShouldBe("Connect this PC again");
        _viewModel.Text.ShouldStartWith("This PC will leave its family, and its limits stop at once.");
        _viewModel.ConfirmText.ShouldBe("Connect again");
        _viewModel.CancelText.ShouldBe("Cancel");
        _viewModel.Problem.ShouldBeNull();
        _viewModel.IsBusy.ShouldBeFalse();
    }

    [Test]
    public async Task Confirm_RaisesFinished_WhenDone()
    {
        // Arrange
        _answer.SetResult(new ResetConfirmed());

        // Act
        await _viewModel.Confirm();

        // Assert
        _finished.ShouldBe(1);
        _viewModel.Problem.ShouldBeNull();
    }

    [Test]
    public async Task Confirm_ShowsProblemAndRetry_WhenNotDone()
    {
        // Arrange
        _answer.SetResult(new ResetNotDoneError());
        var changes = 0;
        _viewModel.PropertyChanged += (_, _) => changes++;

        // Act
        await _viewModel.Confirm();

        // Assert
        _finished.ShouldBe(0);
        _viewModel.Problem.ShouldBe(Problem);
        _viewModel.ConfirmText.ShouldBe("Try again");
        _viewModel.IsBusy.ShouldBeFalse();
        changes.ShouldBe(2);
    }

    [Test]
    public async Task Confirm_SendsOnce_WhenCalledWhileBusy()
    {
        // Arrange
        var first = _viewModel.Confirm();
        var wasBusy = _viewModel.IsBusy;

        // Act
        await _viewModel.Confirm();
        _answer.SetResult(new ResetConfirmed());
        await first;

        // Assert
        wasBusy.ShouldBeTrue();
        await _client.ReceivedWithAnyArgs(1).Reset(default);
    }

    [Test]
    public async Task Confirm_ClearsProblem_WhenTriedAgain()
    {
        // Arrange
        _answer.SetResult(new ResetNotDoneError());
        await _viewModel.Confirm();
        _answer = new TaskCompletionSource<ResetResult>();

        // Act
        var second = _viewModel.Confirm();
        var problem = _viewModel.Problem;
        var confirmText = _viewModel.ConfirmText;
        _answer.SetResult(new ResetConfirmed());
        await second;

        // Assert
        problem.ShouldBeNull();
        confirmText.ShouldBe("Try again");
        _finished.ShouldBe(1);
    }
}
