// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Cards.CardsWithPowers;

/// <summary>The contents of <c>placeholder_cards-with-powers.json</c>. The rules, the cards and the table have files of their own.</summary>
internal sealed record CardsWithPowersFile
{
    public const string FileName = "cards/cards-with-powers/placeholder_cards-with-powers.json";

    public static DataFormat<CardsWithPowersFile> Format { get; } = new(
        "cards-with-powers", version: 1, "Who plays with which deck, and what the place itself says.", CardsWithPowersJson.Default.CardsWithPowersFile);

    [DataValue("The name of the deck with which both sides play, from the file with the decks.")]
    public required string Deck { get; init; }

    [DataValue("The name of the player, as the table shows it.")]
    public required string OwnName { get; init; }

    [DataValue("The name of the other side, as the table shows it.")]
    public required string OtherName { get; init; }

    [DataValue("The group from the file with the faces for the backs of cards, and for cards without a group.")]
    public required string UsualGroup { get; init; }

    [DataValue("What a card says about its kind, by the names of the kinds.")]
    public required IReadOnlyDictionary<string, string> Kinds { get; init; }

    [DataValue("The line at the bottom. Names of actions in braces, such as {use}, become keys.")]
    public required string HelpText { get; init; }

    [DataValue("The sound when the keys go to something else.", FileExtension = ".wav")]
    public required string MoveSound { get; init; }

    [DataValue("The sound when something is chosen or taken back.", FileExtension = ".wav")]
    public required string ChooseSound { get; init; }

    [DataValue("The sound when something is not possible.", FileExtension = ".wav")]
    public required string RefusedSound { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(CardsWithPowersFile))]
internal sealed partial class CardsWithPowersJson : JsonSerializerContext;
