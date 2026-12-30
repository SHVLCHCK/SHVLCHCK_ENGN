// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The things of a place that wear a material and turn slowly, or its floor. It also takes the picture that they mirror.</summary>
internal sealed class MaterialScene
{
    private const int BallSides = 64;

    /// <summary>What glows lights nothing by itself, so a lamp stands beside it, as in a game.</summary>
    private const float GlowReach = 5f;
    private const float GlowForStrength = 0.12f;
    private const float MostGlow = 1.6f;

    private readonly SpaceMaterialEntry entry;
    private readonly Mesh floor;
    private readonly WornThing[] things;
    private readonly Surroundings surroundings = new();
    private EffectSurface? surface;
    private double seconds;
    private double previousSeconds;
    private double flowSeconds;

    public MaterialScene(SpaceMaterialEntry entry, GraphicsDevice graphics)
    {
        this.entry = entry;
        floor = graphics.CreateMesh(MeshData.CreateBox(new Vector3(entry.FloorSize, entry.FloorSize / 100f, entry.FloorSize)));
        Mesh ball = graphics.CreateMesh(MeshData.CreateBall(0.5f, BallSides));
        things = [.. entry.Things.Select(thing => new WornThing(thing, thing.IsBall ?? false ? ball : CreateBlock(thing, graphics)))];
        surroundings.Place = new Vector3(entry.MirrorPlace.X, entry.MirrorPlace.Height ?? 1f, entry.MirrorPlace.Z);
        float half = entry.RoomSize / 2f;
        surroundings.SetRoom(new Vector3(-half, 0f, -half), new Vector3(half, entry.RoomHeight, half));
    }

    /// <summary>The material as it was made last.</summary>
    public EffectSurface? Surface => surface;

    /// <summary>Uses a material.</summary>
    /// <param name="shown">The file with its controls used.</param>
    public void SetUp(EffectFile shown)
    {
        surface = shown.Material is null ? null : new EffectSurface(shown);
        surface?.GoTo(flowSeconds);

        // Things mirror each other, so another material changes that picture too.
        surroundings.TakeAgain();
    }

    /// <summary>Turns everything back to how it began.</summary>
    public void Restart()
    {
        seconds = 0d;
        previousSeconds = 0d;
        flowSeconds = 0d;
        surface?.GoTo(flowSeconds);
    }

    /// <summary>Goes on.</summary>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds += stepSeconds;

        if (surface is not null)
        {
            surface.Step(stepSeconds);
            flowSeconds = surface.Seconds;
        }
    }

    /// <summary>Draws the things, the floor and the lamps beside what glows.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="marks">Whether the floor shows what went over it.</param>
    public void Draw(Frame frame, GroundMarks marks)
    {
        if (surface is null)
        {
            return;
        }

        frame.UseSurroundings(surroundings);

        if (entry.IsOnFloor ?? false)
        {
            frame.Draw(new MeshInstance(floor, surface.Material) { Position = new Vector3(0f, -entry.FloorSize / 200f, 0f), Marks = marks });
        }

        float turn = (float)(double.Lerp(previousSeconds, seconds, frame.Blend) / entry.TurnSeconds % 1d) * MathF.Tau;

        float thickness = surface.Material.Thickness;

        foreach (WornThing thing in things)
        {
            // The frame copies the material each time, so every thing can have glass that is as thick as itself.
            surface.Material.Thickness = thickness * thing.SmallestSide;
            frame.Draw(thing.Create(surface.Material, turn));
        }

        surface.Material.Thickness = thickness;

        DrawGlow(frame, surface.Material);
    }

    private void DrawGlow(Frame frame, Material material)
    {
        if (material.GlowStrength <= 0f)
        {
            return;
        }

        foreach (WornThing thing in things)
        {
            frame.Draw(new Lamp(GlowReach)
            {
                Position = thing.Middle + new Vector3(0f, 0f, thing.Size.Z),
                Color = material.GlowColor,
                Strength = MathF.Min(material.GlowStrength * GlowForStrength, MostGlow),
            });
        }
    }

    private static Mesh CreateBlock(WornThingEntry thing, GraphicsDevice graphics)
    {
        const float RoundForSmallestSide = 0.08f;
        Vector3 size = WornThing.FindSize(thing);
        float smallest = MathF.Min(size.X, MathF.Min(size.Y, size.Z));
        return graphics.CreateMesh(RoundedBlock.Create(size, smallest * RoundForSmallestSide));
    }

    /// <summary>One thing with its mesh.</summary>
    private sealed class WornThing(WornThingEntry entry, Mesh mesh)
    {
        private readonly bool isBall = entry.IsBall ?? false;
        private readonly Quaternion start = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(entry.TurnDegrees ?? 0f));

        public Vector3 Size { get; } = FindSize(entry);

        public float SmallestSide => MathF.Min(Size.X, MathF.Min(Size.Y, Size.Z));

        public Vector3 Middle { get; } = new(entry.X, entry.Bottom + (entry.Height / 2f), entry.Z);

        public static Vector3 FindSize(WornThingEntry entry)
        {
            return new Vector3(entry.Width, entry.Height, entry.Depth ?? entry.Width);
        }

        public MeshInstance Create(Material material, float turn)
        {
            return new MeshInstance(mesh, material)
            {
                Position = Middle,
                Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * start,
                Scale = isBall ? Size : Vector3.One,
            };
        }
    }
}
