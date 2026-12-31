// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

public sealed class EnemyFigureTests
{
    /// <summary>A room has up to eighty of them, so nothing may be made in a step. The clod runs, warns, hits and rests meanwhile.</summary>
    [Fact]
    public void AFigureMakesNoGarbage()
    {
        using GameData data = TestRoom.OpenGame();
        FightFiles files = FightFiles.Load(data, TestRoom.Load(data));
        FigureEntry entry = data.Read(FightLookFile.FileName, FightLookFile.Format).Enemies["clod"];
        FigureModel model = new(
            data.Read(entry.Figure, FigureFile.Format), data.Read(entry.Movements, MovementsFile.Format), entry.Figure, entry.Movements, sheet: null);
        RoomVisit visit = TestRoom.BeginAlone(change: given => given with
        {
            Fight = given.Fight with { Heroine = given.Fight.Heroine with { Health = 100_000 } },
        });
        Enemy clod = visit.Enemies.Add("clod", TestRoom.OpenPlace);
        EnemyFigure figure = new(model, entry, files.Moves);
        figure.Begin(clod.Fighter, Color.White);
        HashSet<string?> moves = [];

        Action play = () =>
        {
            for (int step = 0; step < 300; step++)
            {
                visit.Step(default);
                moves.Add(clod.Fighter.Move);
                figure.Step(clod, Color.White, files.Fight.Holes.Begins, 1f / TestRoom.StepsPerSecond);
            }
        };

        GarbageCheck.AssertMakesNone(play);
        Assert.Contains("headbutt", moves);
        Assert.Contains(null, moves);
    }
}
