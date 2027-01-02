// 270102_code
// 270102_documentation
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews;

/// <summary>The groups and grades of cards with their colors, from the file with the faces of the cards.</summary>
/// <remarks>It reads only these from the file, because the library that draws cards is not there for the check command.</remarks>
internal sealed class CardGroupColors
{
    private const string FacesFormat = "card-faces";
    private readonly JsonObject? shared;
    private readonly Dictionary<string, JsonObject?> groups;

    private CardGroupColors(JsonObject file)
    {
        shared = file["colors"] as JsonObject;
        groups = ListNames(file, "groups").ToDictionary(name => name, name => file["groups"]![name]!["colors"] as JsonObject);
        Grades = [.. ListNames(file, "grades")];
    }

    public IReadOnlyCollection<string> Groups => groups.Keys;

    public IReadOnlyList<string> Grades { get; }

    public static CardGroupColors Read(GameData data, string fileName)
    {
        JsonObject file;

        try
        {
            file = EffectText.Parse(data.ReadBytes(fileName));
        }
        catch (JsonException exception)
        {
            throw new ShvlchckException(CardMatchViewErrorCodes.WrongEffects, $"{fileName} is not a JSON file: {exception.Message}", exception);
        }

        return file["groups"] is JsonObject
            ? new CardGroupColors(file)
            : throw new ShvlchckException(CardMatchViewErrorCodes.WrongEffects, $"{fileName} has no groups. It must be a file of the format '{FacesFormat}'.");
    }

    /// <summary>Gives a color of a group, or the one that all cards share. It is null when there is neither.</summary>
    public Color? Find(string group, string name)
    {
        JsonNode? found = groups[group]?[name] ?? shared?[name];
        return found?.Deserialize(EffectsJson.Default.Color);
    }

    private static IEnumerable<string> ListNames(JsonObject file, string name)
    {
        return (file[name] as JsonObject)?.Select(entry => entry.Key) ?? [];
    }
}
