// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Cameras;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>The contents of <c>camera.json</c>: the views that a key changes between.</summary>
internal sealed record CamerasFile
{
    public const string FileName = "camera.json";

    public static DataFormat<CamerasFile> Format { get; } = new(
        "camera", version: 1, "How the camera follows the car.", RoadworksJson.Default.CamerasFile);

    [DataValue("The views. The game starts with the first one, and a key changes to the next.")]
    public required IReadOnlyList<ChaseCameraSettings> Views { get; init; }

    /// <summary>Finds the mistakes that the schema cannot express.</summary>
    /// <exception cref="ShvlchckException">Thrown when there is no view.</exception>
    public static CamerasFile Read(GameData data)
    {
        CamerasFile cameras = data.Read(FileName, Format);
        return cameras.Views.Count > 0
            ? cameras
            : throw DataMistake.In(FileName, "'views' is empty. The camera needs at least one view.");
    }
}
