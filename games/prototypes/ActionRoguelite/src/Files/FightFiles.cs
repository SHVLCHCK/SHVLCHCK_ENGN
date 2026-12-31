// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Digging;
using Shvlchck.Games.ActionRoguelite.Halls;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.Games.ActionRoguelite.Village;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>fight/fight.json</c>: what the heroine can take, and the rules of a room that only this game has.</summary>
internal sealed record FightFile
{
    public const string FileName = "fight/fight.json";

    public static DataFormat<FightFile> Format { get; } = new(
        "fight", version: 1, "What the heroine can take, and the rules of a room.", GameJson.Default.FightFile);

    [DataValue("Her health, and what happens when she is hit.")]
    public required FighterSettings Heroine { get; init; }

    [DataValue("The holes that she digs.")]
    public required HoleSettings Holes { get; init; }

    [DataValue("Who and what leaves bricks.")]
    public required BrickSettings Bricks { get; init; }

    [DataValue(
        "How often one enemy of a kind can call others, by the names in enemies.json. Then its light goes out, and a fight always ends. Every kind "
            + "whose moves have a 'call' needs a number.")]
    public required IReadOnlyDictionary<string, int> MostCalls { get; init; }

    [DataValue("How much damage a soft wall takes until it breaks. The damage of her tools is in moves.json.", Minimum = 1, Maximum = 1000)]
    public required int SoftWallHealth { get; init; }

    [DataValue("How many seconds after she came in the ways close, when enemies come.", Minimum = 0, Maximum = 60)]
    public required float SecondsUntilWaysClose { get; init; }

    [DataValue("How many seconds after the last enemy is beaten the ways open.", Minimum = 0, Maximum = 60)]
    public required float SecondsUntilWaysOpen { get; init; }

    [DataValue(
        "How near she has to be to open a chest, to pick something up, to listen to a visitor or to climb a rope, in tiles between the middles.",
        Minimum = 0.5,
        Maximum = 10)]
    public required float ReachesTiles { get; init; }
}

/// <summary>How often bricks lie around. A chance is from 0 for never to 1 for always.</summary>
internal sealed record BrickSettings
{
    [DataValue("The chance that an enemy leaves one, by the names in enemies.json.")]
    public required IReadOnlyDictionary<string, float> EnemyChances { get; init; }

    [DataValue("The chance that a tile of a soft wall leaves one when it breaks.", Minimum = 0, Maximum = 1)]
    public required float WallChance { get; init; }

    [DataValue("The chance that one comes out of a hole that she digs.", Minimum = 0, Maximum = 1)]
    public required float DigChance { get; init; }

    [DataValue("How many bricks can come out of her holes in one room, so that nobody has to dig for hours.", Minimum = 0, Maximum = 100)]
    public required int MostFromDigging { get; init; }
}

