using Brushka.Web.E2ETests.Browsing;
using Microsoft.Playwright;

namespace Brushka.Web.E2ETests.Checks;

public sealed class FailureEvidenceTests
{
    private const string Folder = "evidence";
    private const string TestName = "WEB_SIG_01_Any";

    private readonly List<string?> _traces = [];
    private readonly List<PageScreenshotOptions> _screenshots = [];
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    [SetUp]
    public void SetUp()
    {
        _traces.Clear();
        _screenshots.Clear();
        _context = Substitute.For<IBrowserContext>();
        _page = Substitute.For<IPage>();
        _context
            .Tracing.StopAsync(Arg.Do<TracingStopOptions?>(options => _traces.Add(options?.Path)))
            .Returns(Task.CompletedTask);
        _page.ScreenshotAsync(Arg.Do<PageScreenshotOptions>(_screenshots.Add)).Returns(Task.FromResult<byte[]>([]));
    }

    [TearDown]
    public async Task TearDown()
    {
        await _page.DisposeAsync();
        await _context.DisposeAsync();
    }

    [Test]
    public async Task Save_WritesTraceAndScreenshot_WhenTestFailed()
    {
        // Arrange
        var evidence = new FailureEvidence(Folder, TestName);

        // Act
        await evidence.Save(_context, _page, TestOutcome.Failed);

        // Assert
        AssertInFolder(_traces.ShouldHaveSingleItem());
        var screenshot = _screenshots.ShouldHaveSingleItem();
        AssertInFolder(screenshot.Path);
        screenshot.FullPage.ShouldBe(true);
    }

    [Test]
    public async Task Save_WritesNothing_WhenTestPassed()
    {
        // Arrange
        var evidence = new FailureEvidence(Folder, TestName);

        // Act
        await evidence.Save(_context, _page, TestOutcome.Passed);

        // Assert
        _traces.ShouldBe([null]);
        _screenshots.ShouldBeEmpty();
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task Start_RecordsNothing_WhenFolderIsNotSet(string? folder)
    {
        // Arrange
        var evidence = new FailureEvidence(folder, TestName);

        // Act
        await evidence.Start(_context);

        // Assert
        await _context.Tracing.DidNotReceiveWithAnyArgs().StartAsync();
    }

    [Test]
    public async Task Save_WritesNothing_WhenFolderIsNotSet()
    {
        // Arrange
        var evidence = new FailureEvidence(null, TestName);

        // Act
        await evidence.Save(_context, _page, TestOutcome.Failed);

        // Assert
        _traces.ShouldBeEmpty();
        _screenshots.ShouldBeEmpty();
    }

    [Test]
    public async Task Save_StillWritesTrace_WhenScreenshotFails()
    {
        // Arrange
        _page
            .ScreenshotAsync(Arg.Any<PageScreenshotOptions>())
            .Returns(Task.FromException<byte[]>(new PlaywrightException("page is closed")));
        var evidence = new FailureEvidence(Folder, TestName);

        // Act
        await evidence.Save(_context, _page, TestOutcome.Failed);

        // Assert
        AssertInFolder(_traces.ShouldHaveSingleItem());
    }

    [Test]
    public async Task Save_DoesNotThrow_WhenTraceFails()
    {
        // Arrange
        _context
            .Tracing.StopAsync(Arg.Any<TracingStopOptions>())
            .Returns(Task.FromException(new PlaywrightException("context is closed")));
        var evidence = new FailureEvidence(Folder, TestName);

        // Act
        var save = () => evidence.Save(_context, _page, TestOutcome.Failed);

        // Assert
        await Should.NotThrowAsync(save());
    }

    [Test]
    public async Task Save_ReplacesInvalidCharacters_WhenTestHasArguments()
    {
        // Arrange
        var evidence = new FailureEvidence(Folder, """X("ru-RU","ru")""");

        // Act
        await evidence.Save(_context, _page, TestOutcome.Failed);

        // Assert
        var name = Path.GetFileName(_traces.ShouldHaveSingleItem()).ShouldNotBeNull();
        name.ShouldStartWith("X__ru-RU___ru__");
        name.ShouldNotContain("\"");
    }

    [Test]
    public async Task Save_WritesDifferentFiles_WhenTestHasTwoBrowsers()
    {
        // Arrange
        var first = new FailureEvidence(Folder, TestName);
        var second = new FailureEvidence(Folder, TestName);
        await first.Save(_context, _page, TestOutcome.Failed);

        // Act
        await second.Save(_context, _page, TestOutcome.Failed);

        // Assert
        _traces.Count.ShouldBe(2);
        _traces.ShouldBeUnique();
    }

    private static void AssertInFolder(string? path)
    {
        path.ShouldNotBeNull();
        Path.GetDirectoryName(path).ShouldBe(Folder);
        Path.GetFileName(path).ShouldContain(TestName);
    }
}
