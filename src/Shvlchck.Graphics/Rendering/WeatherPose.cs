// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>A weather at one moment, as it was when the game gave it to the frame.</summary>
internal readonly struct WeatherPose
{
    /// <summary>All rings and all ways to and fro begin again after this many seconds. The shaders have the same number.</summary>
    public const double Round = 256.0;

    /// <summary>What falls is in four boxes around the camera. Small ones show what is near, and large ones what is far.</summary>
    public const int BoxCount = 4;

    /// <summary>Below this, nobody would see that the world is wet or white.</summary>
    private const float LeastToSee = 0.002f;

    private static readonly Vector4 BoxSizes = new(0.34f, 0.6f, 1.05f, 1.8f);

    /// <summary>Near boxes are higher for their width, because one sees more of what falls to the ground there.</summary>
    private static readonly Vector4 BoxHeights = new(1f, 0.8f, 0.6f, 0.5f);
    private static readonly Vector4 BoxSpeeds = new(0.94f, 1.06f, 0.9f, 1.12f);

    private readonly WeatherState state;

    /// <param name="owner">The weather.</param>
    /// <param name="state">What it was at this moment.</param>
    /// <param name="velocity">How fast and where a usual drop goes.</param>
    public WeatherPose(Weather owner, in WeatherState state, Vector3 velocity)
    {
        this.state = state;
        FallingLook look = FallingLook.Of(owner.Kind);
        Owner = owner;
        RoofSearches = owner.RoofSearches;
        RoofReach = owner.RoofReach;
        Kind = owner.Kind;
        Velocity = velocity;
        Amount = owner.Amount;
        Count = (int)MathF.Round(look.Count * owner.Amount);
        Color = owner.Color ?? look.Color;
        Radius = look.Radius * owner.Size;
        Sway = look.Sway * owner.Sway;
        Glow = owner.Kind == FallingKind.Ash ? owner.Glow : 0f;
        Reach = owner.Reach;
        Chance = owner.Chance;
        Layer = owner.Layer;
        SnowLight = ColorScale.ToLinear(owner.SnowColor);
        Puddles = owner.Puddles;
        MirrorArea = owner.MirrorArea;
    }

    /// <summary>The weather that this is from. The picture of the roofs belongs to it.</summary>
    public Weather Owner { get; }

    public int RoofSearches { get; }

    public float RoofReach { get; }

    public FallingKind Kind { get; }

    public Vector3 Velocity { get; }

    public float Amount { get; }

    /// <summary>How many drops or flakes there are.</summary>
    public int Count { get; }

    public Color Color { get; }

    public float Radius { get; }

    public float Sway { get; }

    public float Glow { get; }

    public float Reach { get; }

    public int Chance { get; }

    public int Layer { get; }

    /// <summary>The color of snow on the linear scale.</summary>
    public Vector3 SnowLight { get; }

    public float Puddles { get; }

    public PuddleArea? MirrorArea { get; }

    public float Wetness => state.Wetness < LeastToSee ? 0f : state.Wetness;

    public float Cover => state.Cover < LeastToSee ? 0f : state.Cover;

    /// <summary>Whether things look different because of it. A dry world without snow is drawn as if there were no weather.</summary>
    public bool ChangesSurfaces => Wetness > 0f || Cover > 0f;

    /// <summary>How strong the rain is that makes rings on water.</summary>
    public float Rain => Kind == FallingKind.Rain ? Amount : 0f;

    public float Seconds => (float)Wrap(state.Seconds, Round);

    /// <summary>Gives how far everything in a box has moved, from 0 to 1 for the whole box, and how wide and high the box is.</summary>
    public FallingBox GetBox(int index)
    {
        double width = 2.0 * Reach * BoxSizes[index];
        double height = width * BoxHeights[index];
        Vector3 moved = new(
            (float)Wrap(state.CarriedX / width, 1.0),
            (float)Wrap(-state.Fallen * BoxSpeeds[index] / height, 1.0),
            (float)Wrap(state.CarriedZ / width, 1.0));
        return new FallingBox { Moved = moved, Width = (float)width, Height = (float)height, Speed = BoxSpeeds[index] };
    }

    private static double Wrap(double value, double round)
    {
        return value - (Math.Floor(value / round) * round);
    }
}
