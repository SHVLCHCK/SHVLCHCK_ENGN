// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Floating;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A triangle that what floats cannot go through. Seen from its front, its corners run counterclockwise.</summary>
internal readonly record struct SolidTriangle(Vector3 First, Vector3 Second, Vector3 Third);

/// <summary>What floats on the water of a place, with the balls that somebody threw in.</summary>
internal sealed class FloatingThings
{
    /// <summary>After so many balls, the oldest one is thrown again.</summary>
    public const int MostBalls = 12;

    private const float Gravity = 9.81f;
    private const float HighestSpeed = 25f;

    /// <summary>From how far above the water a ball falls.</summary>
    private const float DropHeight = 1.7f;

    /// <summary>What comes so near to the end of a river begins again at its start.</summary>
    private const float NearEnd = 3f;

    private readonly WaterPlaceShape shape;
    private readonly GraphicsDevice graphics;
    private readonly Texture white;
    private readonly Func<Vector2, WaterPoint?> findWater;
    private readonly FloatingPlan ballPlan = FloatingShapes.CreateBall();
    private readonly Mesh ballMesh;
    private readonly Mesh[] meshes;
    private readonly Surface? ground;
    private readonly List<Thing> things = [];
    private PhysicsWorld world;
    private FloatingBodies floating;
    private int nextBall;

    /// <param name="shape">The place.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="white">A white picture.</param>
    /// <param name="findWater">Gives the water at an X and Z.</param>
    public FloatingThings(WaterPlaceShape shape, GraphicsDevice graphics, Texture white, Func<Vector2, WaterPoint?> findWater)
    {
        this.shape = shape;
        this.graphics = graphics;
        this.white = white;
        this.findWater = findWater;
        ballMesh = graphics.CreateMesh(ballPlan.Mesh);
        meshes = [.. shape.Floats.Select(plan => this.graphics.CreateMesh(plan.Mesh))];
        ground = CreateGround(shape.Solid);
        (world, floating) = CreateWorld();
        PutThings();
    }

    /// <summary>What fell into the water in the last step.</summary>
    public IReadOnlyList<Splash> Splashes => floating.Splashes;

    /// <summary>How many balls somebody threw in.</summary>
    public int BallCount { get; private set; }

    /// <summary>Where everything is that floats, with the balls at the end.</summary>
    public IEnumerable<Vector3> Places => things.Select(thing => thing.Body.Position);

    /// <summary>Takes all balls away, and puts everything else back to where it began.</summary>
    public void Restart()
    {
        things.Clear();
        BallCount = 0;
        nextBall = 0;
        (world, floating) = CreateWorld();
        PutThings();
    }

    /// <summary>Lets a ball fall into the water.</summary>
    /// <param name="place">The X and Z of the place. There must be water.</param>
    public void DropBall(Vector2 place)
    {
        float height = (findWater(place)?.Height ?? 0f) + DropHeight;

        if (BallCount < MostBalls)
        {
            Add(ballPlan with { Start = new Vector3(place.X, height, place.Y) }, ballMesh);
            BallCount++;
            return;
        }

        Body ball = things[shape.Floats.Count + nextBall].Body;
        nextBall = (nextBall + 1) % MostBalls;
        ball.PlaceAt(new Vector3(place.X, height, place.Y), Quaternion.Identity);
        ball.Velocity = Vector3.Zero;
        ball.Spin = Vector3.Zero;
    }

    /// <summary>Goes on.</summary>
    public void Step(float stepSeconds)
    {
        if (stepSeconds <= 0f)
        {
            return;
        }

        foreach (Thing thing in things)
        {
            HoldWithAnchor(thing, stepSeconds);
        }

        floating.Step(stepSeconds);
        world.Step(stepSeconds);

        if (shape.River is River river)
        {
            BringBack(river);
        }
    }

    public void Draw(Frame frame)
    {
        foreach (Thing thing in things)
        {
            frame.Draw(new MeshInstance(thing.Mesh, white)
            {
                Position = Vector3.Lerp(thing.Body.PreviousPosition, thing.Body.Position, frame.Blend),
                Rotation = Quaternion.Slerp(thing.Body.PreviousRotation, thing.Body.Rotation, frame.Blend),
            });
        }
    }

    private static (PhysicsWorld World, FloatingBodies Floating) CreateWorld(Surface? ground, Func<Vector2, WaterPoint?> findWater)
    {
        PhysicsWorld world = new() { Gravity = new Vector3(0f, -Gravity, 0f), BodyBounciness = 0.2f };

        if (ground is not null)
        {
            world.Add(ground);
        }

        return (world, new FloatingBodies(world, findWater));
    }

    private static Surface? CreateGround(IReadOnlyList<SolidTriangle> triangles)
    {
        if (triangles.Count == 0)
        {
            return null;
        }

        SurfaceBuilder builder = new();
        SurfaceMaterial stone = new() { Friction = 0.25f, RollingResistance = 0.02f, Bounciness = 0.3f };

        foreach (SolidTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, stone);
        }

        return builder.Build();
    }

    private (PhysicsWorld World, FloatingBodies Floating) CreateWorld()
    {
        return CreateWorld(ground, findWater);
    }

    private void PutThings()
    {
        for (int index = 0; index < meshes.Length; index++)
        {
            Add(shape.Floats[index], meshes[index]);
        }
    }

    private void Add(FloatingPlan plan, Mesh mesh)
    {
        Body body = new(plan.Body, HighestSpeed);
        Thing thing = new(plan, mesh, body);
        PutAtStart(thing, plan.Start);
        world.Add(body);
        floating.Add(body, plan.Room, plan.Density);
        things.Add(thing);
    }

    private void PutAtStart(Thing thing, Vector3 start)
    {
        // What floats begins on the wave that is there at the moment. A ball begins above it.
        Vector2 place = new(start.X, start.Z);
        float height = thing.Plan.AnchorLength is null ? start.Y : findWater(place)?.Height ?? start.Y;
        thing.Body.PlaceAt(start with { Y = height }, Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(thing.Plan.Degrees)));
        thing.Body.Velocity = Vector3.Zero;
        thing.Body.Spin = Vector3.Zero;
    }

    /// <summary>The chain pulls more and more the farther something is from its anchor.</summary>
    private static void HoldWithAnchor(Thing thing, float stepSeconds)
    {
        const float PullPerUnit = 1.4f;
        const float MostPull = 5f;

        if (thing.Plan.AnchorLength is not float length)
        {
            return;
        }

        Vector3 hook = thing.Body.GetPlace(thing.Plan.Hook);
        Vector3 way = (thing.Plan.Start - hook) with { Y = 0f };
        float beyond = way.Length() - length;

        if (beyond > 0f)
        {
            thing.Body.Shove(Vector3.Normalize(way) * (thing.Body.Shape.Mass * MathF.Min(beyond * PullPerUnit, MostPull) * stepSeconds), hook);
        }
    }

    /// <summary>What has come to the end of the river begins again, where nobody sees it.</summary>
    private void BringBack(River river)
    {
        Vector3 end = river.GetPlace(river.Length).Position;

        foreach (Thing thing in things)
        {
            Vector3 place = thing.Body.Position;
            bool isAtEnd = Vector2.Distance(new Vector2(place.X, place.Z), new Vector2(end.X, end.Z)) < NearEnd;

            if (isAtEnd || place.Y < end.Y - NearEnd)
            {
                PutAtStart(thing, river.GetPlace(NearEnd).Position);
            }
        }
    }

    private sealed record Thing(FloatingPlan Plan, Mesh Mesh, Body Body);
}
