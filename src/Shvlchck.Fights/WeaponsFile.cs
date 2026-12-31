// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Shvlchck.Core;

namespace Shvlchck.Fights;

/// <summary>Weapons that fire by themselves, while the one who has them walks and does something else.</summary>
/// <remarks>
/// It comes from a file in the game's data, such as <c>weapons.json</c>. The format is <c>schemas/weapons.schema.json</c>. What a weapon does
/// is a move of <c>moves.json</c>. <see cref="Fight.AddWeapon"/> gives one of them to somebody.
/// </remarks>
public sealed record WeaponsFile
{
    private const string WeaponsPath = "weapons";

    /// <summary>Gets the weapons by their names.</summary>
    [DataValue(
        "The weapons, by names of your own, such as 'whip'. A name has only lowercase letters, digits and hyphens. Whoever has several fires "
            + "all of them, each after its own time.")]
    public required IReadOnlyDictionary<string, WeaponSettings> Weapons { get; init; }

    /// <summary>Gets the moves of the weapons. <see cref="Load"/> sets it.</summary>
    [JsonIgnore]
    public MovesFile? Moves { get; init; }

    internal static DataFormat<WeaponsFile> Format { get; } = new(
        "weapons", version: 1, "Weapons that fire by themselves.", FightsJson.Default.WeaponsFile);

    /// <summary>Reads the file, and finds moves that are not there or that no weapon can do.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>weapons.json</c>.</param>
    /// <param name="moves">The moves that the weapons run.</param>
    /// <returns>The weapons.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file is missing or has a mistake. The message lists the mistakes with their lines and columns, and says how to
    /// correct them.
    /// </exception>
    public static WeaponsFile Load(GameData data, string fileName, MovesFile moves)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(moves);
        return data.ReadChecked(() =>
        {
            WeaponsFile file = data.Read(fileName, Format) with { Moves = moves };
            string[] mistakes = [.. FindMistakes(file, moves, data.ReadBytes(fileName)).Select(mistake => $"{fileName}, {mistake}")];

            return mistakes.Length == 0 ? file : throw new ShvlchckException(FightErrorCodes.WrongWeapons, string.Join(Environment.NewLine, mistakes));
        });
    }

    /// <summary>Gives what the file says about a weapon.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such weapon. The message lists those that there are.</exception>
    public WeaponSettings GetWeapon(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Weapons.TryGetValue(name, out WeaponSettings? settings)
            ? settings
            : throw new ArgumentException($"There is no weapon '{name}'. The weapons are {MovesFile.ListNames(Weapons.Keys)}.", nameof(name));
    }

    /// <summary>Says why no weapon can run a move, or gives null when one can.</summary>
    internal static string? FindObstacle(IReadOnlyList<MovePart> parts)
    {
        string? kind = parts.FirstOrDefault(part => part is BodyPart or CallPart or OwnPart) switch
        {
            DashPart => "dash",
            JumpPart => "jump",
            CallPart => "call",
            OwnPart => "own",
            _ => null,
        };

        return kind is null
            ? null
            : $"has the part '{kind}', which only a fighter can do. A weapon can have 'windUp', 'warn', 'strike', 'shoot', 'leave' and 'rest'";
    }

    private static IEnumerable<string> FindMistakes(WeaponsFile file, MovesFile moves, byte[] contents)
    {
        foreach ((string name, WeaponSettings weapon) in file.Weapons)
        {
            if (!Regex.IsMatch(name, MovesFile.NamePattern))
            {
                yield return $"{JsonPlaceFinder.FindName(contents, WeaponsPath, name)}: A weapon cannot have the name '{name}'. It must be "
                    + $"{MovesFile.NamePatternMeaning}.";
            }
            else if (!moves.Moves.TryGetValue(weapon.Move, out IReadOnlyList<MovePart>? parts))
            {
                yield return $"{FindMove(name)}: There is no move '{weapon.Move}'. The moves are {MovesFile.ListNames(moves.Moves.Keys)}.";
            }
            else if (FindObstacle(parts) is string obstacle)
            {
                yield return $"{FindMove(name)}: The move '{weapon.Move}' {obstacle}.";
            }
        }

        FilePlace FindMove(string name)
        {
            return JsonPlaceFinder.FindValue(contents, $"{WeaponsPath}.{name}.move");
        }
    }
}

/// <summary>One weapon, for data files.</summary>
public sealed record WeaponSettings
{
    /// <summary>Gets the name of the move that it runs.</summary>
    [DataValue(
        "The move that it runs, which is one of those in the file with the moves, such as moves.json. It can have every part except 'dash', "
            + "'jump', 'call' and 'own'.")]
    public required string Move { get; init; }

    /// <summary>Gets how long it takes from one beginning to the next.</summary>
    [DataValue(
        "How long it takes from the beginning of one attack to the beginning of the next, in seconds. A move that takes longer ends first.",
        Minimum = 0,
        Maximum = 3600)]
    public required float SecondsBetweenAttacks { get; init; }

    /// <summary>Gets where it aims.</summary>
    [DataValue(
        "Where it aims: 'nearest' is the nearest one of another side, and the weapon waits while there is none. 'ahead' is where the "
            + "fighter aims. 'nowhere' is for a weapon that reaches equally far on all sides.")]
    public required WeaponAim Aims { get; init; }
}

/// <summary>Where a weapon aims that fires by itself.</summary>
[JsonConverter(typeof(DataEnumConverter<WeaponAim>))]
public enum WeaponAim
{
    /// <summary>At the nearest one of another side. Without anybody, the weapon waits.</summary>
    Nearest,

    /// <summary>Where the fighter aims who has it.</summary>
    Ahead,

    /// <summary>In no direction, because it reaches equally far on all sides.</summary>
    Nowhere,
}
