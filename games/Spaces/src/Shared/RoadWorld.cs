// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Roads;

namespace Shvlchck.Games.Spaces.Shared;

/// <summary>Something that the land around a road can be made of.</summary>
internal sealed record RoadSurface
{
    [DataValue("Its color.")]
    public required Color Color { get; init; }

    [DataValue("How it feels to a wheel.")]
    public required SurfaceMaterial Feel { get; init; }
}

/// <summary>Makes the land around a road for the physics and the picture, and draws block cars on it.</summary>
/// <param name="worlds">Draws the blocks.</param>
/// <param name="surfaces">What the land is made of, by the names in the plan of the road.</param>
/// <param name="darkPieces">How much darker every second piece of the edges and walls is.</param>
/// <param name="car">The sizes of the cars.</param>
/// <param name="wheelColor">The color of their wheels.</param>
/// <param name="markColor">The color of the mark on their front.</param>
internal sealed class RoadWorld(
    WorldPainter worlds,
    IReadOnlyDictionary<string, RoadSurface> surfaces,
    float darkPieces,
    CarSettings car,
    Color wheelColor,
    Color markColor)
{
    /// <summary>Turns the keys or the stick into what a driver does.</summary>
    public static CarControls ReadControls(InputState input)
    {
        return new CarControls(
            Throttle: input.GetStrength("move-up"),
            Brake: input.GetStrength("move-down"),
            Steering: input.GetStrength("move-right") - input.GetStrength("move-left"));
    }

    /// <summary>Makes the world of the physics with the ground and the walls.</summary>
    /// <param name="gravity">How fast things fall.</param>
    /// <param name="parts">What does not move, from <see cref="CreateSurface"/>.</param>
    public static PhysicsWorld CreateWorld(float gravity, params ReadOnlySpan<Surface> parts)
    {
        PhysicsWorld world = new() { Gravity = new Vector3(0f, -gravity, 0f) };

        foreach (Surface part in parts)
        {
            world.Add(part);
        }

        return world;
    }

    /// <summary>The physics gets the same triangles as the picture, so the wheels stand on what the player sees.</summary>
    public Surface CreateSurface(IEnumerable<LandTriangle> triangles)
    {
        SurfaceBuilder builder = new();

        foreach (LandTriangle triangle in triangles)
        {
            builder.AddTriangle(triangle.First, triangle.Second, triangle.Third, surfaces[triangle.Surface].Feel);
        }

        return builder.Build();
    }

    /// <summary>Makes the picture of the ground and the walls.</summary>
    public Mesh CreatePicture(Land land)
    {
        return worlds.CreateMesh(land.Ground.Concat(land.Walls).Select(triangle => (
            triangle.First,
            triangle.Second,
            triangle.Third,
            Color.Blend(surfaces[triangle.Surface].Color, Color.Black, triangle.IsDark ? darkPieces : 0f))));
    }

    public void DrawCar(Frame frame, Car driven, Color color, float blend)
    {
        ChassisSettings chassis = car.Chassis;
        (Vector3 Middle, Quaternion Turn) whole = (
            Vector3.Lerp(driven.PreviousPosition, driven.Body.Position, blend),
            Quaternion.Slerp(driven.PreviousRotation, driven.Body.Rotation, blend));

        // The car drives toward its negative Z. The mark is on its front.
        float half = chassis.Height / 2f;
        worlds.DrawPart(frame, whole, Vector3.Zero, new Vector3(chassis.Width, half, chassis.Length), color);
        worlds.DrawPart(frame, whole, new Vector3(0f, half, chassis.Length * 0.1f), new Vector3(chassis.Width * 0.8f, half, chassis.Length * 0.45f), color);
        worlds.DrawPart(frame, whole, new Vector3(0f, 0f, -chassis.Length / 2f), new Vector3(chassis.Width * 0.7f, half * 0.4f, 0.1f), markColor);

        // A box that turns shows better than a round wheel how fast it is.
        float side = car.Wheels.Radius * MathF.Sqrt(2f);

        foreach (Wheel wheel in driven.Wheels)
        {
            worlds.DrawBox(
                frame,
                whole.Middle + Vector3.Transform(wheel.PlaceInCar, whole.Turn),
                new Vector3(0.3f, side, side),
                wheelColor,
                whole.Turn * wheel.RotationInCar);
        }
    }
}
