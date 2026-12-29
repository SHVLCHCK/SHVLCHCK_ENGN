// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws ground with marks, trodden grass and opened fog with the real graphics card.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class GroundMemoryDrawingTests : DrawingTest
{
    private const float StepSeconds = 1f / 60f;
    private static readonly ScreenSize Large = new(240, 160);

    private readonly ImageRenderer large;
    private readonly Mesh floor;
    private readonly Material earth;

    public GroundMemoryDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        large = CreateRenderer(Large, hasSmoothEdges: true);
        floor = Device.CreateMesh(MeshData.CreateBox(new Vector3(60f, 1f, 60f)));
        earth = new Material { Color = Gray, Roughness = 0.9f, Pattern = MaterialPattern.Soil, PatternSize = 0.3f, IsPatternInWorld = true };
    }

    public override void Dispose()
    {
        floor.Dispose();
        large.Dispose();
        base.Dispose();
    }

    /// <summary>Each way to draw the ground: with and without a material, dry and white, in plain colors and in bright light.</summary>
    public static TheoryData<bool, bool, bool> AllGrounds()
    {
        TheoryData<bool, bool, bool> data = [];

        for (int number = 0; number < 8; number++)
        {
            data.Add((number & 1) != 0, (number & 2) != 0, (number & 4) != 0);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllGrounds))]
    public void OneSeesAMarkOnlyWhereItIs(bool hasMaterial, bool isWhite, bool hasBrightLight)
    {
        World world = new(GroundMarks.InGround, hasMaterial, isWhite, hasBrightLight);
        Image clean = DrawWorld(world, memory: null);
        Image marked = DrawWorld(world, CreateMarks());

        (int inside, int outside) = CountChanges(clean, marked, mostDifference: 0.02f);
        Assert.True(inside > 150, $"Only {inside} pixels changed.");
        Assert.Equal(0, outside);
    }

    /// <summary>The same ground looks the same with a memory in which nothing is. Other shaders may round the last digit another way.</summary>
    [Theory]
    [MemberData(nameof(AllGrounds))]
    public void AnEmptyMemoryChangesNothing(bool hasMaterial, bool isWhite, bool hasBrightLight)
    {
        World world = new(GroundMarks.InGround, hasMaterial, isWhite, hasBrightLight) { HasGrass = true, HasFog = true };
        PictureAssert.AssertAlike(DrawWorld(world, memory: null), DrawWorld(world, new GroundMemory()), mostDifference: 1);
    }

    [Theory]
    [InlineData(GroundMarks.None, true)]
    [InlineData(GroundMarks.InSnow, false)]
    public void OtherMeshesShowNoMarks(GroundMarks marks, bool isWhite)
    {
        World world = new(marks, HasMaterial: true, isWhite, HasBrightLight: false);
        Assert.Equal(DrawWorld(world, memory: null).Pixels.ToArray(), DrawWorld(world, CreateMarks()).Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnHardGroundOnlyTheSnowShowsMarks(bool hasMaterial)
    {
        World world = new(GroundMarks.InSnow, hasMaterial, IsWhite: true, HasBrightLight: false);
        (int inside, int outside) = CountChanges(DrawWorld(world, memory: null), DrawWorld(world, CreateMarks()), mostDifference: 0.02f);

        Assert.True(inside > 150, $"Only {inside} pixels changed.");
        Assert.Equal(0, outside);
    }

    /// <summary>The camera stays, and only the square of the memory moves on. No mark may move or get softer.</summary>
    [Fact]
    public void MarksDoNotMoveWithTheSquare()
    {
        World world = new(GroundMarks.InGround, HasMaterial: false, IsWhite: false, HasBrightLight: false);
        GroundMemory memory = CreateMarks();
        Image before = DrawWorld(world, memory);

        for (int step = 1; step <= 6; step++)
        {
            memory.Follow(new Vector2(step * 0.41f, step * -0.33f));
            PictureAssert.AssertAlike(before, DrawWorld(world, memory), mostDifference: 1);
        }
    }

    [Fact]
    public void AMarkThatFilledUpIsGone()
    {
        World world = new(GroundMarks.InGround, HasMaterial: true, IsWhite: false, HasBrightLight: false);
        GroundMemory memory = CreateMarks();
        memory.SecondsToFill = 1f;
        Image fresh = DrawWorld(world, memory);

        for (int step = 0; step < 80; step++)
        {
            memory.Step(StepSeconds);
        }

        Image filled = DrawWorld(world, memory);
        Assert.True(CountChanges(fresh, filled, mostDifference: 0.02f).Inside > 150);
        PictureAssert.AssertAlike(DrawWorld(world, memory: null), filled, mostDifference: 1);
    }

    [Fact]
    public void AnotherMemoryShowsItsOwnMarks()
    {
        World world = new(GroundMarks.InGround, HasMaterial: true, IsWhite: false, HasBrightLight: false);
        Image marked = DrawWorld(world, CreateMarks());
        DrawWorld(world, new GroundMemory(reach: 5f));

        Assert.Equal(marked.Pixels.ToArray(), DrawWorld(world, CreateMarks()).Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TroddenGrassLiesDown(bool hasBrightLight)
    {
        World world = new(GroundMarks.None, HasMaterial: false, IsWhite: false, hasBrightLight) { HasGrass = true };
        GroundMemory memory = new();
        memory.Press(GroundPress.Round(new Vector2(-1f, 0f), new Vector2(1f, 0f), radius: 0.5f));

        (int inside, int outside) = CountChanges(DrawWorld(world, memory: null), DrawWorld(world, memory), mostDifference: 0.05f);
        Assert.True(inside > 1000, $"Only {inside} pixels changed.");
        Assert.True(outside < inside / 10, $"{outside} pixels changed far away.");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.8f)]
    public void FogOpensWhereSomebodyWalked(float lumps)
    {
        World world = new(GroundMarks.None, HasMaterial: false, IsWhite: false, HasBrightLight: false) { HasFog = true, Lumps = lumps };
        GroundMemory memory = new();
        memory.Stir(Vector2.Zero, Vector2.Zero, radius: 1f);
        Image closed = DrawWorld(world, memory: null);
        Image open = DrawWorld(world, memory);

        // The floor is darker than the fog.
        float before = closed.GetPixel(Large.Width / 2, Large.Height / 2).Green;
        float after = open.GetPixel(Large.Width / 2, Large.Height / 2).Green;
        Assert.True(after < before - 0.1f, $"It was {before}, and is {after}.");
        Assert.Equal(closed.GetPixel(5, Large.Height - 5).Green, open.GetPixel(5, Large.Height - 5).Green, 0.02f);
    }

    [Fact]
    public void AFlatViewShowsNoMarks()
    {
        StartFrame();
        Frame.Draw(new MeshInstance(floor, White.Texture) { Marks = GroundMarks.InGround });
        Image before = Draw();
        StartFrame();
        Frame.UseGroundMemory(CreateMarks());
        Frame.Draw(new MeshInstance(floor, White.Texture) { Marks = GroundMarks.InGround });

        Assert.Equal(before.Pixels.ToArray(), Draw().Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItMakesNoGarbage(bool hasBrightLight)
    {
        long pictureAlone = MeasureGarbage();
        GroundMemory memory = CreateMarks();
        memory.Stir(Vector2.Zero, Vector2.UnitX, radius: 1f);
        using GrassField field = CreateField();
        PrepareWorld(new World(GroundMarks.InGround, HasMaterial: true, IsWhite: true, hasBrightLight) { HasGrass = true, HasFog = true }, memory, field);

        Assert.Equal(pictureAlone, MeasureGarbage());
    }

    /// <summary>What a picture of this test shows.</summary>
    private readonly record struct World(GroundMarks Marks, bool HasMaterial, bool IsWhite, bool HasBrightLight)
    {
        public bool HasGrass { get; init; }

        public bool HasFog { get; init; }

        public float Lumps { get; init; }
    }

    /// <summary>A foot that is large enough for a small picture, and a wheel beside it. All of it is near the middle.</summary>
    private static GroundMemory CreateMarks()
    {
        GroundMemory memory = new();
        memory.Press(GroundPress.Foot(new Vector2(-0.4f, 0f), Vector2.UnitY, length: 0.8f, isLeft: true) with { Depth = 0.1f });
        memory.Press(GroundPress.Wheel(new Vector2(0.4f, -0.6f), new Vector2(0.4f, 0.6f), width: 0.3f) with { Depth = 0.1f });
        return memory;
    }

    private GrassField CreateField()
    {
        MeshVertex[] corners =
        [
            CreateCorner(-3f, -3f), CreateCorner(-3f, 3f), CreateCorner(3f, 3f), CreateCorner(3f, -3f),
        ];
        return Device.CreateGrassField(new MeshData(corners, [0, 1, 2, 0, 2, 3]), new GrassPlan { BladesPerUnit = 150f });

        static MeshVertex CreateCorner(float x, float z)
        {
            return new MeshVertex(new Vector3(x, 0f, z), Vector2.Zero, Color.White) { Normal = Vector3.UnitY };
        }
    }

    private Image DrawWorld(in World world, GroundMemory? memory)
    {
        using GrassField? field = world.HasGrass ? CreateField() : null;
        PrepareWorld(world, memory, field);
        return large.Draw(Frame);
    }

    private void PrepareWorld(in World world, GroundMemory? memory, GrassField? field)
    {
        Frame.Begin(blend: 1f, Large);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 3f, 3f), Vector3.Zero);
        Frame.UseCamera(camera);
        Frame.Clear(CreateGray(0.2f));
        Frame.UseLight(new Light { Direction = new Vector3(0.5f, -1f, -0.4f) });

        if (world.HasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        if (world.IsWhite)
        {
            Frame.UseWeather(new Weather { SnowCover = 1f });
        }

        if (world.HasFog)
        {
            Frame.UseGroundFog(new GroundFog { Color = Color.White, Top = 0.5f, FadeHeight = 0.5f, HalfDistance = 1f, Lumps = world.Lumps });
        }

        if (memory is not null)
        {
            Frame.UseGroundMemory(memory);
        }

        Vector3 place = new(0f, -0.5f, 0f);
        Frame.Draw(world.HasMaterial
            ? new MeshInstance(floor, earth) { Position = place, Marks = world.Marks }
            : new MeshInstance(floor, White.Texture) { Position = place, Tint = Gray, Marks = world.Marks });

        if (field is not null)
        {
            Frame.Draw(new Grass(field, new GrassLook { Height = 0.4f }));
        }
    }

    /// <summary>Counts the pixels that changed near the marks and those far away from them.</summary>
    private static (int Inside, int Outside) CountChanges(Image one, Image other, float mostDifference)
    {
        int inside = 0;
        int outside = 0;

        for (int y = 0; y < one.Height; y++)
        {
            for (int x = 0; x < one.Width; x++)
            {
                if (MathF.Abs(one.GetPixel(x, y).Green - other.GetPixel(x, y).Green) <= mostDifference)
                {
                    continue;
                }

                bool isNear = x > one.Width / 8 && x < one.Width * 7 / 8 && y > one.Height / 8 && y < one.Height * 7 / 8;
                inside += isNear ? 1 : 0;
                outside += isNear ? 0 : 1;
            }
        }

        return (inside, outside);
    }
}
