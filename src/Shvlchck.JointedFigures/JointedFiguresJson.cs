// 261231_code
// 261231_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.JointedFigures;

/// <summary>The code that .NET generates for reading and writing the files of this library.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(JointedFigureFile))]
[JsonSerializable(typeof(JointedMovementsFile))]
internal sealed partial class JointedFiguresJson : JsonSerializerContext;
