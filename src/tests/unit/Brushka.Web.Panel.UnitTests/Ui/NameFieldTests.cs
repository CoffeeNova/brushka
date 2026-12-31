using System.Globalization;
using Brushka.Web.Panel.Ui;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Ui;

[SetUICulture("en")]
public sealed class NameFieldTests
{
    private BunitContext _context;

    [SetUp]
    public void CreateContext()
    {
        _context = new BunitContext();
        _context.Services.AddLocalization();
    }

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Render_LinksLabelAndHint_WhenFieldHasBoth()
    {
        // Act
        var field = Render(NameProblem.None, "A nickname is enough.");

        // Assert
        var input = field.Find("input");
        field.Find("label").GetAttribute("for").ShouldBe(input.Id);
        field.Find("label").TextContent.ShouldBe("Name");
        input.GetAttribute("value").ShouldBe("Mia");
        DescriptionsOf(field).ShouldBe(["A nickname is enough."]);
    }

    [Test]
    public void Render_ShowsNoMessage_WhenNameIsFine()
    {
        // Act
        var field = Render(NameProblem.None);

        // Assert
        field.Find("input").HasAttribute("aria-invalid").ShouldBeFalse();
        field.Find("input").HasAttribute("aria-describedby").ShouldBeFalse();
        field.FindAll("p").ShouldBeEmpty();
    }

    [TestCase("en", NameProblem.Empty, "Enter a name.")]
    [TestCase("en", NameProblem.TooLong, "Use at most 40 characters.")]
    [TestCase("en", NameProblem.BadCharacters, "The name has characters that cannot be used. Type it again by hand.")]
    [TestCase("ru", NameProblem.Empty, "Введите имя или название.")]
    [TestCase("ru", NameProblem.TooLong, "Не больше 40 символов.")]
    [TestCase("ru", NameProblem.BadCharacters, "В названии есть недопустимые символы. Введите его вручную.")]
    public void Render_ShowsMessage_WhenNameHasAProblem(string culture, NameProblem problem, string message)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        // Act
        var field = Render(problem, "Hint");

        // Assert
        field.Find("input").GetAttribute("aria-invalid").ShouldBe("true");
        DescriptionsOf(field).ShouldBe(["Hint", message]);
    }

    [Test]
    public void Input_ReportsValue_WhenParentTypes()
    {
        // Arrange
        var typed = string.Empty;
        var field = _context.Render<NameField>(parameters =>
            parameters
                .Add(component => component.Label, "Name")
                .Add(component => component.Value, string.Empty)
                .Add(component => component.MaxLength, 40)
                .Add(component => component.ValueChanged, value => typed = value)
        );

        // Act
        field.Find("input").Input("Max");

        // Assert
        typed.ShouldBe("Max");
    }

    [Test]
    public void Render_SetsNoLengthLimit_WhenFieldIsShown()
    {
        // Act
        var field = Render(NameProblem.None);

        // Assert
        field.Find("input").HasAttribute("maxlength").ShouldBeFalse();
    }

    [TestCase("en", "Loading")]
    [TestCase("ru", "Загрузка")]
    public void Render_ShowsLoading_WhenCultureIsSet(string culture, string text)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        // Act
        var message = _context.Render<LoadingMessage>();

        // Assert
        message.Find("[role=status]").TextContent.ShouldBe(text);
    }

    private IRenderedComponent<NameField> Render(NameProblem problem, string? hint = null) =>
        _context.Render<NameField>(parameters =>
            parameters
                .Add(component => component.Label, "Name")
                .Add(component => component.Hint, hint)
                .Add(component => component.Value, "Mia")
                .Add(component => component.MaxLength, 40)
                .Add(component => component.Problem, problem)
        );

    private static IEnumerable<string> DescriptionsOf(IRenderedComponent<NameField> field) =>
        field
            .Find("input")
            .GetAttribute("aria-describedby")
            .ShouldNotBeNull()
            .Split(' ')
            .Select(id => field.Find($"#{id}").TextContent);
}
