using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

internal static class JsonFile
{
    public static async Task<T?> Read<T>(string path, JsonTypeInfo<T> type, CancellationToken cancellationToken)
        where T : class
    {
        if (!File.Exists(path))
            return null;

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonSerializer.Deserialize(json, type);
    }

    // Takes no token: whatever was started or created must reach the file, also after Ctrl+C.
    public static async Task Save<T>(string path, T value, JsonTypeInfo<T> type)
    {
        var temporary = $"{path}.tmp";
        var json = JsonSerializer.Serialize(value, type);
        await File.WriteAllTextAsync(temporary, json, CancellationToken.None);
        File.Move(temporary, path, overwrite: true);
    }
}
