// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Floating;
using Shvlchck.Physics;

namespace Shvlchck.Games.Spaces.Physics.Floating;

/// <summary>A body that the player drives by pushing its rear. The water does everything else.</summary>
internal sealed class Boat
{
    private readonly BoatSettings settings;

    public Boat(BoatSettings settings)
    {
        this.settings = settings;
        Vector3 size = settings.Size.ToVector();
        float radius = size.X / 2f;
        Vector3 end = new(0f, 0f, (size.Z / 2f) - radius);

        // The bar pushes crates away along its whole length. The box is where it takes up room in the water.
        Body = new Body(
            new BodyShape { Mass = settings.Mass, Size = size, Balls = [new BodyBall(-end, radius), new BodyBall(end, radius)], Bars = [new BodyBar(-end, end, radius)] },
            settings.HighestSpeed);
        Shape = FloatShape.CreateBox(size);
    }

    public Body Body { get; }

    public FloatShape Shape { get; }

    /// <summary>Where its front points, level with the sea.</summary>
    public Vector3 Forward
    {
        get
        {
            Vector3 way = Body.GetDirection(-Vector3.UnitZ);
            return Vector3.Normalize(way with { Y = 0f });
        }
    }

    public float ForwardSpeed => Vector3.Dot(Body.Velocity, Forward);

    /// <summary>Pushes it in the way that the player wants. Call it before each step of the world.</summary>
    /// <param name="way">How strongly to go to the right (X) and forward (Y), each from -1 to 1.</param>
    /// <param name="shareInWater">How much of the boat is in the water. In the air, its screw and its rudder do nothing.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Drive(Vector2 way, float shareInWater, float seconds)
    {
        if (shareInWater <= 0f)
        {
            return;
        }

        float weight = settings.Mass * seconds;
        Vector3 right = Vector3.Cross(Forward, Vector3.UnitY);
        Vector3 rear = Body.Position - (Forward * settings.Size.Z / 2f);
        float push = way.Y * (way.Y > 0f ? settings.Push : settings.PushBack);
        Body.Shove(Forward * push * weight, Body.Position);

        // To turn right, the rear goes to the left.
        Body.Shove(right * (-way.X * settings.Rudder * weight), rear);

        // The keel holds it, so that it goes where it points.
        float aside = Vector3.Dot(Body.Velocity, right);
        Body.Shove(right * (-aside * (1f - MathF.Exp(-settings.Keel * seconds)) * settings.Mass), Body.Position);
    }
}
