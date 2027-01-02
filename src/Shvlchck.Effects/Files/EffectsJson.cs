// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Effects;

/// <summary>The code that .NET generates for reading the files of this library.</summary>
/// <remarks>The kind of a part may stand anywhere in it, because a person can write the values in any order.</remarks>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(Shvlchck.Core.Amount))]
[JsonSerializable(typeof(Shvlchck.Core.Color))]
[JsonSerializable(typeof(EffectFile))]
[JsonSerializable(typeof(EffectVariant))]
[JsonSerializable(typeof(ArtStyle))]
[JsonSerializable(typeof(CurvesFile))]
[JsonSerializable(typeof(System.Text.Json.Nodes.JsonObject))]
internal sealed partial class EffectsJson : JsonSerializerContext;
