// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Music;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Hearing.Music;

/// <summary>The music gets more exciting when a red block follows the player, and calm at home. This class only says what is true.</summary>
internal sealed class MusicSpace : ISpace, IDisposable
{
    private const string Home = "home";
    private const string Found = "found";

    private readonly SpaceTools tools;
    private readonly MusicSpaceFile file;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly (Follower Settings, Walker Walker, WayFinder Way, Vector2 Begins)[] followers;
    private readonly TileMark[] blocks;
    private readonly float[] secondsUntilBack;
    private readonly Sound takeSound;

    public MusicSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(MusicSpaceFile.FileName, MusicSpaceFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, MusicSpaceFile.FileName, file.Map);
        Player = new Walker(map, file.Player, FindFeet("player"), tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        followers = [.. file.Followers.Select(settings => (
            settings,
            new Walker(map, settings.Walk, FindFeet(settings.Mark), tools.StepsPerSecond),
            new WayFinder(map, settings.Walk.Box),
            FindFeet(settings.Mark)))];
        blocks = [.. map.FindMarks("block")];
        secondsUntilBack = new float[blocks.Length];
        takeSound = Sound.Load(tools.Data, file.TakeSound);

        // A name that the file of the music does not have is found right here.
        GameMusicNames names = new() { Moods = [Home, .. file.Followers.Select(follower => follower.Mood)], Tunes = [Found] };
        Music = GameMusic.Load(tools.Data, MusicSpaceFile.MusicFileName, tools.Mixer, tools.StepsPerSecond, names);
    }

    public Walker Player { get; }

    public GameMusic Music { get; }

    public string TopText => file.TopText.Fill(("mood", file.MoodNames.GetValueOrDefault(Music.Mood, Music.Mood)));

    public string HelpText => file.HelpText;

    public bool HasOwnMusic => true;

    /// <summary>At home, nobody follows the player.</summary>
    public bool IsAtHome => map.FindMark(Player.Feet) == Home;

    public void Step(InputState input)
    {
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);
        Music.SetMood(Home, IsAtHome);

        foreach ((Follower settings, Walker walker, WayFinder way, Vector2 begins) in followers)
        {
            bool isFollowing = !IsAtHome && Vector2.Distance(walker.Feet, Player.Feet) <= settings.NoticesWithinTiles;
            Music.SetMood(settings.Mood, isFollowing);
            Walk(walker, way, isFollowing ? Player.Feet : begins);
        }

        TakeBlocks();
        Music.Step();
    }

    /// <summary>The music goes on quietly behind a menu, and no mood changes.</summary>
    public void Rest()
    {
        Music.Step(screen: MusicScreen.Pause, isGoingOn: false);
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter painter = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        painter.DrawMap(frame, map);

        foreach (TileMark tile in map.FindMarks(Home))
        {
            painter.DrawGround(frame, tile.BottomCenter - new Vector2(0.5f, 0f), Vector2.One, painter.Look.Friend with { Alpha = 0.35f });
        }

        for (int index = 0; index < blocks.Length; index++)
        {
            if (secondsUntilBack[index] <= 0f)
            {
                painter.DrawThing(frame, blocks[index], painter.Look.Thing, 0.5f);
            }
        }

        foreach ((Follower settings, Walker walker, _, _) in followers)
        {
            bool isAwake = Vector2.Distance(walker.Feet, Player.Feet) <= settings.NoticesWithinTiles && !IsAtHome;
            DrawWalker(frame, walker, settings.Walk.Box, isAwake ? painter.Look.Enemy : painter.Look.CalmEnemy, blend);
        }

        DrawWalker(frame, Player, file.Player.Box, painter.Look.Player, blend);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isAtHome", IsAtHome);
        Music.ReportState(state.AddGroup("music"));
    }

    public void Dispose()
    {
        tools.Mixer.StopMusic();
    }

    /// <summary>A red block stops right before the player, and harms nobody. Without a way it stays where it is.</summary>
    private static void Walk(Walker walker, WayFinder way, Vector2 goal)
    {
        const float NearEnough = 1.2f;
        way.SetGoal(goal + new Vector2(0f, 0.3f));

        if (Vector2.Distance(walker.Feet, goal) > NearEnough && way.FindNextFeet(walker.Feet) is Vector2 next)
        {
            walker.StepTo(next);
        }
        else
        {
            walker.Step(Vector2.Zero);
        }
    }

    private void TakeBlocks()
    {
        for (int index = 0; index < blocks.Length; index++)
        {
            secondsUntilBack[index] -= 1f / tools.StepsPerSecond;

            if (secondsUntilBack[index] > 0f || Vector2.Distance(blocks[index].BottomCenter, Player.Feet) > 0.8f)
            {
                continue;
            }

            secondsUntilBack[index] = file.SecondsUntilBack;

            // A player who turned the music off hears a sound in place of the tune.
            if (!Music.Play(Found))
            {
                tools.Mixer.PlayEffect(takeSound);
            }
        }
    }

    private void DrawWalker(Frame frame, Walker walker, BoxSize box, Color color, float blend)
    {
        Vector2 feet = Vector2.Lerp(walker.PreviousFeet, walker.Feet, blend);
        tools.Blocks.DrawBlock(frame, feet, new Vector2(box.TilesWide, box.TilesHigh), color, walker.Facing.GetDirection());
    }

    private Vector2 FindFeet(string mark)
    {
        return map.FindTile(mark, MusicSpaceFile.FileName).BottomCenter;
    }
}
