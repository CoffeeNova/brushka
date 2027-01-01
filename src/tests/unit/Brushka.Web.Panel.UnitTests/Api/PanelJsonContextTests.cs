using System.Text.Json;
using Brushka.Shared.Contracts.Devices;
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

    [Test]
    public void Serialize_WritesPreviewRequest_WhenItIsComplete()
    {
        // Arrange
        var request = new PairingPreviewRequest(Guid.Parse(Id), "BCDF-GHJK");

        // Act
        var json = JsonSerializer.Serialize(request, PanelJsonContext.Default.PairingPreviewRequest);

        // Assert
        json.ShouldBe($$"""{"familyId":"{{Id}}","userCode":"BCDF-GHJK"}""");
    }

    [Test]
    public void Serialize_WritesConfirmRequest_WhenItIsComplete()
    {
        // Arrange
        var request = new ConfirmPairingRequest(Guid.Parse(Id), "BCDF-GHJK", "Den");

        // Act
        var json = JsonSerializer.Serialize(request, PanelJsonContext.Default.ConfirmPairingRequest);

        // Assert
        json.ShouldBe($$"""{"familyId":"{{Id}}","userCode":"BCDF-GHJK","name":"Den"}""");
    }

    [Test]
    public void Deserialize_ReadsPreview_WhenItIsComplete()
    {
        // Arrange
        var json = """{"osVersion":"Windows 11","clientVersion":"0.1.0","startedAt":"2026-12-31T12:00:00+00:00"}""";

        // Act
        var preview = JsonSerializer.Deserialize(json, PanelJsonContext.Default.PairingPreviewResponse);

        // Assert
        var startedAt = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        preview.ShouldBe(new PairingPreviewResponse("Windows 11", "0.1.0", startedAt));
    }

    [Test]
    public void Deserialize_ReadsDevice_WhenItIsComplete()
    {
        // Arrange
        var json = $$"""
            {
              "id": "{{Id}}", "name": "Den", "platform": "windows", "osVersion": "Windows 11",
              "clientVersion": "0.1.0", "createdAt": "1970-01-01T00:00:00+00:00",
              "lastSyncAt": "2026-12-31T12:00:00+00:00"
            }
            """;

        // Act
        var device = JsonSerializer.Deserialize(json, PanelJsonContext.Default.DeviceResponse);

        // Assert
        var expected = new DeviceResponse(
            Guid.Parse(Id),
            "Den",
            "windows",
            "Windows 11",
            "0.1.0",
            DateTimeOffset.UnixEpoch,
            new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero)
        );
        device.ShouldBe(expected);
    }

    [Test]
    public void Deserialize_ReadsNoSyncTime_WhenApiDoesNotSendIt()
    {
        // Arrange
        var json = $$"""
            {
              "id": "{{Id}}", "name": "Den", "platform": "windows", "osVersion": "Windows 11",
              "clientVersion": "0.1.0", "createdAt": "1970-01-01T00:00:00+00:00"
            }
            """;

        // Act
        var device = JsonSerializer.Deserialize(json, PanelJsonContext.Default.DeviceResponse);

        // Assert
        device.ShouldNotBeNull();
        device.LastSyncAt.ShouldBeNull();
    }

    [TestCase(null, """{"childId":null}""")]
    [TestCase(Id, $$"""{"childId":"{{Id}}"}""")]
    public void Serialize_WritesChild_WhenAccountIsMappedOrUnmapped(string? childId, string expected)
    {
        // Arrange
        var request = new MapAccountRequest(childId is null ? null : Guid.Parse(childId));

        // Act
        var json = JsonSerializer.Serialize(request, PanelJsonContext.Default.MapAccountRequest);

        // Assert
        json.ShouldBe(expected);
    }

    [Test]
    public void Deserialize_ReadsAccounts_WhenNameAndChildAreMissing()
    {
        // Arrange
        var json = $$"""
            [
              { "id": "{{Id}}", "displayName": null, "isAdmin": true, "childId": null },
              { "id": "{{Id}}", "displayName": "mia", "isAdmin": false, "childId": "{{Id}}" }
            ]
            """;

        // Act
        var accounts = JsonSerializer.Deserialize(json, PanelJsonContext.Default.IReadOnlyListDeviceAccountResponse);

        // Assert
        var id = Guid.Parse(Id);
        accounts.ShouldBe([new(id, null, true, null), new(id, "mia", false, id)]);
    }

    private static string Serialize(ChildProfileRequest request) =>
        JsonSerializer.Serialize(request, PanelJsonContext.Default.ChildProfileRequest);
}