/// <summary>Everything that the files say about fights, apart from who comes in which room.</summary>
/// <param name="Heroine">How she moves, and her tools.</param>
/// <param name="Fight">What she can take, and the rules of digging.</param>
/// <param name="Moves">All moves.</param>
/// <param name="Enemies">All enemies.</param>
/// <param name="Upgrades">What she can choose after a fight.</param>
/// <param name="Carrying">What she can carry and wear.</param>
internal sealed record FightFiles(
    HeroineFile Heroine, FightFile Fight, MovesFile Moves, EnemiesFile Enemies, UpgradesFile Upgrades, CarryingRules Carrying)
{
    private const string MovesFileName = "fight/moves.json";
    private const string EnemiesFileName = "fight/enemies.json";

    /// <summary>What her upgrades and the things that she wears do beyond the files. <see cref="UpgradeMath"/> fills it.</summary>
    public HeroineExtras Extras { get; init; }

    /// <summary>What the village above the tunnels gives and costs.</summary>
    public required VillageRules Village { get; init; }

    /// <summary>What only the hall of the Landlord has.</summary>
    public required HallFile Hall { get; init; }

    /// <summary>Reads all files, and checks what they say about each other.</summary>
    /// <param name="data">The game's data.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static FightFiles Load(GameData data)
    {
        HeroineFile heroine = data.Read(HeroineFile.FileName, HeroineFile.Format);
        FightFile fight = data.Read(FightFile.FileName, FightFile.Format);
        MovesFile moves = MovesFile.Load(data, MovesFileName);
        EnemiesFile enemies = EnemiesFile.Load(data, EnemiesFileName, moves);
        UpgradesFile upgrades = data.Read(UpgradesFile.FileName, UpgradesFile.Format);
        IEnumerable<string> heroineMoves = [.. heroine.Tools.Select(tool => tool.Swing), .. heroine.Jars.Select(jar => jar.Move), RoomVisit.Roll, RoomVisit.Dig];

        foreach (string move in heroineMoves)
        {
            ThrowIfMissing(moves, move, "the heroine");
        }

        foreach ((string name, EnemySettings enemy) in enemies.Enemies)
        {
            if (enemy.GameBegins?.Contains(RoomVisit.ClimbOut) != true)
            {
                throw DataMistake.In(EnemiesFileName, $"'{name}' needs '{RoomVisit.ClimbOut}' in 'gameBegins', because everybody comes out of the ground.");
            }
        }

        CheckBricksAndCalls(fight, moves, enemies);
        CheckThingsOfUpgrades(moves);
        UpgradesCheck.ThrowIfWrong(upgrades, heroine);
        CarryingRules carrying = CarryingRules.Load(data, heroine, upgrades);

        if (!moves.GetMove(RoomVisit.Dig).Any(part => part is OwnPart { Name: RoomVisit.OpenHole }))
        {
            throw DataMistake.In(MovesFileName, $"The move '{RoomVisit.Dig}' needs a part of the kind 'own' with the name '{RoomVisit.OpenHole}'. The hole is there when it begins.");
        }

        ThrowIfMissing(moves, fight.Holes.Begins, FightFile.FileName);
        HallFile hall = data.Read(HallFile.FileName, HallFile.Format);
        ThrowIfMissing(moves, hall.Bell.Begins, HallFile.FileName);
        LandlordFight.ThrowIfWrong(hall, enemies, moves, EnemiesFileName, MovesFileName);
        FightFiles files = new(heroine, fight, moves, enemies, upgrades, carrying) { Village = VillageRules.Load(data, carrying), Hall = hall };
        return UpgradeMath.Apply(files, new Dictionary<string, int>());
    }

    private static void CheckBricksAndCalls(FightFile fight, MovesFile moves, EnemiesFile enemies)
    {
        if (enemies.Things?.ContainsKey(RoomVisit.Brick) != true)
        {
            throw DataMistake.In(EnemiesFileName, $"'things' needs '{RoomVisit.Brick}'.");
        }

        if (fight.Bricks.EnemyChances.Keys.Concat(fight.MostCalls.Keys).FirstOrDefault(name => !enemies.Enemies.ContainsKey(name)) is string unknown)
        {
            throw DataMistake.In(FightFile.FileName, $"There is no enemy '{unknown}'. There are: {string.Join(", ", enemies.Enemies.Keys)}.");
        }

        foreach ((string name, EnemySettings enemy) in enemies.Enemies)
        {
            bool canCall = enemy.Attacks?.Any(attack => moves.GetMove(attack.Move).Any(part => part is CallPart)) == true;

            if (canCall && !fight.MostCalls.ContainsKey(name))
            {
                throw DataMistake.In(FightFile.FileName, $"'mostCalls' needs a number for '{name}', because it calls others. Without it, a fight might never end.");
            }

            if (canCall && enemy.GameBegins?.Contains(RoomVisit.LanternOut) != true)
            {
                throw DataMistake.In(EnemiesFileName, $"'{name}' needs '{RoomVisit.LanternOut}' in 'gameBegins', because its light goes out after its last call.");
            }
        }
    }

    private static void CheckThingsOfUpgrades(MovesFile moves)
    {
        string[] shots = [UpgradeMath.Bee, UpgradeMath.Spark];
        string[] clouds = [UpgradeMath.Honey, UpgradeMath.HotEarth, UpgradeMath.ShakenGround, UpgradeMath.Prickles, UpgradeMath.Burst];

        if (shots.FirstOrDefault(shot => moves.Shots?.ContainsKey(shot) != true) is string missingShot)
        {
            throw DataMistake.In(MovesFileName, $"'shots' needs '{missingShot}', because upgrades use it.");
        }

        if (clouds.FirstOrDefault(cloud => moves.Clouds?.ContainsKey(cloud) != true) is string missingCloud)
        {
            throw DataMistake.In(MovesFileName, $"'clouds' needs '{missingCloud}', because upgrades use it.");
        }
    }

    private static void ThrowIfMissing(MovesFile moves, string move, string user)
    {
        if (!moves.Moves.ContainsKey(move))
        {
            throw DataMistake.In(MovesFileName, $"There is no move '{move}', but {user} needs it. There are: {string.Join(", ", moves.Moves.Keys)}.");
        }
    }
}
