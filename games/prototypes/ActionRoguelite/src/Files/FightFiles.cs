// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;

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

/// <summary>Everything that the files say about fights, apart from who comes in which room.</summary>
/// <param name="Heroine">How she moves, and her tools.</param>
/// <param name="Fight">What she can take, and the rules of digging.</param>
/// <param name="Moves">All moves.</param>
/// <param name="Enemies">All enemies.</param>
internal sealed record FightFiles(HeroineFile Heroine, FightFile Fight, MovesFile Moves, EnemiesFile Enemies)
{
    private const string MovesFileName = "fight/moves.json";
    private const string EnemiesFileName = "fight/enemies.json";

    /// <summary>Reads all files, and checks what they say about each other.</summary>
    /// <param name="data">The game's data.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static FightFiles Load(GameData data)
    {
        HeroineFile heroine = data.Read(HeroineFile.FileName, HeroineFile.Format);
        FightFile fight = data.Read(FightFile.FileName, FightFile.Format);
        MovesFile moves = MovesFile.Load(data, MovesFileName);
        EnemiesFile enemies = EnemiesFile.Load(data, EnemiesFileName, moves);

        foreach (string move in heroine.Tools.Select(tool => tool.Swing).Append(RoomVisit.Roll).Append(RoomVisit.Dig))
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

        if (!moves.GetMove(RoomVisit.Dig).Any(part => part is OwnPart { Name: RoomVisit.OpenHole }))
        {
            throw DataMistake.In(MovesFileName, $"The move '{RoomVisit.Dig}' needs a part of the kind 'own' with the name '{RoomVisit.OpenHole}'. The hole is there when it begins.");
        }

        ThrowIfMissing(moves, fight.Holes.Begins, FightFile.FileName);
        return new FightFiles(heroine, fight, moves, enemies);
    }

    private static void ThrowIfMissing(MovesFile moves, string move, string user)
    {
        if (!moves.Moves.ContainsKey(move))
        {
            throw DataMistake.In(MovesFileName, $"There is no move '{move}', but {user} needs it. There are: {string.Join(", ", moves.Moves.Keys)}.");
        }
    }
}
