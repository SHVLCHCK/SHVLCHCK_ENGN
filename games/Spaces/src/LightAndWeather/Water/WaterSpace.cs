// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.LightAndWeather.Water;

/// <summary>A lake with rings, and a river that carries a block down a waterfall.</summary>
internal sealed class WaterSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly WaterFile file;
    private readonly EffectWater river;
    private readonly Mesh riverSurface;
    private readonly EffectPlayer effects;
    private readonly Sound splashSound;
    private Vector3 previousDrift;

    public WaterSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(WaterFile.FileName, WaterFile.Format);
        Lake = new Lake(tools, file);

        river = EffectWater.Load(tools.Data, WaterFile.RiverFileName);
        river.River = new River(
            [.. file.River.Places.Select(place => new RiverPoint(place.Middle.ToVector(), place.Width) { Fall = place.Fall ?? 0f })],
            [.. file.River.Rocks.Select(rock => new RiverRock(new Vector2(rock.Middle.X, rock.Middle.Z), rock.Size.X / 2f))]);
        riverSurface = tools.Graphics.CreateMesh(river.River.CreateSurface());
        Drift = file.River.Drift.Middle.ToVector();
        previousDrift = Drift;

        effects = new EffectPlayer(tools.Graphics, ParticleView.Space);
        StartWaterfalls();
        splashSound = Sound.Load(tools.Data, file.Swimmer.SplashSound);
    }

    public Lake Lake { get; }

    /// <summary>Where the block is that drifts down the river.</summary>
    public Vector3 Drift { get; private set; }

    public string TopText => file.TopText.Fill(("water", Lake.Water.Name));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;

        if (input.WasPressed("change"))
        {
            Lake.ChangeWater();
        }

        if (input.WasPressed("use"))
        {
            Lake.Splash();
            tools.Mixer.PlayEffect(splashSound);
        }

        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");

        Lake.Step(new Vector2(way.X, -way.Y), seconds);
        river.Step(seconds);
        effects.Step(seconds);
        MoveDrift(seconds);
    }

    public void Draw(Frame frame, float blend)
    {
        WorldPainter worlds = tools.Worlds;
        frame.UseCamera(file.Camera.Create());
        worlds.UseDaylight(frame);

        foreach (WorldBlock block in file.Land.Concat(file.River.Rocks))
        {
            worlds.DrawBlock(frame, block);
        }

        worlds.DrawBox(frame, Vector3.Lerp(previousDrift, Drift, blend), file.River.Drift.Size.ToVector(), file.River.Drift.Color);
        DrawSwimmer(frame, blend);

        // Water comes after what stands in it. Only the first one mirrors the world, so that is the lake.
        Lake.Draw(frame);
        river.Draw(frame, riverSurface);
        effects.Draw(frame, blend);
    }

    public void ReportState(GameState state)
    {
        state.Add("swimmer", Lake.Swimmer);
        state.Add("water", Lake.Water.Name);
        state.Add("drift", Drift);
    }

    public void Dispose()
    {
        Lake.Dispose();
        riverSurface.Dispose();
    }

    /// <summary>The river only knows that the water falls. The falling water itself is an effect at the foot of the fall.</summary>
    private void StartWaterfalls()
    {
        Effect fall = Effect.Load(tools.Data, WaterFile.FallFileName);

        foreach (RiverPlaceSettings place in file.River.Places)
        {
            if (place.Fall is not float height)
            {
                continue;
            }

            PlayingEffect playing = effects.Start(fall, place.Middle.ToVector() - new Vector3(0f, height, 0f));
            playing.PointAlong(Vector3.UnitZ);
        }
    }

    /// <summary>The block goes where the water goes. After the end of the river it begins again.</summary>
    private void MoveDrift(float seconds)
    {
        previousDrift = Drift;

        if (river.FindPoint(new Vector2(Drift.X, Drift.Z)) is not WaterPoint water)
        {
            Drift = file.River.Drift.Middle.ToVector();
            previousDrift = Drift;
            return;
        }

        Vector3 next = Drift + (new Vector3(water.Velocity.X, 0f, water.Velocity.Z) * seconds);
        Drift = next with { Y = MathF.Max(water.Height, Drift.Y - (file.River.DriftFallSpeed * seconds)) };
    }

    private void DrawSwimmer(Frame frame, float blend)
    {
        WorldPainter worlds = tools.Worlds;
        BlocksLook look = tools.Blocks.Look;
        SwimmerSettings swimmer = file.Swimmer;
        Vector2 place = Vector2.Lerp(Lake.PreviousSwimmer, Lake.Swimmer, blend);
        worlds.DrawSomebody(
            frame,
            new Vector3(place.X, file.Lake.Middle.Y - (swimmer.Size.Y / 2f), place.Y),
            swimmer.Size.ToVector(),
            look.Player,
            look.Mark,
            new Vector3(Lake.Facing.X, 0f, Lake.Facing.Y));
    }
}
