// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Cartoons of the library in a 3D world: a floor, somebody with joints, a chest with two pieces, and a tree that is one picture.</summary>
internal sealed class PictureKindsGame(GameStart start) : Game
{
    private const string Baker = "pictures/cartoon-baker/cartoon-baker.json";
    private const string BakerMovements = "pictures/cartoon-baker/movements.json";

    private readonly Vector3 bakerPlace = Vector3.Zero;
    private readonly Vector3 chestPlace = new(1.8f, 0f, 0f);
    private readonly Vector3 treePlace = new(-2f, 0f, -0.5f);
    private readonly Camera view = new() { View = CameraView.Perspective, FieldOfView = MathF.PI / 7f };

    private JointedActor? baker;
    private PicturePieces? chest;
    private SpriteSheet? tree;
    private Texture? boards;
    private Mesh? floor;

    protected override void Load(GameDevices devices)
    {
        view.LookFrom(new Vector3(0f, 4f, 9f), new Vector3(0f, 0.9f, 0f));
        JointedFigure figure = JointedFigure.Load(start.Data, Baker, BakerMovements, devices.Graphics);
        baker = new JointedActor(figure, "stand", bakerPlace, Vector2.UnitY, height: 2f);
        chest = PicturePieces.Load(start.Data, "pictures/cartoon-chest/cartoon-chest.json", devices.Graphics, TextureFilter.Smooth);
        tree = new SpriteSheet(devices.Graphics.CreateTexture(Image.Load(start.Data, "pictures/cartoon-tree/cartoon-tree.png")), pixelsPerUnit: 64f);
        boards = devices.Graphics.CreateTexture(Image.Load(start.Data, "pictures/cartoon-boards/cartoon-boards.png"), smallerCopies: 4);
        floor = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(2f, 0.1f, 2f)));
    }

    protected override void Update(StepTime time, InputState input)
    {
        baker!.Step(bakerPlace, Vector2.UnitY, time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.25f, 0.2f, 0.2f));
        frame.UseCamera(view);

        for (int column = -2; column <= 2; column++)
        {
            for (int row = -1; row <= 1; row++)
            {
                frame.Draw(new MeshInstance(floor!, boards!) { Position = new Vector3(column * 2f, -0.05f, row * 2f) });
            }
        }

        frame.Draw(Sprite.CreateStanding(tree!, treePlace, height: 2.6f, view, frame.ScreenSize));
        frame.Draw(Sprite.CreateStanding(chest!.Sheet, chestPlace, height: 1f, view, frame.ScreenSize, chest.GetRegion("open")));
        baker!.Draw(frame, frame.Blend, bakerPlace, view);
    }
}
