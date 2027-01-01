// 270101_code
// 270101_documentation
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Engine;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A smith drives off rats, a toad and an old boar. Everything is drawn with pictures of the library, by <see cref="RatPicture"/>.</summary>
internal sealed class RatGame : Game, IDisposable
{
    public const string Swing = "swing";
    private readonly GameStart start;
    private readonly RatFile file;
    private readonly EnemiesFile kinds;
    private readonly EnemyHomes homes;
    private readonly int stepsPerSecond;
    private Walker walker;
    private RatPicture? picture;

    public RatGame(GameStart start)
    {
        this.start = start;
        stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        file = start.Data.Read(RatFile.FileName, RatFile.Format);
        Moves = MovesFile.Load(start.Data, "moves.json");
        kinds = EnemiesFile.Load(start.Data, "enemies.json", Moves);
        Map = TileMap.LoadFromAbove(start.Data, RatFile.FileName, file.Map);
        homes = new EnemyHomes(file.Homes, Map, stepsPerSecond);
        BeginFight();
    }

    public TileMap Map { get; }

    public MovesFile Moves { get; }

    public Fight Fight { get; private set; }

    public Fighter Smith { get; private set; }

    public EnemyGroup Enemies { get; private set; }

    /// <summary>Counts the fights, so that the picture notices a new one.</summary>
    public int FightNumber { get; private set; }

    [MemberNotNull(nameof(Fight), nameof(Enemies), nameof(walker), nameof(Smith))]
    private void BeginFight()
    {
        Fight = new Fight(stepsPerSecond, Map.IsLineFree);
        Enemies = new EnemyGroup(Fight, kinds, Map, start.Random, stepsPerSecond);
        Vector2 feet = Map.FindTile("smith", RatFile.FileName).BottomCenter;
        walker = new Walker(Map, file.Walk, feet, stepsPerSecond);
        Smith = Fight.Add(
            FightSide.Players, file.Smith, Moves, new Vector2(file.Walk.Box.TilesWide, file.Walk.Box.TilesHigh), feet, "smith");
        homes.FillAll(Enemies);
        FightNumber++;
    }

    protected override void Load(GameDevices devices)
    {
        picture = new RatPicture(start.Data, this, devices.Graphics, stepsPerSecond);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");

        if (way != Vector2.Zero)
        {
            Smith.TurnTo(way);
        }

        if (input.WasPressed(Swing))
        {
            Smith.Wish(Swing);
        }

        if (Smith.IsGone)
        {
            BeginFight();
        }

        // After a hit everybody stands still for a moment, and so does the picture.
        if (!Fight.BeginStep())
        {
            return;
        }

        MoveSmith(way);
        homes.Step(Enemies, Smith.Feet);
        Enemies.Step(Smith);
        Smith.Heal(Enemies.PickedUp.Length);
        Fight.EndStep();
        picture!.Step(input.ScreenSize);
    }

    private void MoveSmith(Vector2 way)
    {
        if (Smith.IsCarried)
        {
            walker.Glide(Smith.Velocity);
        }
        else
        {
            walker.StepWithoutTurning(way, Smith.SpeedShare);
        }

        Smith.MoveTo(walker.Feet);
    }

    protected override void Draw(Frame frame)
    {
        picture!.Draw(frame, Fight.IsFrozen ? 1f : frame.Blend);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("fight", FightNumber);
        state.Add("health", Smith.Health);
        state.Add("enemies", Enemies.All.Length);
        state.AddList("names", Enemies.All.ToArray(), (item, enemy) => item.Add("name", enemy.Name));
    }

    public void Dispose()
    {
        picture?.Dispose();
    }
}
