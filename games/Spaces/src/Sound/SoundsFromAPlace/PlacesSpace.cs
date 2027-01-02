// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Hearing.SoundsFromAPlace;

/// <summary>The player walks between a fire in a hall, a river and a bee, and hears where they are.</summary>
internal sealed class PlacesSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly PlacesFile file;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly TileMark door;
    private readonly TileMark fire;
    private readonly TileMark[] river;
    private readonly TileMark[] hall;
    private readonly Vector2 beeHome;
    private readonly Sound doorSound;
    private float seconds;

    public PlacesSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(PlacesFile.FileName, PlacesFile.Format);
        map = TileMap.LoadFromAbove(tools.Data, PlacesFile.FileName, file.Map);
        Player = new Walker(map, file.Player, map.FindTile("player", PlacesFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);
        door = FindTiles("door")[0];
        fire = FindTiles("fire")[0];
        river = FindTiles("river");
        hall = FindTiles("hall");
        beeHome = FindTiles("bee")[0].Center;
        doorSound = Sound.Load(tools.Data, file.DoorSound);
        Sounds = new PlaceSounds(tools, file, door.Center, fire.Center);
        FollowSounds();
    }

    public Walker Player { get; }

    public PlaceSounds Sounds { get; }

    public Vector2 Bee => beeHome + Sounds.FindBee(seconds);

    /// <summary>The hall is where its floor is. The door belongs to the yard.</summary>
    public bool IsInHall => map.FindMark(Player.Feet) is "hall" or "fire";

    public string TopText => file.TopText.Fill(
        ("place", IsInHall ? file.HallText : file.YardText),
        ("door", Sounds.IsDoorOpen ? file.OpenText : file.ClosedText),
        ("rain", Sounds.IsRaining ? file.RainText : file.DryText));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        seconds += 1f / tools.StepsPerSecond;
        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);

        // Nobody closes the door while standing in it.
        if (input.WasPressed("use") && Vector2.Distance(Player.Feet, door.Center) > 1f)
        {
            Sounds.IsDoorOpen = !Sounds.IsDoorOpen;
            map.SetShape(door.Column, door.Row, Sounds.IsDoorOpen ? TileShape.Empty : TileShape.Solid);
            tools.Mixer.PlayEffect(doorSound);
        }

        Sounds.IsRaining ^= input.WasPressed("change");
        FollowSounds();
    }

    public void Rest()
    {
        Sounds.BeQuiet();
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        blocks.DrawMap(frame, map);
        DrawFloor(frame, hall, file.HallColor);
        DrawFloor(frame, [fire], file.HallColor);
        DrawFloor(frame, river, file.RiverColor);

        if (!Sounds.IsDoorOpen)
        {
            blocks.DrawThing(frame, door, blocks.Look.Door);
        }

        blocks.DrawThing(frame, fire, blocks.Look.Fire, 0.6f);
        DrawWaves(frame, fire.Center, blocks.Look.Fire);
        DrawWaves(frame, FindNearestOfRiver(), file.RiverColor);
        blocks.DrawBlock(frame, Bee - new Vector2(0f, 0.15f), new Vector2(0.3f), blocks.Look.Thing, Vector2.Zero);
        DrawWaves(frame, Bee, blocks.Look.Thing);

        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isInHall", IsInHall);
        state.Add("isDoorOpen", Sounds.IsDoorOpen);
        state.Add("isRaining", Sounds.IsRaining);
        state.Add("bee", Bee);
    }

    public void Dispose()
    {
        Sounds.Dispose();
    }

    private void FollowSounds()
    {
        Sounds.Step(Player.Feet, Vector2.Distance(Player.PreviousFeet, Player.Feet), IsInHall, FindNearestOfRiver(), Bee);
    }

    private Vector2 FindNearestOfRiver()
    {
        return river.MinBy(tile => Vector2.DistanceSquared(tile.Center, Player.Feet))!.Center;
    }

    private void DrawFloor(Frame frame, IEnumerable<TileMark> tiles, Color color)
    {
        foreach (TileMark tile in tiles)
        {
            tools.Blocks.DrawGround(frame, tile.Center - new Vector2(0.5f), Vector2.One, color);
        }
    }

    /// <summary>Rings that grow show players who hear nothing where a sound is.</summary>
    private void DrawWaves(Frame frame, Vector2 middle, Color color)
    {
        const float LargestTiles = 1.6f;

        for (int ring = 0; ring < 2; ring++)
        {
            float share = ((seconds * 0.6f) + (ring * 0.5f)) % 1f;
            tools.Blocks.DrawRing(frame, middle, 0.4f + (share * LargestTiles), color with { Alpha = color.Alpha * (1f - share) });
        }
    }

    private TileMark[] FindTiles(string mark)
    {
        TileMark[] tiles = [.. map.FindMarks(mark)];
        return tiles.Length > 0 ? tiles : throw DataMistake.In(PlacesFile.FileName, $"The map has no tile with the mark '{mark}'.");
    }
}
