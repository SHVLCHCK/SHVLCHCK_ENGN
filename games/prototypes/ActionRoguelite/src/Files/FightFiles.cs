// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Digging;

namespace Shvlchck.Games.ActionRoguelite.Files;

/// <summary>The contents of <c>fight/fight.json</c>: what the heroine can take, and the rules that only this game has.</summary>
internal sealed record FightFile
{
    public const string FileName = "fight/fight.json";

    public static DataFormat<FightFile> Format { get; } = new(
        "fight", version: 1, "What the heroine can take, and the rules of digging.", GameJson.Default.FightFile);

    [DataValue("Her health, and what happens when she is hit.")]
    public required FighterSettings Heroine { get; init; }

    [DataValue("The holes that she digs.")]
    public required HoleSettings Holes { get; init; }

    [DataValue("How much damage a soft wall takes until it breaks. The damage of her tools is in moves.json.", Minimum = 1, Maximum = 1000)]
    public required int SoftWallHealth { get; init; }

    [DataValue("How many seconds after the last enemy the player can begin again.", Minimum = 0, Maximum = 60)]
    public required float SecondsAfterWin { get; init; }
}

/// <summary>Everything that the files say about a fight in a room.</summary>
/// <param name="Heroine">How she moves, and her tools.</param>
/// <param name="Fight">What she can take, and the rules of digging.</param>
/// <param name="Moves">All moves.</param>
/// <param name="Enemies">All enemies.</param>
/// <param name="Waves">Who comes, and when.</param>
internal sealed record FightFiles(HeroineFile Heroine, FightFile Fight, MovesFile Moves, EnemiesFile Enemies, WavesFile Waves)
{
    private const string MovesFileName = "fight/moves.json";
    private const string EnemiesFileName = "fight/enemies.json";
    private const string WavesFileName = "fight/waves.json";

    /// <summary>Reads all files, and checks what they say about each other.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="room">The room, whose marks the waves can use.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static FightFiles Load(GameData data, Room room)
    {
        HeroineFile heroine = data.Read(HeroineFile.FileName, HeroineFile.Format);
        FightFile fight = data.Read(FightFile.FileName, FightFile.Format);
        MovesFile moves = MovesFile.Load(data, MovesFileName);
        EnemiesFile enemies = EnemiesFile.Load(data, EnemiesFileName, moves);
        WavesFile waves = WavesFile.Load(data, WavesFileName, enemies, room.CreateMap());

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
        return new FightFiles(heroine, fight, moves, enemies, waves);
    }

    private static void ThrowIfMissing(MovesFile moves, string move, string user)
    {
        if (!moves.Moves.ContainsKey(move))
        {
            throw DataMistake.In(MovesFileName, $"There is no move '{move}', but {user} needs it. There are: {string.Join(", ", moves.Moves.Keys)}.");
        }
    }
}
