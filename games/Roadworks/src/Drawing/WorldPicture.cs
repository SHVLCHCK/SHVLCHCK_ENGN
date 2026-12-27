// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.Roadworks.Drawing;

/// <summary>The meshes of the test area and of the car, made from what the data files say.</summary>
internal sealed class WorldPicture : IDisposable
{
    private readonly LookFile look;
    private readonly Texture white;
    private readonly Mesh area;
    private readonly Mesh box;
    private readonly Mesh wheel;
    private readonly Light light;

    public WorldPicture(GraphicsDevice graphics, Texture white, TestDrive drive, GameFiles files)
    {
        this.white = white;
        look = files.Look;
        area = graphics.CreateMesh(AreaMesh.Create(drive.Area.Triangles, look));
        box = graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
        wheel = graphics.CreateMesh(WheelMesh.Create(files.Car.Wheels.Radius, look.Wheels));
        light = CreateLight(look.Light);
    }

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
        area.Dispose();
        box.Dispose();
        wheel.Dispose();
    }

    public void Draw(Frame frame, Car car, float blend)
    {
        frame.UseLight(light);
        frame.Draw(new MeshInstance(area, white));

        Vector3 position = Vector3.Lerp(car.PreviousPosition, car.Body.Position, blend);
        Quaternion rotation = Quaternion.Slerp(car.PreviousRotation, car.Body.Rotation, blend);

        foreach (CarBox part in look.CarBoxes)
        {
            frame.Draw(new MeshInstance(box, white)
            {
                Position = position + Vector3.Transform(new Vector3(0f, part.Up, part.Back), rotation),
                Rotation = rotation,
                Scale = new Vector3(part.Width, part.Height, part.Length),
                Tint = part.Color,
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
