using System.Text.Json;
using System.Text.Json.Serialization;

namespace Brushka.Web.Panel.UnitTests.Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Person))]
internal sealed partial class TestJsonContext : JsonSerializerContext;

internal sealed record Person(string Name);
