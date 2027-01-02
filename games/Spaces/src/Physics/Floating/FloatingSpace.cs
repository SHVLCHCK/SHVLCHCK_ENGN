// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.ChaseCameras;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Floating;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Physics.Floating;

/// <summary>A block boat on the waves of a sea, between crates that float higher or deeper.</summary>
internal sealed class FloatingSpace : ISpace
{
    private readonly SpaceTools tools;
    private readonly FloatingFile file;
    private readonly PhysicsWorld world;
    private readonly EffectWater sea;
    private readonly FloatingBodies floating;
    private readonly Body[] crates;
    private readonly ChaseCamera camera;
    private readonly Sound splashSound;
    private int nextCrate;

    public FloatingSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(FloatingFile.FileName, FloatingFile.Format);

        if (file.Crates.Count == 0)
        {
            throw DataMistake.In(FloatingFile.FileName, "There must be at least one of 'crates', because the key drops one.");
        }

        sea = EffectWater.Load(tools.Data, FloatingFile.SeaFileName);
        sea.AddRings(new Vector2(-file.RingArea / 2f), new Vector2(file.RingArea), file.RingCell, isWater: _ => true);

        world = new PhysicsWorld { Gravity = new Vector3(0f, -file.Gravity, 0f) };
        floating = new FloatingBodies(world, sea.FindPoint);
        Boat = new Boat(file.Boat);
        world.Add(Boat.Body);
        floating.Add(Boat.Body, Boat.Shape, file.Boat.Density);
        crates = [.. file.Crates.Select(AddCrate)];
        camera = new ChaseCamera(file.Camera, Boat.Body.Position, Boat.Forward);
        splashSound = Sound.Load(tools.Data, file.SplashSound);
    }

    public Boat Boat { get; }

    public IReadOnlyList<Body> Crates => crates;

    /// <summary>How often something has fallen into the water.</summary>
    public int SplashCount { get; private set; }

    public string TopText => file.TopText;

    public string HelpText => file.HelpText;

    /// <summary>Gives how high the water is at a place, seen from above.</summary>
    public float FindWaterHeight(Vector3 place)
    {
        return sea.FindPoint(new Vector2(place.X, place.Z))?.Height ?? 0f;
    }

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;

        if (input.WasPressed("use"))
        {
            DropCrate();
        }

        // First the water, then what floats on it, and then the world.
        sea.Step(seconds);
        floating.Step(seconds);
        Boat.Drive(input.GetDirection("move-left", "move-right", "move-down", "move-up"), floating.GetShareInWater(Boat.Body), seconds);
        world.Step(seconds);
        ShowSplashes();

        if (new Vector2(Boat.Body.Position.X, Boat.Body.Position.Z).Length() > file.Reach)
        {
            Boat.Body.PlaceAt(Vector3.Zero, Quaternion.Identity);
            camera.JumpTo(Boat.Body.Position, Boat.Forward);
        }

        camera.Follow(Boat.Body.Position, Boat.Forward, Boat.Body.Velocity, world, seconds);
    }

    public void Draw(Frame frame, float blend)
    {
        WorldPainter worlds = tools.Worlds;
        frame.UseCamera(camera.GetCamera(blend));
        worlds.UseDaylight(frame);

        for (int index = 0; index < crates.Length; index++)
        {
            CrateSettings crate = file.Crates[index];
            (Vector3 middle, Quaternion turn) = Blend(crates[index], blend);
            worlds.DrawBox(frame, middle, new Vector3(crate.Size), crate.Color, turn);
        }

        DrawBoat(frame, Blend(Boat.Body, blend));

        // The sea comes after everything that stands in it.
        sea.DrawSea(frame);
    }

    public void ReportState(GameState state)
    {
        state.Add("boat", Boat.Body.Position);
        state.Add("speed", Boat.ForwardSpeed);
        state.Add("waterAtBoat", FindWaterHeight(Boat.Body.Position));
        state.Add("splashes", SplashCount);
    }

    private Body AddCrate(CrateSettings crate)
    {
        // The mass belongs to the size and the density, and decides how hard a crate pushes others.
        float waterMass = file.Boat.Mass / file.Boat.Density / (file.Boat.Size.X * file.Boat.Size.Y * file.Boat.Size.Z);
        float mass = MathF.Pow(crate.Size, 3f) * crate.Density * waterMass;
        Body body = new(
            new BodyShape { Mass = mass, Size = new Vector3(crate.Size), Balls = [new BodyBall(Vector3.Zero, crate.Size / 2f)] },
            file.Boat.HighestSpeed);
        body.PlaceAt(crate.Middle.ToVector(), Quaternion.Identity);
        world.Add(body);
        floating.Add(body, FloatShape.CreateBox(new Vector3(crate.Size)), crate.Density);
        return body;
    }

    /// <summary>Lets the next crate fall into the water in front of the boat, a little turned.</summary>
    private void DropCrate()
    {
        Body crate = crates[nextCrate];
        nextCrate = (nextCrate + 1) % crates.Length;
        Vector3 place = Boat.Body.Position + (Boat.Forward * file.DropAhead);
        crate.PlaceAt(place with { Y = FindWaterHeight(place) + file.DropHeight }, Quaternion.CreateFromYawPitchRoll(0.5f, 0.4f, 0.3f));
        crate.Velocity = Vector3.Zero;
        crate.Spin = Vector3.Zero;
    }

    private void ShowSplashes()
    {
        foreach (Splash splash in floating.Splashes)
        {
            sea.Touch(new Vector2(splash.Place.X, splash.Place.Z), radius: 0.7f, depth: 0.3f);
            tools.Mixer.PlayEffect(splashSound);
            SplashCount++;
        }
    }

    private void DrawBoat(Frame frame, (Vector3 Middle, Quaternion Turn) boat)
    {
        WorldPainter worlds = tools.Worlds;
        BlocksLook look = tools.Blocks.Look;
        Vector3 size = file.Boat.Size.ToVector();
        worlds.DrawPart(frame, boat, Vector3.Zero, size, look.Player);
        worlds.DrawPart(frame, boat, new Vector3(0f, size.Y, size.Z * 0.2f), new Vector3(size.X * 0.7f, size.Y, size.Z * 0.3f), look.Player);
        worlds.DrawPart(frame, boat, new Vector3(0f, size.Y * 2f, size.Z * 0.2f), new Vector3(0.1f, size.Y * 2f, 0.1f), look.Mark);
        worlds.DrawPart(frame, boat, new Vector3(0f, size.Y * 0.3f, -size.Z / 2f), new Vector3(size.X * 0.7f, size.Y * 0.2f, 0.1f), look.Mark);
    }

    private static (Vector3 Middle, Quaternion Turn) Blend(Body body, float blend)
    {
        return (Vector3.Lerp(body.PreviousPosition, body.Position, blend), Quaternion.Slerp(body.PreviousRotation, body.Rotation, blend));
    }
}
