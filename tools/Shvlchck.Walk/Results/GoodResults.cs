// 270101_code
// 270101_documentation
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Shvlchck.Graphics;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Results;

/// <summary>What a stop was like in the last good walk.</summary>
/// <param name="Picture">The picture, made small.</param>
/// <param name="Deeds">What the person did, and what the game said afterwards.</param>
internal sealed record GoodResult(Image Picture, IReadOnlyList<Deed> Deeds);

/// <summary>The folder with what was good. Git keeps it, and the option <c>--accept</c> writes it.</summary>
/// <param name="folder">The folder.</param>
internal sealed class GoodResults(string folder)
{
    /// <summary>The end of the file with the sketches, one below the other in the order of the deeds.</summary>
    public const string SketchesEnding = ".sketches.png";

    /// <summary>Gives the path of a good picture, also when there is none yet.</summary>
    public string GetPicturePath(Stop stop)
    {
        return Path.GetFullPath(Path.Combine(folder, stop.Name + ".png"));
    }

    /// <summary>Reads what was good at a stop, or gives null for a new one.</summary>
    public GoodResult? Find(Stop stop)
    {
        string picturePath = GetPicturePath(stop);
        string deedsPath = GetDeedsPath(stop);

        string sketchesPath = GetSketchesPath(stop);

        if (!File.Exists(picturePath) || !File.Exists(deedsPath) || !File.Exists(sketchesPath))
        {
            return null;
        }

        SavedDeed[] deeds = JsonSerializer.Deserialize(File.ReadAllText(deedsPath), GoodResultsJson.Default.SavedDeedArray) ?? [];
        Image sketches = Image.FromPng(File.ReadAllBytes(sketchesPath), sketchesPath);
        return new GoodResult(
            Image.FromPng(File.ReadAllBytes(picturePath), picturePath),
            [.. deeds.Select((deed, index) => new Deed(
                deed.Action, deed.Control, new StateNotes(deed.State), SmallPicture.TakeFrom(sketches, index, deeds.Length)))]);
    }

    /// <summary>Saves a visit as the good one.</summary>
    public void Accept(Visit visit)
    {
        if (visit.Picture is null)
        {
            throw new ArgumentException("A visit without a picture cannot be good.", nameof(visit));
        }

        string picturePath = GetPicturePath(visit.Stop);
        Directory.CreateDirectory(Path.GetDirectoryName(picturePath)!);
        SmallPicture.MakeComparable(visit.Picture, visit.Stop.Name).SavePng(picturePath);

        SavedDeed[] deeds = [.. visit.Deeds.Select(deed => new SavedDeed(deed.Action, deed.Control, deed.State.Values))];
        File.WriteAllText(GetDeedsPath(visit.Stop), JsonSerializer.Serialize(deeds, Json.SavedDeedArray) + "\n");
        SmallPicture.Stack([.. visit.Deeds.Select(deed => deed.Sketch)]).SavePng(GetSketchesPath(visit.Stop));
    }

    /// <summary>Quotes and letters stay as they are, because people read these files.</summary>
    private static GoodResultsJson Json { get; } = new(new JsonSerializerOptions
    {
        WriteIndented = true,
        NewLine = "\n",
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    private string GetSketchesPath(Stop stop)
    {
        return Path.Combine(folder, stop.Name + SketchesEnding);
    }

    private string GetDeedsPath(Stop stop)
    {
        return Path.Combine(folder, stop.Name + ".json");
    }
}

/// <summary>A <see cref="Deed"/> in a file.</summary>
internal sealed record SavedDeed(string Action, string Control, IReadOnlyDictionary<string, string> State);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SavedDeed[]))]
internal sealed partial class GoodResultsJson : JsonSerializerContext;
