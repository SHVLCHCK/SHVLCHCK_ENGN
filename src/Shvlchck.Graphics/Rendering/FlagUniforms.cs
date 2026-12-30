// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The shape of a flag at one moment, for Flag.vert.hlsl. The fields are in the same order there.</summary>
/// <remarks>The cloth is a row of short, straight pieces. Each has a direction and none gets longer, so the flag keeps its length.</remarks>
[StructLayout(LayoutKind.Sequential)]
internal struct FlagUniforms
{
    /// <summary>How many pieces there are from the pole to the end. The shader has the same number.</summary>
    public const int Columns = 28;

    /// <summary>How many rows of cloth there are. The shader has the same number.</summary>
    public const int Rows = 10;

    /// <summary>How many waves are on the flag at once.</summary>
    private const float Waves = 1.35f;

    /// <summary>In a wind of this speed, cloth of an ordinary weight has risen about two thirds of the way.</summary>
    private const float RisingSpeed = 5f;

    /// <summary>Above about this speed, the wind pulls the cloth flat.</summary>
    private const float PullingSpeed = 14f;

    /// <summary>A flag without wind hangs a little away from its pole.</summary>
    private const float SteepestAngle = 1.42f;

    /// <summary>Where the upper corner at the pole is.</summary>
    public Vector3 Position;
    public float Length;

    /// <summary>Where the wind blows to.</summary>
    public Vector2 Direction;
    public float Height;

    /// <summary>How far down the cloth points, in radians. 0 is level.</summary>
    public float Droop;

    /// <summary>How far the pieces turn to both sides, in radians.</summary>
    public float Waving;

    /// <summary>Where the waves are, in radians.</summary>
    public float Phase;

    /// <summary>How deep the folds of a hanging flag are, from 0 to 1.</summary>
    public float Folds;
    public float WaveRadians;
    public Vector4 Tint;

    public static FlagUniforms From(in Flag flag, in WindPose wind)
    {
        Vector2 average = wind.Uniforms.Velocity;
        float speed = wind.FindSpeed(new Vector2(flag.Position.X, flag.Position.Z)) / flag.Weight;
        float share = speed / RisingSpeed;
        float risen = 1f - MathF.Exp(-share * share);

        // The waves run along the cloth as fast as the wind blows, so they are faster in a strong one and never jump when it changes.
        double turns = wind.Way * Waves / flag.Size.X * WaveSpeed;

        return new FlagUniforms
        {
            Position = flag.Position,
            Length = flag.Size.X,
            Direction = average.Length() > 0.00001f ? Vector2.Normalize(average) : Vector2.UnitX,
            Height = flag.Size.Y,
            Droop = SteepestAngle * (1f - (risen * 0.97f)),
            Waving = risen * (0.28f + (0.85f * MathF.Exp(-speed / PullingSpeed))),
            Phase = (float)((turns - Math.Floor(turns)) * Math.Tau),
            Folds = 1f - risen,
            WaveRadians = Waves * MathF.Tau,
            Tint = new Vector4(flag.Tint.Red, flag.Tint.Green, flag.Tint.Blue, 1f),
        };
    }

    /// <summary>How fast the waves run compared with the wind.</summary>
    private const double WaveSpeed = 0.55;

    /// <summary>Gives a place on the cloth. Flag.vert.hlsl does the same.</summary>
    /// <param name="column">Which end of the pieces, from 0 at the pole to <see cref="Columns"/>.</param>
    /// <param name="down">How far down it is at the pole, from 0 to 1.</param>
    public readonly Vector3 FindPlace(int column, float down)
    {
        Vector3 along = new(Direction.X, 0f, Direction.Y);
        Vector3 across = new(-Direction.Y, 0f, Direction.X);
        Vector3 place = Position - (Vector3.UnitY * (down * Height));

        for (int index = 0; index < column; index++)
        {
            float way = (index + 0.5f) / Columns;
            float droop = Droop * SteadyNoise.Soften(MathF.Min(way * 5f, 1f));
            float turn = Waving * MathF.Min(way * 2.5f, 1f) * MathF.Sin((WaveRadians * way) - Phase + (down * 0.8f));
            turn += Folds * 1.1f * MathF.Sin((down * 9f) + (way * 2f));
            Vector3 level = (along * MathF.Cos(turn)) + (across * MathF.Sin(turn));
            place += ((level * MathF.Cos(droop)) - (Vector3.UnitY * MathF.Sin(droop))) * (Length / Columns);
        }

        return place;
    }
}
