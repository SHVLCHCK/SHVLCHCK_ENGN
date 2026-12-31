// 261231_code
// 261231_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Carrying;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>bag-look.json</c>: what the game says about things, and their sounds. How the page looks is in <c>bag-page.json</c>.</summary>
internal sealed record BagLookFile
{
    public const string FileName = "bag-look.json";

    /// <summary>The look of the page, which the engine reads.</summary>
    public const string PageFileName = "bag-page.json";

    public static DataFormat<BagLookFile> Format { get; } = new(
        "bag-look", version: 1, "What the game says about things, and their sounds.", GameJson.Default.BagLookFile);

    [DataValue("The texts of the page.")]
    public required BagTexts Texts { get; init; }

    [DataValue(
        "What the game says while playing: took, bagIsFull, ate, noCake, notHungry, noOtherTool, noOtherJar and fightGoesOn. {thing} becomes what it is "
            + "about, {cakes} how many honey cakes are left, and {bag} the key for the bag.")]
    public required IReadOnlyDictionary<string, string> News { get; init; }

    [DataValue("How long one of these texts stays, in seconds.", Minimum = 0.5, Maximum = 20)]
    public required float NewsSeconds { get; init; }

    [DataValue("How high things are that lie on the ground, in tiles.", Minimum = 0.1, Maximum = 5)]
    public required float TilesOnGround { get; init; }

    [DataValue("The sounds.")]
    public required BagSounds Sounds { get; init; }

    /// <summary>Gives the text for a piece of news, with names in braces.</summary>
    public string GetText(CarryingNewsKind kind)
    {
        return News[GetName(kind)];
    }

    /// <summary>Reads the file, and checks that no text is missing.</summary>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake.</exception>
    public static BagLookFile Load(GameData data)
    {
        BagLookFile file = data.Read(FileName, Format);
        string? missing = Enum.GetValues<CarryingNewsKind>()
            .Where(kind => kind != CarryingNewsKind.None)
            .Select(GetName)
            .FirstOrDefault(name => !file.News.ContainsKey(name));
        return missing is null ? file : throw DataMistake.In(FileName, $"'news' needs '{missing}'.");
    }

    private static string GetName<T>(T value)
        where T : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }
}

/// <summary>The texts of the page.</summary>
internal sealed record BagTexts
{
    [DataValue("What the page says when she wants to lay something down where there is no ground for it.")]
    public required string NotHere { get; init; }

    [DataValue("Her hearts and bricks. {hearts}, {most}, {bricks} and {kept} become numbers.")]
    public required string Notes { get; init; }

    [DataValue("Before the changes, when she wears something else in that place. {thing} is that.")]
    public required string InsteadOf { get; init; }

    [DataValue("Before the changes, when she wears nothing in that place.")]
    public required string InsteadOfNothing { get; init; }

    [DataValue("Before the changes, when she wears the thing.")]
    public required string IsWorn { get; init; }

    [DataValue("After putting something on the ground.")]
    public required string PutDown { get; init; }

    [DataValue("When somebody wants to use what can only be kept.")]
    public required string NoUse { get; init; }

    [DataValue("What a honey cake does. {hearts} becomes how many.")]
    public required string Cake { get; init; }

    [DataValue("Above a thing on the ground for which the bag has no room.")]
    public required string NoRoom { get; init; }

    [DataValue("A number of a tool or a jar: the damage of one hit.")]
    public required string Damage { get; init; }

    [DataValue("How often one swing hits.")]
    public required string Hits { get; init; }

    [DataValue("How far it reaches.")]
    public required string Reach { get; init; }

    [DataValue("How wide a swing is.")]
    public required string Width { get; init; }

    [DataValue("How long a swing takes.")]
    public required string Time { get; init; }

    [DataValue("How many things fly out of a jar.")]
    public required string Count { get; init; }

    [DataValue("How long what a jar leaves stays.")]
    public required string Stays { get; init; }
}

/// <summary>The sounds of things.</summary>
internal sealed record BagSounds
{
    [DataValue("Something goes into another square.", FileExtension = ".wav")]
    public required string Move { get; init; }

    [DataValue("Something is not possible, such as when the bag is full.", FileExtension = ".wav")]
    public required string Refuse { get; init; }

    [DataValue("She picks something up.", FileExtension = ".wav")]
    public required string Take { get; init; }

    [DataValue("She eats a honey cake.", FileExtension = ".wav")]
    public required string Eat { get; init; }
}
