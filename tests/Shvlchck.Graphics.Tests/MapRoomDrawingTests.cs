// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.MapRooms;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws a room of a map and a model, seen from straight above. One tile is eight pixels.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MapRoomDrawingTests : DrawingTest
{
    private const int PixelsPerTile = 8;

    private readonly TemporaryFolder folder = new();
    private readonly PictureShelf pictures;

    public MapRoomDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        TestImages.CreatePlain(2, 2, Red).SavePng(folder.PathTo("red.png"));
        TestImages.CreatePlain(2, 2, Orange).SavePng(folder.PathTo("orange.png"));
        pictures = new PictureShelf(GameData.OpenFolder(folder.FullPath), Device);
    }

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    [Fact]
    public void ARoomShowsItsGroundAndItsWallsWhereTheMapHasThem()
    {
        using RoomMeshes room = new(RoomShapes.Build(MapDrawing.Read("###", "#.#", "###"), Look), pictures, Device);
        LookFromAbove(new Vector2(1.5f, 1.5f));

        room.Draw(Frame);

        Image picture = Draw();
        AssertColor(Red, picture, Middle, Middle);
        AssertColor(Orange, picture, Middle + PixelsPerTile, Middle);
        AssertColor(Orange, picture, Middle, Middle - PixelsPerTile);
        AssertColor(Gray, picture, Middle + (3 * PixelsPerTile), Middle);
    }

    [Fact]
    public void ARoomCanBeDrawnAwayFromItsPlace()
    {
        using RoomMeshes room = new(RoomShapes.Build(MapDrawing.Read("###", "#.#", "###"), Look), pictures, Device);
        LookFromAbove(new Vector2(1.5f, 1.5f));

        room.Draw(Frame, moved: new Vector3(1f, 0f, 0f));

        AssertColor(Red, Draw(), Middle + PixelsPerTile, Middle);
    }

    [Fact]
    public void AModelIsDrawnAtItsPlace()
    {
        ModelShelf models = new(CreateModels(), pictures, Device);
        using ModelMeshes crate = models.Create("crate");
        LookFromAbove(Vector2.Zero);

        crate.Draw(Frame, RoomShapes.ToWorld(new Vector2(2f, 0f)), Quaternion.Identity);

        Image picture = Draw();
        Color middle = picture.GetPixel(Middle + (2 * PixelsPerTile), Middle);
        Assert.True(middle.Red > middle.Blue, "There is no crate.");
        AssertColor(Gray, picture, Middle, Middle);
    }

    [Fact]
    public void AModelThatIsMissingIsNamedWithThoseThatThereAre()
    {
        ModelShelf models = new(CreateModels(), pictures, Device);

        ArgumentException mistake = Assert.Throws<ArgumentException>(() => models.Create("barrel"));

        Assert.Contains("There is no model 'barrel'. There are: crate.", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DrawingMakesNoGarbage()
    {
        using RoomMeshes room = new(RoomShapes.Build(MapDrawing.Read("###", "#.#", "###"), Look), pictures, Device);
        using ModelMeshes crate = new ModelShelf(CreateModels(), pictures, Device).Create("crate");

        GarbageCheck.AssertMakesNone(() =>
        {
            Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
            room.Draw(Frame);
            crate.Draw(Frame, Vector3.Zero, Quaternion.Identity);
        });
    }

    private static RoomLook Look { get; } = new()
    {
        WallHeight = 1f,
        FrontWallHeight = 1f,
        Pictures = new RoomPictures { Ground = "red.png", Sides = "orange.png", Top = "orange.png" },
        TilesPerPicture = 1f,
        Corners = new RoomCorners { Darkness = 0f, Reach = 0.3f, DarknessOutside = 0f },
        Edges = new RoomEdges { Width = 0f, DarknessInside = 0f },
        Kinds = new Dictionary<string, RoomKind>(),
    };

    private static ModelsFile CreateModels()
    {
        ModelPiece box = new() { Shape = PieceShape.Box, At = [0f, 0f, 0f], Size = [1f, 1f, 1f], Color = Red };
        return new ModelsFile
        {
            LineColor = Color.Black, Line = 0.02f, TilesPerPicture = 1f, Models = new Dictionary<string, PieceModel> { ["crate"] = new() { Pieces = [box] } },
        };
    }

    private void LookFromAbove(Vector2 place)
    {
        Frame.Clear(Gray);
        Frame.UseCamera(new Camera
        {
            Target = RoomShapes.ToWorld(place),
            ViewHeight = (float)Size / PixelsPerTile,
            View = CameraView.Flat,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f),
        });
        Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 1f, HasShadows = false });
    }
}
