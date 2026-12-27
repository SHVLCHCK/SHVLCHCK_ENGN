// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.Games.CallASpade.Files;

/// <summary>A card that only one guest brings.</summary>
[JsonConverter(typeof(DataEnumConverter<GuestCard>))]
internal enum GuestCard
{
    HoneyCake = CardKind.HoneyCake,
    Bees = CardKind.Bees,
    Hammer = CardKind.Hammer,
    Spectacles = CardKind.Spectacles,
    Claw = CardKind.Claw,
}

/// <summary>The contents of <c>guests.json</c>: who brings which cards into the deck.</summary>
internal sealed record GuestsFile
{
    public const string FileName = "guests.json";

    public static DataFormat<GuestsFile> Format { get; } = new(
        "guests", version: 1, "Who brings which cards into the deck.", CallASpadeJson.Default.GuestsFile);

    [DataValue("The guests in the order of the evening. The first game is played with the cards of the first one.")]
    public required IReadOnlyList<Guest> Guests { get; init; }
}

/// <summary>One guest.</summary>
internal sealed record Guest
{
    [DataValue("The line of the menu that chooses these cards.")]
    public required string MenuText { get; init; }

    [DataValue("The card.")]
    public required GuestCard Card { get; init; }

    [DataValue("How many of them come into the deck.", Minimum = 0, Maximum = 20)]
    public required int Count { get; init; }
}
