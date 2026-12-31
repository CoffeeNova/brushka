using System.Text.Json;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.UnitTests.Api;

public sealed class PanelJsonContextTests
{
    private const string Id = "11111111-1111-1111-1111-111111111111";

    [Test]
    public void Serialize_WritesCreateFamilyRequest_WhenItIsComplete()
    {
        // Arrange
        var request = new CreateFamilyRequest("Smith", "Europe/Berlin");

        // Act
        var json = JsonSerializer.Serialize(request, PanelJsonContext.Default.CreateFamilyRequest);

        // Assert
        json.ShouldBe("""{"name":"Smith","timeZone":"Europe/Berlin"}""");
    }

    [Test]
    public void Serialize_WritesNullAvatar_WhenChildHasNone()
    {
        // Act
        var json = Serialize(new ChildProfileRequest("Mia"));

        // Assert
        json.ShouldBe("""{"displayName":"Mia","avatar":null}""");
    }

    [Test]
    public void Serialize_WritesAvatar_WhenChildHasOne()
    {
        // Act
        var json = Serialize(new ChildProfileRequest("Mia", "fox"));

        // Assert
        json.ShouldBe("""{"displayName":"Mia","avatar":"fox"}""");
    }

    [Test]
    public void Serialize_EqualsWebOptions_WhenNameIsNotAscii()
    {
        // Arrange
        var request = new ChildProfileRequest("Лёва <3");

        // Act
        var json = Serialize(request);

        // Assert
        json.ShouldBe(JsonSerializer.Serialize(request, JsonSerializerOptions.Web));
    }

    [Test]
    public void Deserialize_ReadsFamily_WhenOptionalMembersAreMissing()
    {
        // Arrange
        var json = $$"""
            {
              "id": "{{Id}}", "name": "Smith", "timeZone": "Europe/Berlin",
              "members": [{ "parentId": "{{Id}}", "role": "Owner", "login": null, "email": null }],
              "children": [{ "id": "{{Id}}", "displayName": "Mia" }]
            }
            """;

        // Act
        var family = JsonSerializer.Deserialize(json, PanelJsonContext.Default.FamilyResponse);

        // Assert
        family.ShouldNotBeNull();
        family.Members.ShouldBe([new FamilyMemberResponse(Guid.Parse(Id), "Owner", null, null)]);
        family.Children.ShouldBe([new FamilyChildResponse(Guid.Parse(Id), "Mia")]);
    }

    [Test]
    public void Deserialize_ReadsNames_WhenCaseDiffers()
    {
        // Arrange
        var json = $$"""{"Id":"{{Id}}","DISPLAYNAME":"Mia","avatar":null}""";

        // Act
        var child = JsonSerializer.Deserialize(json, PanelJsonContext.Default.ChildProfileResponse);

        // Assert
        child.ShouldBe(new ChildProfileResponse(Guid.Parse(Id), "Mia", null));
    }

    private static string Serialize(ChildProfileRequest request) =>
        JsonSerializer.Serialize(request, PanelJsonContext.Default.ChildProfileRequest);
}
