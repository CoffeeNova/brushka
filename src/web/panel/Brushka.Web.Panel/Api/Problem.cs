using System.Collections.ObjectModel;
using System.Text.Json;

namespace Brushka.Web.Panel.Api;

internal sealed record Problem
{
    private const string TypeMember = "type";
    private const string ErrorsMember = "errors";

    private static readonly string[] _standardMembers = [TypeMember, "title", "status", "detail", "instance"];

    public string? Type { get; private init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; private init; } =
        ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty;

    public IReadOnlyDictionary<string, JsonElement> Extensions { get; private init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;

    // Reads each member on its own, so an unexpected one does not hide the others.
    public static Problem From(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            return Empty;

        return new Problem
        {
            Type = body.TryGetProperty(TypeMember, out var type) ? TextOf(type) : null,
            FieldErrors = body.TryGetProperty(ErrorsMember, out var errors)
                ? ReadFieldErrors(errors)
                : Empty.FieldErrors,
            Extensions = ReadExtensions(body),
        };
    }

    private static Problem Empty { get; } = new();

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ReadFieldErrors(JsonElement errors)
    {
        if (errors.ValueKind != JsonValueKind.Object)
            return Empty.FieldErrors;

        var fields = errors
            .EnumerateObject()
            .SelectMany(field => TextsOf(field.Value), (field, text) => (field.Name, Text: text))
            .GroupBy(error => error.Name, error => error.Text, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                field => field.Key,
                IReadOnlyList<string> (field) => [.. field],
                StringComparer.OrdinalIgnoreCase
            );
        return fields.Count == 0 ? Empty.FieldErrors : fields;
    }

    private static IReadOnlyDictionary<string, JsonElement> ReadExtensions(JsonElement body)
    {
        var extensions = new Dictionary<string, JsonElement>();
        foreach (var member in body.EnumerateObject().Where(member => !_standardMembers.Contains(member.Name)))
            extensions[member.Name] = member.Value;
        return extensions.Count == 0 ? Empty.Extensions : extensions;
    }

    private static IEnumerable<string> TextsOf(JsonElement list) =>
        list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Select(TextOf).OfType<string>() : [];

    private static string? TextOf(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
