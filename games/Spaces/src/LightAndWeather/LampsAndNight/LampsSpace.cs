// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;

/// <summary>
/// A street at night. The same lamps light it in 3D and on a flat map, where the engine does it in another way: in 3D they light the sides of
/// things, and on a flat map they make a part of the picture brighter.
/// </summary>
internal sealed class LampsSpace : ISpace, IDisposable
{
    /// <summary>How often a flame changes in a second. The engine allows at most five.</summary>
    private const float FlickersPerSecond = 3f;

    private readonly SpaceTools tools;
    private readonly LampsFile file;
    private readonly BlockWorld world;
    private readonly LevelCamera flatCamera;
    private readonly (TileMark Tile, LampSettings Lamp)[] lamps;
    private readonly Light moon;
    private readonly WorldEffects flatNight;
    private readonly Sound switchSound;
    private double seconds;

    public LampsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(LampsFile.FileName, LampsFile.Format);
        world = new BlockWorld(tools.Placeholders, file.World, file.Map, LampsFile.FileName, LampsFile.ModelsFileName);
        flatCamera = file.View.CreateCamera(world.Map.Size, world.Player.Feet, tools.StepsPerSecond);
        lamps = [.. world.Map.Marks.Where(mark => file.Lamps.ContainsKey(mark.Name)).Select(mark => (mark, file.Lamps[mark.Name]))];
        moon = new Light
        {
            Direction = new Vector3(0.4f, -1f, -0.5f),
            Color = file.Moon,
            Strength = file.MoonStrength,
            AmbientColor = file.Moon,
            AmbientStrength = file.ShadeStrength,
        };
        flatNight = new WorldEffects { LightColor = file.FlatNight };
        switchSound = Sound.Load(tools.Data, file.SwitchSound);
    }

    public Walker Player => world.Player;

    /// <summary>Whether the lamps of the street are on. The player's own lamp always is.</summary>
    public bool AreLampsOn { get; private set; } = true;

    /// <summary>Whether the picture shows the map from above instead of the street in 3D.</summary>
    public bool IsFlat { get; private set; }

    public string TopText => IsFlat ? file.FlatText : file.SpaceText;

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        seconds += 1.0 / tools.StepsPerSecond;
        world.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"), isSlow: input.IsDown("walk-slowly"));
        flatCamera.Follow(Player.Feet, input.ScreenSize);
        IsFlat ^= input.WasPressed("change");

        if (input.WasPressed("use"))
        {
            AreLampsOn = !AreLampsOn;
            tools.Mixer.PlayEffect(switchSound);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        if (IsFlat)
        {
            DrawMap(frame, blend);
        }
        else
        {
            DrawStreet(frame, blend);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("areLampsOn", AreLampsOn);
        state.Add("isFlat", IsFlat);
    }

    public void Dispose()
    {
        world.Dispose();
    }

    private void DrawStreet(Frame frame, float blend)
    {
        frame.Clear(file.Sky);
        frame.UseLight(moon);
        world.Draw(frame, blend);
        DrawLamp(frame, file.Carried, world.GetPlayerPlace(blend) + new Vector3(0f, file.Carried.TilesUp, 0f), file.Carried.Strength, number: 0);

        foreach ((int number, (TileMark tile, LampSettings lamp)) in FindLitLamps())
        {
            DrawLamp(frame, lamp, new Vector3(tile.Center.X, lamp.TilesUp, -tile.Center.Y), lamp.Strength, number);
        }
    }

    private void DrawMap(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.UseCamera(flatCamera.GetCamera(blend, frame.ScreenSize));
        frame.UseEffects(flatNight);
        blocks.DrawMap(frame, world.Map);

        Vector2 size = new(file.World.Player.Box.TilesWide, file.World.Player.Box.TilesHigh);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        blocks.DrawBlock(frame, feet, size, blocks.Look.Player, Player.Facing.GetDirection());
        DrawLamp(frame, file.Carried, new Vector3(feet + new Vector2(0f, size.Y / 2f), 0f), file.Carried.FlatStrength, number: 0);

        foreach ((TileMark tile, LampSettings lamp) in lamps)
        {
            blocks.DrawThing(frame, tile, lamp.Color, share: 0.5f, glow: AreLampsOn ? new Glow(1f, Halo: 1f) : default);
        }

        foreach ((int number, (TileMark tile, LampSettings lamp)) in FindLitLamps())
        {
            DrawLamp(frame, lamp, new Vector3(tile.Center, 0f), lamp.FlatStrength, number);
        }
    }

    private IEnumerable<(int Number, (TileMark Tile, LampSettings Lamp) Lamp)> FindLitLamps()
    {
        return AreLampsOn ? lamps.Select((lamp, index) => (index + 1, lamp)) : [];
    }

    /// <summary>Draws only light. The lamp itself is a model in 3D and a block on the map.</summary>
    private void DrawLamp(Frame frame, LampSettings lamp, Vector3 place, float strength, int number)
    {
        LampFlicker flicker = new(lamp.Flicker ?? 0f, FlickersPerSecond);
        Lamp light = new(lamp.Reach) { Position = place, Color = lamp.Color, Strength = strength * flicker.GetBrightness(seconds, number) };

        // Without a direction, a lamp shines to all sides. A flat map knows no up and down.
        frame.Draw(lamp.ConeDegrees is float degrees && !IsFlat
            ? light with { Direction = -Vector3.UnitY, ConeDegrees = degrees }
            : light);
    }
}
