using System.Text.Json.Serialization.Metadata;

namespace Brushka.Web.Panel.Api;

internal sealed record ApiContent
{
    private ApiContent(object value, JsonTypeInfo typeInfo)
    {
        Value = value;
        TypeInfo = typeInfo;
    }

    public object Value { get; }

    public JsonTypeInfo TypeInfo { get; }

    public static ApiContent Json<T>(T value, JsonTypeInfo<T> typeInfo)
        where T : notnull => new(value, typeInfo);
}
