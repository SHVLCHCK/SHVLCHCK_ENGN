// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A box that the mouse carries over a table.</summary>
internal sealed class CarryGame : Game
{
    private const float BoxSize = 1f;
    private const float HalfTable = 4f;

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(-60f)),
        ViewHeight = 10f,
    };

    private Mesh? box;
    private Texture? color;
    private Vector3 place;
    private Vector3 oldPlace;
    private bool isCarried;

    protected override void Load(GameDevices devices)
    {
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(BoxSize)));

        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, new Color(1f, 0.8f, 0.35f));
        color = devices.Graphics.CreateTexture(pixel);
    }

    protected override void Update(StepTime time, InputState input)
    {
        Vector3? pointed = input.MousePosition is Vector2 mouse ? camera.ScreenToGround(mouse, input.ScreenSize) : null;

        if (input.WasPressed("menu-click") && pointed is Vector3 start && Vector3.Distance(start, place) < BoxSize)
        {
            isCarried = true;
            oldPlace = place;
        }

        if (!isCarried)
        {
            return;
        }

        place = pointed ?? place;
        bool isOnTable = MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Z)) <= HalfTable;

        // Losing the focus lets go of the button too, so ask for it first.
        if (input.WasFocusLost || (input.WasReleased("menu-click") && !isOnTable))
        {
            place = oldPlace;
            isCarried = false;
        }
        else if (input.WasReleased("menu-click"))
        {
            isCarried = false;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.Draw(new MeshInstance(box!, color!) { Position = place });
    }

    protected override void ReportState(GameState state)
    {
        state.Add("place", new Vector2(place.X, place.Z));
        state.Add("isCarried", isCarried);
    }
}
