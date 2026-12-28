// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>A spot on the stage where one person can stand. <c>stage.json</c> says where each one is.</summary>
[JsonConverter(typeof(DataEnumConverter<StageSpot>))]
internal enum StageSpot
{
    FarLeft,
    Left,
    Middle,
    Right,
    FarRight,
}
