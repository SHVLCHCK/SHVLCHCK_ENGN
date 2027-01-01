// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Spaces.LightAndWeather.Water;

/// <summary>A lake whose water can become another one. Somebody swims in it and makes rings.</summary>
internal sealed class Lake : IDisposable
{
    private readonly WaterFile file;
    private readonly EffectWater[] waters;
    private readonly Mesh surface;
    private readonly Vector2 corner;
    private readonly Vector2 size;
    private int chosen;
    private float swum;

    public Lake(SpaceTools tools, WaterFile file)
    {
        this.file = file;
        LakeSettings lake = file.Lake;
        size = new Vector2(lake.Width, lake.Depth);
        corner = new Vector2(lake.Middle.X, lake.Middle.Z) - (size / 2f);
        waters = [.. lake.Waters.Select(name => EffectWater.Read(tools.Data, name))];

        if (waters.Length == 0)
        {
            throw DataMistake.In(WaterFile.FileName, "The lake needs at least one water.");
        }

        foreach (EffectWater water in waters)
        {
            water.Height = lake.Middle.Y;
        }

        Water.AddRings(corner, size, lake.RingCell, isWater: _ => true);
        surface = tools.Worlds.CreateArea(size);
        Swimmer = new Vector2(lake.Middle.X, lake.Middle.Z);
        PreviousSwimmer = Swimmer;
    }

    public EffectWater Water => waters[chosen];

    /// <summary>Where the swimmer is, seen from above.</summary>
    public Vector2 Swimmer { get; private set; }

    public Vector2 PreviousSwimmer { get; private set; }

    /// <summary>Where the swimmer faces, as X and Z.</summary>
    public Vector2 Facing { get; private set; } = -Vector2.UnitY;

    /// <summary>Fills the lake with the next water. The rings run on in it.</summary>
    public void ChangeWater()
    {
        EffectWater before = Water;
        chosen = (chosen + 1) % waters.Length;
        Water.Rings = before.Rings;
        Water.GoTo(before.Seconds);
    }

    /// <summary>Lets the swimmer hit the water, which makes a larger ring.</summary>
    public void Splash()
    {
        Water.Touch(Swimmer, file.Swimmer.Size.X, file.Swimmer.SplashDepth);
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="way">Where the swimmer wants to go, as X and Z.</param>
    /// <param name="seconds">The length of the step.</param>
    public void Step(Vector2 way, float seconds)
    {
        Water.Step(seconds);
        Swim(way, seconds);
    }

    public void Draw(Frame frame)
    {
        Water.Draw(frame, surface, file.Lake.Middle.ToVector());
    }

    public void Dispose()
    {
        surface.Dispose();
    }

    private void Swim(Vector2 way, float seconds)
    {
        PreviousSwimmer = Swimmer;

        if (way == Vector2.Zero)
        {
            return;
        }

        // The whole swimmer stays in the lake.
        Vector2 edge = new(MathF.Max(file.Swimmer.Size.X, file.Swimmer.Size.Z) / 2f);
        Facing = Vector2.Normalize(way);
        Swimmer = Vector2.Clamp(Swimmer + (way * file.Swimmer.Speed * seconds), corner + edge, corner + size - edge);
        swum += Vector2.Distance(Swimmer, PreviousSwimmer);

        if (swum >= file.Swimmer.RingEvery)
        {
            swum = 0f;
            Water.Touch(Swimmer, edge.X, file.Swimmer.RingDepth);
        }
    }
}
