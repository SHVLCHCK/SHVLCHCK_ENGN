// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics.Tests;

/// <summary>A body about as large as a small car, on surfaces, with the numbers that most tests use.</summary>
internal sealed class CrateLab
{
    public const float StepSeconds = 1f / 60f;
    public const float Gravity = 10f;
    public const float Mass = 600f;
    public const float BallRadius = 0.4f;

    /// <summary>The lowest point of the body is this far below its middle.</summary>
    public const float HalfHeight = 0.4f;

    public CrateLab(Surface surface, Vector3 position, Quaternion? rotation = null, float roughness = 1f, float springiness = 1f, float highestSpeed = 200f)
        : this([surface], position, rotation, roughness, springiness, highestSpeed)
    {
    }

    public CrateLab(IEnumerable<Surface> surfaces, Vector3 position, Quaternion? rotation = null, float roughness = 1f, float springiness = 1f, float highestSpeed = 200f)
    {
        World = new PhysicsWorld { Gravity = new Vector3(0f, -Gravity, 0f) };

        foreach (Surface surface in surfaces)
        {
            World.Add(surface);
        }

        Body = new Body(CreateShape(roughness, springiness), highestSpeed);
        Body.PlaceAt(position, rotation ?? Quaternion.Identity);
        World.Add(Body);
    }

    public PhysicsWorld World { get; }

    public Body Body { get; }

    /// <summary>The energy of height, movement and spin together.</summary>
    public double Energy => (Mass * Gravity * Body.ExactPosition.Y) + Body.Energy;

    public static BodyShape CreateShape(float roughness = 1f, float springiness = 1f)
    {
        return new BodyShape
        {
            Mass = Mass,
            Size = new Vector3(1.8f, 0.8f, 3.2f),
            Balls =
            [
                .. from side in new[] { -0.5f, 0.5f }
                   from along in new[] { -1.2f, -0.4f, 0.4f, 1.2f }
                   select new BodyBall(new Vector3(side, 0f, along), BallRadius),
            ],
            Roughness = roughness,
            Springiness = springiness,
        };
    }

    public IEnumerable<Vector3> GetBallCenters()
    {
        return Body.Shape.Balls.Select(ball => Body.GetPlace(ball.Position));
    }

    public void Run(int steps, Action? afterStep = null)
    {
        for (int step = 0; step < steps; step++)
        {
            World.Step(StepSeconds);
            afterStep?.Invoke();
        }
    }
}
