using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.BuildingBlocks.UnitTests.Application;

public sealed class CommitAttemptsTests
{
    private const string Saved = "saved";

    [Test]
    public async Task Run_ReturnsResult_WhenFirstAttemptSucceeds()
    {
        // Arrange
        var calls = 0;

        // Act
        var result = await CommitAttempts.Run(_ => Attempt(++calls, succeedsAt: 1), Cancellation);

        // Assert
        result.ShouldBe(Saved);
        calls.ShouldBe(1);
    }

    [Test]
    public async Task Run_ReturnsResult_WhenAttemptSucceedsAfterConflict()
    {
        // Arrange
        var calls = 0;

        // Act
        var result = await CommitAttempts.Run(_ => Attempt(++calls, succeedsAt: 2), Cancellation);

        // Assert
        result.ShouldBe(Saved);
        calls.ShouldBe(2);
    }

    [Test]
    public async Task Run_Throws_WhenEveryAttemptConflicts()
    {
        // Arrange
        var calls = 0;

        // Act and Assert
        await Should.ThrowAsync<InvalidOperationException>(() =>
            CommitAttempts.Run(_ => Attempt(++calls, succeedsAt: 4), Cancellation)
        );
        calls.ShouldBe(3);
    }

    [Test]
    public async Task Run_Throws_WhenEveryCommitConflicts()
    {
        // Arrange
        var commits = Substitute.For<IModuleCommits>();
        commits.Commit(Cancellation).Returns(new ConflictError());

        // Act and Assert
        await Should.ThrowAsync<InvalidOperationException>(() => CommitAttempts.Run(commits.Commit, Cancellation));
        await commits.Received(3).Commit(Cancellation);
    }

    [Test]
    public async Task Finish_ReturnsResult_WhenCommitSucceeds()
    {
        // Arrange
        var commits = Substitute.For<IModuleCommits>();
        commits.Commit(Cancellation).Returns(new ChangesCommitted());

        // Act
        var attempt = await CommitAttempts.Finish(commits, Saved, Cancellation);

        // Assert
        attempt.Value.ShouldBeOfType<AttemptFinished<string>>().Result.ShouldBe(Saved);
    }

    [Test]
    public async Task Finish_ReturnsConflict_WhenCommitConflicts()
    {
        // Arrange
        var commits = Substitute.For<IModuleCommits>();
        commits.Commit(Cancellation).Returns(new ConflictError());

        // Act
        var attempt = await CommitAttempts.Finish(commits, Saved, Cancellation);

        // Assert
        attempt.Value.ShouldBeOfType<ConflictError>();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static Task<AttemptResult<string>> Attempt(int call, int succeedsAt) =>
        Task.FromResult<AttemptResult<string>>(
            call == succeedsAt ? new AttemptFinished<string>(Saved) : new ConflictError()
        );
}
