// 270101_code
// 261231_documentation
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.TheCrowd;

/// <summary>Very many blocks come after the player at once, and the lower line says how long the computer needs for them.</summary>
internal sealed class CrowdSpace : ISpace
{
    private static readonly string[] Attacks = ["sword", "fireball", "lightning"];

    private readonly SpaceTools tools;
    private readonly CrowdFile file;
    private readonly MovesFile moves;
    private readonly EnemiesFile kinds;
    private readonly TileMap map;
    private readonly EnemyCrowd crowd;
    private readonly LevelCamera camera;
    private readonly FightPainter painter;
    private readonly FightSounds sounds;
    private Walker walker;
    private int chosenSize;

    public CrowdSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(CrowdFile.FileName, CrowdFile.Format);
        moves = MovesFile.Load(tools.Data, CrowdFile.MovesFileName);
        kinds = EnemiesFile.Load(tools.Data, CrowdFile.EnemiesFileName, moves);
        map = TileMap.LoadFromAbove(tools.Data, CrowdFile.FileName, file.Map);
        crowd = new EnemyCrowd(file.Crowd, map, tools.Random, tools.StepsPerSecond);

        if (file.Crowd.Sizes.Count == 0 || !crowd.CanArrive)
        {
            throw DataMistake.In(CrowdFile.FileName, "'crowd' needs a size, and the map needs a tile where new blocks come.");
        }

        BeginFight();
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        painter = new FightPainter(tools.Blocks, file.ShotLineTiles, tools.ShowsBoxes);
        sounds = new FightSounds(tools.Data, file.Sounds, tools.Mixer);
        RulesClock = new FrameClock(tools.StepsPerSecond);
        PictureClock = new FrameClock(tools.StepsPerSecond);
    }

    public Fight Fight { get; private set; }

    public Fighter Player { get; private set; }

    public EnemyGroup Enemies { get; private set; }

    public FrameClock RulesClock { get; }

    public FrameClock PictureClock { get; }

    public int WantedCount => file.Crowd.Sizes[chosenSize];

    public int Count => crowd.Count(Enemies);

    public int BeatenCount { get; private set; }

    public string TopText => file.TopText.Fill(("count", Count), ("beaten", BeatenCount));

    /// <summary>The times are here and not in the state of the game, because they are never the same twice.</summary>
    public string HelpText => file.HelpText.Fill(("rules", Describe(RulesClock)), ("picture", Describe(PictureClock)));

    public void Step(InputState input)
    {
        RulesClock.Begin();

        if (input.WasPressed("change"))
        {
            chosenSize = (chosenSize + 1) % file.Crowd.Sizes.Count;
            BeginFight();
        }

        StepFight(input);
        RulesClock.End();
    }

    public void Draw(Frame frame, float blend)
    {
        PictureClock.Begin();
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        painter.Draw(frame, map, Fight, Player, Enemies, Fight.IsFrozen ? 1f : blend);
        PictureClock.End();
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("health", Player.Health);
        state.Add("wantedCount", WantedCount);
        state.Add("count", Count);
        state.Add("beaten", BeatenCount);
    }

    private static string Describe(FrameClock clock)
    {
        return clock.Milliseconds is double milliseconds ? milliseconds.ToString("0.0", CultureInfo.InvariantCulture) : "-";
    }

    private void StepFight(InputState input)
    {
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");
        Listen(input, way);

        // A new fight has to come before its first step begins.
        if (Player.IsGone)
        {
            BeginFight();
        }

        if (!Fight.BeginStep())
        {
            return;
        }

        MovePlayer(way);
        crowd.Step(Fight, Enemies, Player.Feet, WantedCount);
        Enemies.Step(Player);
        Fight.EndStep();
        camera.Follow(Player.Feet, input.ScreenSize);
        sounds.Play(Fight, Player);

        foreach (FightEvent happened in Fight.Events)
        {
            BeatenCount += happened.Kind == FightEventKind.Beaten && happened.Fighter != Player ? 1 : 0;
        }
    }

    [MemberNotNull(nameof(Fight), nameof(Enemies), nameof(Player), nameof(walker))]
    private void BeginFight()
    {
        Fight = new Fight(tools.StepsPerSecond, map.IsLineFree);
        Enemies = new EnemyGroup(Fight, kinds, map, tools.Random, tools.StepsPerSecond);
        Vector2 feet = map.FindTile("player", CrowdFile.FileName).BottomCenter;
        walker = new Walker(map, file.Player, feet, tools.StepsPerSecond);
        Player = Fight.Add(
            FightSide.Players, file.Fighter, moves, new Vector2(file.Player.Box.TilesWide, file.Player.Box.TilesHigh), feet, "player");
        crowd.FillAtOnce(Enemies, feet, WantedCount);
        BeatenCount = 0;
    }

    private void Listen(InputState input, Vector2 way)
    {
        if (way != Vector2.Zero)
        {
            Player.TurnTo(way);
        }

        foreach (string attack in Attacks)
        {
            if (input.WasPressed(attack))
            {
                Player.Wish(attack);
            }
        }
    }

    private void MovePlayer(Vector2 way)
    {
        if (Player.IsCarried)
        {
            walker.Glide(Player.Velocity);
        }
        else
        {
            walker.StepWithoutTurning(way, Player.SpeedShare);
        }

        Player.MoveTo(walker.Feet);
    }
}
