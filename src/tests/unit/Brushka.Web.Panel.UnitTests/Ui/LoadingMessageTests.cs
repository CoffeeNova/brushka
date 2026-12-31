using System.Globalization;
using Brushka.Web.Panel.Ui;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Ui;

public sealed class LoadingMessageTests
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
}
