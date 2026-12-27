// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>camera.json</c>: how the view shows the map and moves over it.</summary>
internal sealed record CameraFile
{
    public const string FileName = "camera.json";

    public static DataFormat<CameraFile> Format { get; } = new(
        "camera", version: 1, "How the view shows the map and moves over it.", TurnedEarthJson.Default.CameraFile);

    [DataValue("The view of a battle.")]
    public required MapViewSettings View { get; init; }
}
