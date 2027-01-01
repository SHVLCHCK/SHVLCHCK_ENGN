// 270101_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;

/// <summary>A meadow on which a day goes by in a minute. The player changes the weather, and leaves footprints in the snow.</summary>
internal sealed class SkySpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly SkyFile file;
    private readonly BlockWorld world;
    private readonly EffectSky sky;
    private readonly GroundMemory footprints;
    private readonly BrightLight brightLight;
    private float walked;
    private bool isLeftFoot;

    public SkySpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(SkyFile.FileName, SkyFile.Format);
        world = new BlockWorld(tools.Placeholders, file.World, file.Map, SkyFile.FileName, SkyFile.ModelsFileName);
        sky = EffectSky.Load(tools.Data, SkyFile.SkyFileName);
        Day = sky.Day ?? throw DataMistake.In(SkyFile.SkyFileName, "The sky needs an hour, because the day goes by here.");
        Weather = new ChangingWeather(tools.Data, file);
        footprints = new GroundMemory { MostDepth = file.Footprints.Depth };
        brightLight = new BrightLight { GlareStrength = file.Glare };
    }

    public Walker Player => world.Player;

    public TimeOfDay Day { get; }

    public ChangingWeather Weather { get; }

    /// <summary>How many footprints the player has left.</summary>
    public int FootprintCount { get; private set; }

    public string TopText => file.TopText.Fill(
        ("time", TimeOnly.FromTimeSpan(TimeSpan.FromHours(Day.Hours % 24f)).ToString("HH:mm", CultureInfo.InvariantCulture)),
        ("weather", file.Weathers[Weather.Chosen].Name));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        world.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"), isSlow: input.IsDown("walk-slowly"));

        if (input.WasPressed("change"))
        {
            Weather.ChooseNext();
        }

        sky.Step(seconds * (input.IsDown("use") ? file.TimesFaster : 1f));
        Weather.Step(seconds, world.GetPlayerPlace(blend: 1f));
        LeaveFootprints();
        footprints.Step(seconds);
    }

    public void Draw(Frame frame, float blend)
    {
        frame.UseBrightLight(brightLight);
        frame.UseGroundMemory(footprints);
        sky.Use(frame);

        // After the sky, because it makes it darker.
        Weather.Use(frame, sky);
        world.Draw(frame, blend, GroundMarks.InSnow);

        foreach (Vector3 place in world.FindPlaces("flag"))
        {
            FlagSettings flag = file.Flag;
            frame.Draw(new Flag(tools.Worlds.White, place + new Vector3(0f, flag.TilesUp, 0f), new Vector2(flag.Width, flag.Height))
            {
                Wind = Weather.Wind,
                Tint = flag.Color,
            });
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("hours", Day.Hours);
        state.Add("weather", file.Weathers[Weather.Chosen].Name);
        state.Add("weatherShare", Weather.Share);
        state.Add("wetness", Weather.Wetness);
        state.Add("snowCover", Weather.SnowCover);
        state.Add("footprints", FootprintCount);
    }

    public void Dispose()
    {
        world.Dispose();
    }

    /// <summary>The ground remembers each foot, and the picture shows it where snow lies.</summary>
    private void LeaveFootprints()
    {
        FootprintSettings settings = file.Footprints;
        Vector3 place = world.GetPlayerPlace(blend: 1f);
        Vector2 ground = new(place.X, place.Z);
        footprints.Follow(ground);
        walked += Vector2.Distance(Player.PreviousFeet, Player.Feet);

        if (walked < settings.StepLength || Player.Velocity == Vector2.Zero)
        {
            return;
        }

        walked = 0f;
        isLeftFoot = !isLeftFoot;
        FootprintCount++;
        Vector2 way = Vector2.Normalize(new Vector2(Player.Velocity.X, -Player.Velocity.Y));
        Vector2 left = new(way.Y, -way.X);
        Vector2 foot = ground + (left * (isLeftFoot ? settings.Aside : -settings.Aside));
        footprints.Press(GroundPress.Foot(foot, way, settings.Length, isLeftFoot) with { Depth = settings.Depth });
    }
}
