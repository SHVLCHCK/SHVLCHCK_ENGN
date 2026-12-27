// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A crate that floats above the ground, because each of its corners pushes it away from there.</summary>
internal sealed class HoverWorld
{
    private const float CrateMass = 100f;

    // How far a corner looks down for the ground, how strongly it pushes close to it, and how quickly the swinging stops.
    private const float LookDistance = 1.5f;
    private const float SpringPush = 10f;
    private const float SpringCalming = 1.5f;

    private static readonly SurfaceMaterial Wood = new() { Friction = 0.7f, RollingResistance = 0.02f, Bounciness = 0.3f };

    private static readonly Vector3[] Corners = [new(-1f, 0f, -1f), new(1f, 0f, -1f), new(-1f, 0f, 1f), new(1f, 0f, 1f)];

    // Four balls stand for a flat crate that is 2.6 wide and long and 0.6 high.
    private static readonly BodyShape CrateShape = new()
    {
        Mass = CrateMass,
        Size = new Vector3(2.6f, 0.6f, 2.6f),
        Balls = [.. Corners.Select(corner => new BodyBall(corner, Radius: 0.3f))],
    };

    private readonly float[] pushes = new float[Corners.Length];
    private readonly PhysicsWorld world = new() { Gravity = new Vector3(0f, -20f, 0f) };

    public HoverWorld(Surface ground)
    {
        world.Add(ground);
        world.Add(Crate);
        Crate.PlaceAt(new Vector3(0f, 2f, 0f), Quaternion.Identity);
    }

    public Body Crate { get; } = new(CrateShape, highestSpeed: 40f);

    public static Surface CreateFlatGround()
    {
        SurfaceBuilder builder = new();
        builder.AddTriangle(new Vector3(-20f, 0f, -20f), new Vector3(-20f, 0f, 20f), new Vector3(20f, 0f, 20f), Wood);
        builder.AddTriangle(new Vector3(-20f, 0f, -20f), new Vector3(20f, 0f, 20f), new Vector3(20f, 0f, -20f), Wood);
        return builder.Build();
    }

    public void Step(float seconds)
    {
        // First all corners look, and then all of them push. Otherwise the second one would already feel the push of the first.
        for (int index = 0; index < Corners.Length; index++)
        {
            pushes[index] = GetPush(Crate.GetPlace(Corners[index]));
        }

        for (int index = 0; index < Corners.Length; index++)
        {
            Crate.Shove(Vector3.UnitY * pushes[index] * seconds, Crate.GetPlace(Corners[index]));
        }

        world.Step(seconds);
    }

    private float GetPush(Vector3 corner)
    {
        Vector3 down = -Crate.GetDirection(Vector3.UnitY);

        if (world.LookAlong(corner, down, LookDistance) is not LineHit hit)
        {
            return 0f;
        }

        float closeness = 1f - (hit.Distance / LookDistance);
        float fallingSpeed = -Crate.GetVelocityAt(corner).Y;
        float push = CrateMass * ((closeness * SpringPush) + (fallingSpeed * SpringCalming));

        // Without the maximum, a corner that moves away quickly would be pulled back.
        return MathF.Max(push, 0f);
    }
}
