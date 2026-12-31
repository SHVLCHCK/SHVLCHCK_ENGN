// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Pieces;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>models.json</c>: what stands around in the tunnels and in the village.</summary>
internal sealed record ModelsFile
{
    public const string FileName = "models.json";

    public static DataFormat<ModelsFile> Format { get; } = new(
        "models", version: 1, "What stands around in the tunnels and in the village, made of simple shapes.", GameJson.Default.ModelsFile);

    [DataValue("The color of the dark line around everything, which is that of the figures.")]
    public required Color LineColor { get; init; }

    [DataValue("How wide that line usually is, in tiles.", Minimum = 0, Maximum = 0.2)]
    public required float Line { get; init; }

    [DataValue("How many tiles wide and high one picture is.", Minimum = 0.1, Maximum = 100)]
    public required float TilesPerPicture { get; init; }

    [DataValue("The models by their names.")]
    public required IReadOnlyDictionary<string, PieceModel> Models { get; init; }

    /// <summary>Lists all pictures of the models.</summary>
    public IEnumerable<string> ListPictures()
    {
        return Models.Values.SelectMany(model => model.Pieces).Select(piece => piece.Picture).OfType<string>().Distinct();
    }
}
