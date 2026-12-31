// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.MapRooms;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.Traps;
using Shvlchck.TrapViews;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the traps, seen from straight above. One tile is eight pixels, and the middle of the picture is the middle of the map.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class TrapViewDrawingTests : DrawingTest
{
    private const int PixelsPerTile = 8;
    private const float SecondsPerStep = 1f / 60f;

    private static readonly Color Blue = new(0f, 0f, 1f);
    private static readonly HitArea Blow = new(HitAreaShape.Circle, new Vector2(4f, 4f), Vector2.UnitX, 2f, 0f, 360f);

    private readonly TemporaryFolder folder = new();
    private readonly GameData data;
    private readonly PictureShelf pictures;

    public TrapViewDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        TestImages.CreatePlain(2, 2, Red).SavePng(folder.PathTo("red.png"));
        TestImages.CreatePlain(2, 2, Orange).SavePng(folder.PathTo("orange.png"));
        data = GameData.OpenFolder(folder.FullPath);
        pictures = new PictureShelf(data, Device);
        LookFromAbove();
    }

    public override void Dispose()
    {
        folder.Dispose();
        base.Dispose();
    }

    [Fact]
    public void AHoleOpensSoftlyAndIsDarkInItsMiddle()
    {
        DugHoleSettings settings = new() { Begins = "trapped", TilesInFront = 0f, TilesWide = 3f, MostAtOnce = 1, MostHeld = 1, Seconds = 10f };
        DugHoleLook look = new() { Rim = "orange.png", RimWidth = 0.5f, RimHeight = 0f, Inside = Red, SecondsToOpen = 1f };
        DugHoles holes = new(settings, CreateMap(), SecondsPerStep);
        Fighter digger = new Fight(60).Add(
            FightSide.Players, new FighterSettings { Health = 1, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f }, null, new Vector2(0.01f), new Vector2(4f, 4f));
        DugHolesPicture picture = new(look, holes.Reach, data, Device);
        Assert.NotNull(holes.Dig(digger));

        picture.Step(holes.All, seconds: 0.2f);
        picture.Draw(Frame, blend: 1f);
        Image small = Draw();

        for (int step = 0; step < 5; step++)
        {
            picture.Step(holes.All, seconds: 0.2f);
        }

        StartPicture();
        picture.Draw(Frame, blend: 1f);
        Image large = Draw();

        AssertColor(Gray, small, Middle + PixelsPerTile, Middle);
        Assert.NotEqual(Gray, large.GetPixel(Middle + PixelsPerTile, Middle));
        Assert.True(large.GetPixel(Middle, Middle).Red < 0.5f, "The middle is not dark.");
        AssertColor(Gray, large, Middle + (3 * PixelsPerTile), Middle);
    }

    [Fact]
    public void ASoftWallIsDrawnUntilItBreaks()
    {
        SoftWallLook look = new() { Picture = "red.png", Height = 1f, Inside = Red, Pieces = 4 };
        TileMap map = new(new TileShape[8, 8], [new TileMark("soft", 4, 4)]);
        SoftWalls walls = new(map, "soft", healthOfEach: 1);
        SoftWallsPicture picture = new(mostInARoom: 1, look, pictures, Device);
        picture.Enter(walls.Tiles);
        const int InWall = Middle + (PixelsPerTile / 2);

        picture.Draw(Frame, walls, glowsAt: null);
        AssertColor(Red, Draw(), InWall, Middle - (PixelsPerTile / 2));

        walls.Strike(Blow, damage: 1);
        picture.Step(1f);
        StartPicture();
        picture.Draw(Frame, walls, glowsAt: null);
        AssertColor(Gray, Draw(), InWall, Middle - (PixelsPerTile / 2));
    }

    [Fact]
    public void MoreSoftWallsThanPreparedAreExplained()
    {
        SoftWallLook look = new() { Picture = "red.png", Height = 1f, Inside = Red, Pieces = 4 };
        SoftWallsPicture picture = new(mostInARoom: 1, look, pictures, Device);

        ArgumentException mistake = Assert.Throws<ArgumentException>(() => picture.Enter([new TileMark("soft", 0, 0), new TileMark("soft", 1, 0)]));

        Assert.Contains("The room has 2 tiles that break, but only 1 were prepared.", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AWallIsSeenOnlyWhileItIsInTheRoomAndArrowsWarnBefore()
    {
        PushingWallSettings settings = new() { WarnSeconds = 1f, Tiles = 2, TilesPerSecond = 2f, StaysSeconds = 5f, TilesPerSecondBack = 2f };
        PushingWallLook look = new() { Height = 1f, Sides = "red.png", Top = "red.png", Arrows = Blue, ArrowsApart = 1f, ArrowSize = 0.9f };
        PushingWalls walls = new(settings, CreateMap(), SecondsPerStep);
        PushingWallsPicture picture = new(look, settings, CreateRoomLook(), rows: 6, pictures, Device);
        const int InFirstTile = Middle - (5 * PixelsPerTile / 2);

        Image rests = DrawWalls();
        walls.Begin(walls.Left);
        StepWalls(0.9f);
        Image warns = DrawWalls();
        StepWalls(1.5f);
        Image stays = DrawWalls();

        Assert.All(rests.Pixels.ToArray().Chunk(4), pixel => Assert.Equal(pixel[0], pixel[2]));
        Assert.Contains(warns.Pixels.ToArray().Chunk(4), pixel => pixel[2] > pixel[0] + 40);
        AssertColor(Red, stays, InFirstTile, Middle);

        void StepWalls(float seconds)
        {
            for (int step = 0; step < seconds / SecondsPerStep; step++)
            {
                walls.Step();
                walls.Settle(hasRoom: true);
            }
        }

        Image DrawWalls()
        {
            StartPicture();
            picture.DrawGround(Frame, walls, blend: 1f);
            picture.Draw(Frame, walls, blend: 1f);
            return Draw();
        }
    }

    [Fact]
    public void TheRingOfABellIsGoneAfterItDazedAndGrowsAgain()
    {
        StruckBellSettings settings = new() { NearTiles = 3f, TilesWide = 1f, SecondsBetween = 10f, Begins = "dazed" };
        StruckBellLook look = new() { Picture = "red.png", Height = 1f, TilesUp = 1f, SwingDegrees = 10f, Ring = Red, RingReady = Blue, RingWidth = 0.4f };
        StruckBell bell = new(new Vector2(4f, 4f), settings, SecondsPerStep);
        StruckBellPicture picture = new(look, settings, pictures, Device);
        const int OnRing = Middle + (int)(2.8f * PixelsPerTile);

        picture.DrawGround(Frame, bell, wouldDaze: false);
        AssertColor(Red, Draw(), OnRing, Middle);

        MovesFile moves = new() { Moves = new Dictionary<string, IReadOnlyList<MovePart>> { ["dazed"] = [new RestPart { Seconds = 1f }] } };
        FighterSettings boss = new() { Health = 1, WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false }, BeatenSeconds = 1f };
        bell.Strike(Blow, new Fight(60).Add(FightSide.Enemies, boss, moves, new Vector2(0.4f), new Vector2(5f, 4f)));
        Assert.True(bell.HasDazed);
        StartPicture();
        picture.DrawGround(Frame, bell, wouldDaze: false);
        AssertColor(Gray, Draw(), OnRing, Middle);
    }

    private static TileMap CreateMap()
    {
        return MapDrawing.Read("########", "#......#", "#......#", "#......#", "#......#", "#......#", "#......#", "########");
    }

    private static RoomLook CreateRoomLook()
    {
        return new RoomLook
        {
            WallHeight = 1f,
            FrontWallHeight = 1f,
            Pictures = new RoomPictures { Ground = "red.png", Sides = "orange.png", Top = "orange.png" },
            TilesPerPicture = 1f,
            Corners = new RoomCorners { Darkness = 0f, Reach = 0.3f, DarknessOutside = 0f },
            Edges = new RoomEdges { Width = 0f, DarknessInside = 0f },
            Kinds = new Dictionary<string, RoomKind>(),
        };
    }

    private void StartPicture()
    {
        StartFrame();
        LookFromAbove();
    }

    private void LookFromAbove()
    {
        Frame.Clear(Gray);
        Frame.UseCamera(new Camera
        {
            Target = RoomShapes.ToWorld(new Vector2(4f, 4f)),
            ViewHeight = (float)Size / PixelsPerTile,
            View = CameraView.Flat,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2f),
        });
        Frame.UseLight(new Light { Strength = 0f, AmbientStrength = 1f, HasShadows = false });
    }
}
