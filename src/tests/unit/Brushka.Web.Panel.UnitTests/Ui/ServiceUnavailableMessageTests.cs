using System.Globalization;
using Brushka.Web.Panel.Ui;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Ui;

public sealed class ServiceUnavailableMessageTests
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

    [TestCase(
        "en",
        "Service not available",
        "The devices keep following the rules. Check your connection and try again.",
        "Try again"
    )]
    [TestCase(
        "ru",
        "Сервис недоступен",
        "Устройства продолжают соблюдать правила. Проверьте подключение и попробуйте ещё раз.",
        "Попробовать ещё раз"
    )]
    public void Render_ShowsTextsInLanguage_WhenCultureIsSet(string culture, string title, string text, string label)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);

        // Act
        var message = _context.Render<ServiceUnavailableMessage>();

        // Assert
        var alert = message.Find("[role=alert]");
        alert.TextContent.ShouldContain(title);
        alert.TextContent.ShouldContain(text);
        message.Find("button").TextContent.ShouldBe(label);
    }

    [Test]
    public void Retry_CallsBack_WhenClicked()
    {
        // Arrange
        var retries = 0;
        var message = _context.Render<ServiceUnavailableMessage>(parameters =>
            parameters.Add(component => component.OnRetry, () => retries++)
        );

        // Act
        message.Find("button").Click();

        // Assert
        retries.ShouldBe(1);
    }
}
