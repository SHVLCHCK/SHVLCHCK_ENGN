// 261230_code
// 261230_documentation
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Shvlchck.Composing.Writing;

namespace Shvlchck.Composing;

/// <summary>Reads the genres, stingers and templates that are inside the library.</summary>
internal static class EmbeddedJson
{
    /// <param name="name">The LogicalName from the project file.</param>
    /// <param name="typeInfo">The code that .NET generates for the type.</param>
    public static T Read<T>(string name, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        using Stream stream = typeof(EmbeddedJson).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The library has no resource named '{name}'.");
        return JsonSerializer.Deserialize(stream, typeInfo)!;
    }
}

/// <summary>The code that .NET generates to read genres and templates.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Genre))]
[JsonSerializable(typeof(IReadOnlyList<SongTemplate>))]
internal sealed partial class ComposingJson : JsonSerializerContext;
