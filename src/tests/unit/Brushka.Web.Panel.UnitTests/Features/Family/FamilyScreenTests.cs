using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Family;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Family;

[SetUICulture("en")]
public sealed class FamilyScreenTests
{
    private const string Found = "found";
    private const string Unavailable = "unavailable";
    private const string LostSession = "lost session";
    private const string Pending = "pending";

    private static readonly FamilyChildResponse _mia = new(Guid.NewGuid(), "<b>Mia</b>");
    private static readonly FamilyChildResponse _adam = new(Guid.NewGuid(), "Adam", "old-key");
    private static readonly FamilyResponse _emptyFamily = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], []);
    private static readonly FamilyResponse _family = _emptyFamily with { Children = [_mia, _adam] };

    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Open_ShowsLoading_WhenFamilyIsNotLoaded()
    {
        // Arrange
        _context
            .ParentFamily.Get(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ParentFamilyResult>().Task);

        // Act
        var app = Open();

        // Assert
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void Open_ShowsForm_WhenParentHasNoFamily()
    {
        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Create your family");
        app.Find("select").GetAttribute("value").ShouldBe("Europe/Berlin");
        app.FindAll("option").Select(zone => zone.TextContent).ShouldBe(["Tokyo (+9)", "Berlin (+1)"]);
        app.FindAll("main ul").ShouldBeEmpty();
    }

    [Test]
    public void Open_ListsNoTimeZones_WhenParentHasFamily()
    {
        // Arrange
        _context.SetFamily(_family);

        // Act
        Open();

        // Assert
        _context.TimeZones.DidNotReceive().List();
    }

    [Test]
    public void Open_ShowsRetry_WhenFamilyIsUnavailable()
    {
        // Arrange
        _context.SetFamily(new ServiceUnavailableError(), _emptyFamily);
        var app = Open();

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Family Smith");
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        _context.SetFamily(new SessionLostError());

        // Act
        var app = Open();

        // Assert
        app.Find("main").TextContent.Trim().ShouldBeEmpty();
        app.FindAll("main form").ShouldBeEmpty();
    }

    [Test]
    public void Submit_CreatesFamily_WhenInputIsValid()
    {
        // Arrange
        _context.SetFamily(new NoFamilyYet(), _emptyFamily);
        AnswerCreate(_emptyFamily);
        var app = Open();

        // Act
        Submit(app, "  Smith ", "Asia/Tokyo");

        // Assert
        AssertCreated("Smith", "Asia/Tokyo");
        app.Find("main h1").TextContent.ShouldBe("Family Smith");
    }

    [TestCase("", "Enter a name.")]
    [TestCase(
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
        "Use at most 60 characters.",
        Description = "61 letters"
    )]
    public void Submit_SendsNothing_WhenNameIsRefused(string name, string message)
    {
        // Arrange
        var app = Open();

        // Act
        Submit(app, name);

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldBe(message);
        app.Find("input").GetAttribute("aria-invalid").ShouldBe("true");
        AssertCreateCalls(0);
    }

    [Test]
    public void Submit_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        var answer = new TaskCompletionSource<CreateFamilyResult>();
        Create().Returns(answer.Task);
        var app = Open();
        Submit(app, "Smith");

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertCreateCalls(1);
    }

    [Test]
    public void Submit_ShowsFamily_WhenItAlreadyExists()
    {
        // Arrange
        _context.SetFamily(new NoFamilyYet(), _emptyFamily);
        AnswerCreate(new FamilyExistsError());
        var app = Open();

        // Act
        Submit(app, "Jones");

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Family Smith");
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Submit_AsksToConfirmEmail_WhenItIsUnconfirmed()
    {
        // Arrange
        AnswerCreate(new EmailNotConfirmedError());
        var app = Open();

        // Act
        Submit(app, "Smith", "Asia/Tokyo");

        // Assert
        app.Find("main [role=alert]")
            .TextContent.Trim()
            .ShouldBe("Confirm your email address, then sign out and sign in again.");
        AssertInput(app, "Smith", "Asia/Tokyo");
    }

    [Test]
    public void Submit_ShowsMessages_WhenApiRefusesInput()
    {
        // Arrange
        AnswerCreate(new InvalidInputError(["Bad name.", "Bad zone."]));
        var app = Open();

        // Act
        Submit(app, "Smith", "Asia/Tokyo");

        // Assert
        app.FindAll("main [role=alert] p").Select(message => message.TextContent).ShouldBe(["Bad name.", "Bad zone."]);
        AssertInput(app, "Smith", "Asia/Tokyo");
    }

    [Test]
    public void Submit_KeepsInput_WhenServiceIsUnavailable()
    {
        // Arrange
        AnswerCreate(new ServiceUnavailableError());
        var app = Open();

        // Act
        Submit(app, "Smith", "Asia/Tokyo");

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldContain("Service not available");
        AssertInput(app, "Smith", "Asia/Tokyo");
    }

    [Test]
    public void Submit_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        AnswerCreate(new SessionLostError());
        var app = Open();

        // Act
        Submit(app, "Smith");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        AssertCreateCalls(1);
    }

    [Test]
    public void Retry_SendsCurrentInput_WhenNameWasEdited()
    {
        // Arrange
        AnswerCreate(new ServiceUnavailableError());
        var app = Open();
        Submit(app, "Smith");
        app.Find("input").Input("Jones");

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        AssertCreated("Jones", "Europe/Berlin");
        AssertCreateCalls(2);
    }

    [Test]
    public void Open_ShowsEmptyList_WhenFamilyHasNoChildren()
    {
        // Arrange
        _context.SetFamily(_emptyFamily);

        // Act
        var app = Open();

        // Assert
        app.Find("main").TextContent.ShouldContain("Nobody is here yet.");
        var add = app.Find("main a[href='/family/children/new']");
        add.TextContent.ShouldBe("Add a child");
        add.ClassList.ShouldContain("primary");
        _context.FamilyClient.DidNotReceive().FindDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public void Open_ListsChildren_WhenFamilyHasSome()
    {
        // Arrange
        _context.SetFamily(_family);

        // Act
        var app = Open();

        // Assert
        var rows = app.FindAll("main li a");
        rows.Select(row => row.TextContent.Trim()).ShouldBe(["<b>Mia</b>", "Adam"]);
        rows.Select(row => row.GetAttribute("href"))
            .ShouldBe([$"/family/children/{_mia.Id}", $"/family/children/{_adam.Id}"]);
        app.FindAll("main li svg[aria-hidden=true]").Count.ShouldBe(2);
        app.Find("main a[href='/family/children/new']").ClassList.ShouldNotContain("primary");
    }

    [Test]
    public void Open_ShowsHint_WhenFamilyHasNoDevice()
    {
        // Arrange
        _context.SetFamily(_family);

        // Act
        var app = Open();

        // Assert
        app.Find("main").TextContent.ShouldContain("Next: connect a device");
        app.Find("main a[href='/devices']").TextContent.ShouldBe("Go to devices");
        _context.FamilyClient.Received(1).FindDevices(_family.Id, Arg.Any<CancellationToken>());
    }

    [TestCase(Found)]
    [TestCase(Unavailable)]
    [TestCase(LostSession)]
    [TestCase(Pending)]
    public void Open_ShowsNoHint_WhenDevicesExistOrAreUnknown(string devices)
    {
        // Arrange
        _context.SetFamily(_family);
        _context.FamilyClient.FindDevices(_family.Id, Arg.Any<CancellationToken>()).Returns(DevicesAnswer(devices));

        // Act
        var app = Open();

        // Assert
        app.FindAll("main li").Count.ShouldBe(2);
        app.FindAll("main a[href='/devices']").ShouldBeEmpty();
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    private IRenderedComponent<App> Open() => _context.Open("/family", new SignedIn("Anna"));

    private Task<CreateFamilyResult> Create() =>
        _context.FamilyClient.CreateFamily(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    private void AnswerCreate(CreateFamilyResult answer) => Create().Returns(answer);

    private void AssertCreated(string name, string timeZone) =>
        _context.FamilyClient.Received(1).CreateFamily(name, timeZone, Arg.Any<CancellationToken>());

    private void AssertCreateCalls(int count) =>
        _context
            .FamilyClient.Received(count)
            .CreateFamily(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    private static void Submit(IRenderedComponent<App> app, string name, string timeZone = "Europe/Berlin")
    {
        app.Find("input").Input(name);
        app.Find("select").Change(timeZone);
        app.Find("main form").Submit();
    }

    private static void AssertInput(IRenderedComponent<App> app, string name, string timeZone)
    {
        app.Find("input").GetAttribute("value").ShouldBe(name);
        app.Find("select").GetAttribute("value").ShouldBe(timeZone);
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeFalse();
    }

    private static Task<DevicePresenceResult> DevicesAnswer(string answer) =>
        answer switch
        {
            Found => Task.FromResult<DevicePresenceResult>(new DevicesFound()),
            Unavailable => Task.FromResult<DevicePresenceResult>(new ServiceUnavailableError()),
            LostSession => Task.FromResult<DevicePresenceResult>(new SessionLostError()),
            Pending => new TaskCompletionSource<DevicePresenceResult>().Task,
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown answer."),
        };
}
