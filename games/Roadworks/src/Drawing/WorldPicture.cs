// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Area;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>The meshes of the place to drive in and of the car, made from what the data files say.</summary>
internal sealed class WorldPicture : IDisposable
{
    private readonly LookFile look;
    private readonly Texture white;
    private readonly Mesh place;

    /// <summary>The start line, or null where there is none.</summary>
    private readonly Mesh? startLine;

    private readonly Mesh box;
    private readonly Mesh wheel;
    private readonly Light light;

    public WorldPicture(GraphicsDevice graphics, Texture white, IDrivingPlace drivingPlace, GameFiles files)
    {
        this.white = white;
        look = files.Look;
        place = graphics.CreateMesh(CreatePlaceMesh(drivingPlace, files));
        startLine = drivingPlace is Track track ? graphics.CreateMesh(StartLineMesh.Create(track, look)) : null;
        box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        wheel = graphics.CreateMesh(WheelMesh.Create(files.Car.Wheels.Radius, look.Wheels));
        light = CreateLight(look.Light);
    }

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
        place.Dispose();
        startLine?.Dispose();
        box.Dispose();
        wheel.Dispose();
    }

    /// <summary>Draws the place and all cars.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="drive">The place and the cars.</param>
    /// <param name="playerColor">The color of the player's car when it drives alone.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public void Draw(Frame frame, Drive drive, Color playerColor, float blend)
    {
        frame.UseLight(light);
        frame.Draw(new MeshInstance(place, white));

        if (startLine is not null)
        {
            frame.Draw(new MeshInstance(startLine, white));
        }

        if (drive.Race is null)
        {
            DrawCar(frame, drive.Car, playerColor, blend);
            return;
        }

        foreach (Racer racer in drive.Race.Racers)
        {
            DrawCar(frame, racer.Car, racer.Color, blend);
        }
    }

    private void DrawCar(Frame frame, Car car, Color color, float blend)
    {
        Vector3 position = Vector3.Lerp(car.PreviousPosition, car.Body.Position, blend);
        Quaternion rotation = Quaternion.Slerp(car.PreviousRotation, car.Body.Rotation, blend);

        foreach (CarBox part in look.CarBoxes)
        {
            frame.Draw(new MeshInstance(box, white)
            {
                Position = position + Vector3.Transform(new Vector3(0f, part.Up, part.Back), rotation),
                Rotation = rotation,
                Scale = new Vector3(part.Width, part.Height, part.Length),
                Tint = part.Color ?? color,
            });
        }

        foreach (Wheel drawnWheel in car.Wheels)
        {
            Quaternion turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.Atan(drawnWheel.Turn));
            Quaternion rolled = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -drawnWheel.RolledAngle);
            frame.Draw(new MeshInstance(wheel, white)
            {
                Position = position + Vector3.Transform(drawnWheel.PlaceInCar, rotation),
                Rotation = rotation * turned * rolled,
            });
        }
    }

    private static MeshData CreatePlaceMesh(IDrivingPlace drivingPlace, GameFiles files)
    {
        return drivingPlace switch
        {
            Track track => LandMesh.Create(track.Land, files.Roads.Surfaces),
            TestArea area => AreaMesh.Create(area.Triangles, files.Look),
            _ => throw new ArgumentException("This kind of place has no picture.", nameof(drivingPlace)),
        };
    }

    private static Light CreateLight(LightLook look)
    {
        return new Light
        {
            // The file says where the light is, and the engine wants to know where it goes.
            Direction = -new Vector3(look.Right, look.Up, look.Near),
            Color = look.Color,
            Strength = look.Strength,
            AmbientColor = look.AmbientColor,
            AmbientStrength = look.AmbientStrength,
            ShadowDistance = look.ShadowDistance,
        };
    }
}
