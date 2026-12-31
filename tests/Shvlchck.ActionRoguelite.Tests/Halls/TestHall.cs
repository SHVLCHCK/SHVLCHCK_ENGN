// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;

namespace Shvlchck.ActionRoguelite.Tests.Halls;

/// <summary>Visits of the Landlord's hall with its real data, without a picture.</summary>
internal static class TestHall
{
    public const string RoomName = "landlords-hall";

    /// <summary>Begins the fight with everything that a new game gives her.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="health">How many hearts she has left, or null for all.</param>
    /// <param name="change">Changes the files, or null.</param>
    /// <param name="isMirrored">Whether left and right change sides.</param>
    public static RoomVisit Begin(int seed = 1, int? health = null, Func<FightFiles, FightFiles>? change = null, bool isMirrored = false)
    {
        using GameData data = TestRoom.OpenGame();
        FightFiles files = FightFiles.Load(data);
        files = change?.Invoke(files) ?? files;
        Room room = Room.Load(data, RoomName, data.Read(RoomLookFile.FileName, RoomLookFile.Format));
        return new RoomVisit(
            isMirrored ? room.Mirror() : room, waves: null, files, new RandomNumbers(seed), TestRoom.StepsPerSecond,
            new VisitBeginning(Ways: 0, health, new Belongings(files.Carrying)));
    }

    /// <summary>Changes what the files say about him.</summary>
    public static FightFiles ChangeLandlord(FightFiles files, Func<EnemySettings, EnemySettings> change)
    {
        Dictionary<string, EnemySettings> enemies = new(files.Enemies.Enemies);
        enemies[LandlordFight.LandlordName] = change(enemies[LandlordFight.LandlordName]);
        return files with { Enemies = files.Enemies with { Enemies = enemies } };
    }

    /// <summary>Gives her so many hearts that nothing in a test can beat her.</summary>
    public static FightFiles WithManyHearts(FightFiles files)
    {
        return files with { Fight = files.Fight with { Heroine = files.Fight.Heroine with { Health = 100000 } } };
    }
}
