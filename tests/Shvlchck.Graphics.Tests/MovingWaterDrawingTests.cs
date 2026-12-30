// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws the sea, rivers and the light under water with the real graphics card, and compares them with what the code works out.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class MovingWaterDrawingTests : DrawingTest
{
    /// <summary>Straight down.</summary>
    private const float Down = -MathF.PI / 2f;

    private static readonly SeaWaves Waves = SeaWaves.CreateWind(length: 46f, height: 6f, steepness: 0.9f, degrees: 30f);

    private readonly Mesh surface;

    public MovingWaterDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        surface = Device.CreateMesh(CreateLevel(halfSize: 200f));
    }

    public override void Dispose()
    {
        surface.Dispose();
        base.Dispose();
    }

    /// <summary>
    /// Little plates float a bit above the height that the code gives, and others a bit below it. From above, one sees the first ones and
    /// not the second ones, so the water that is drawn is between them.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheDrawnSeaIsAsHighAsTheCodeSays(bool hasBrightLight, bool hasSmoothEdges)
    {
        const float Near = 0.25f;

        foreach (float seconds in (ReadOnlySpan<float>)[0f, 3.7f, 1234.5f])
        {
            Assert.Equal(25, CountPlates(Near));
            Assert.Equal(0, CountPlates(-Near));

            int CountPlates(float above)
            {
                StartWaterFrame(Down, hasBrightLight);
                Frame.Draw(new Sea(Waves, CreateDark()) { Seconds = seconds, Height = 2f });

                for (int index = 0; index < 25; index++)
                {
                    Vector2 place = GetPlatePlace(index);
                    WaterPoint point = Waves.FindPoint(place, seconds);
                    Frame.Draw(new MeshInstance(Box, White.Texture)
                    {
                        Position = new Vector3(place.X, 2f + point.Height + above, place.Y),
                        Rotation = FindRotationTo(point.Normal),
                        Scale = new Vector3(0.13f, 0.001f, 0.13f),
                        Tint = Red,
                    });
                }

                Image picture = Draw(hasSmoothEdges);
                int count = 0;

                for (int index = 0; index < 25; index++)
                {
                    Vector2 place = GetPlatePlace(index);
                    Vector2 pixel = FindOnPicture(new Vector3(place.X, 2f + Waves.FindPoint(place, seconds).Height + above, place.Y));
                    count += picture.GetPixel((int)pixel.X, (int)pixel.Y).Red > 0.25f ? 1 : 0;
                }

                return count;
            }
        }
    }

    /// <summary>The sea goes on to the horizon and gets the color of the sky there, so there is no edge between the two.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheSeaReachesTheHorizon(bool hasBrightLight)
    {
        StartWaterFrame(pitch: 0f, hasBrightLight);
        Frame.UseSky(new Sky { TopColor = Red, HorizonColor = Red });
        Frame.Draw(new Sea(SeaWaves.CreateWind(10f, 0.1f), CreateDark()) { Height = -20f });

        Image picture = Draw();

        for (int x = 0; x < Size; x++)
        {
            Assert.True(picture.GetPixel(x, Middle - 3).Red > 0.9f);
            Assert.True(picture.GetPixel(x, Middle + 14).Red < 0.35f, $"At {x}, the sea is {picture.GetPixel(x, Middle + 14)}.");

            for (int y = Middle; y < Middle + 14; y++)
            {
                Assert.True(picture.GetPixel(x, y + 1).Red <= picture.GetPixel(x, y).Red + 0.01f, $"The sky begins again at {x}, {y}.");
            }
        }
    }

    /// <summary>A sea and water with something new in it must not change how other water is drawn.</summary>
    [Fact]
    public void WaterWithoutAnythingNewIsTheSameBesideASea()
    {
        byte[] alone = DrawStill(hasSeaOnAnotherLayer: false);

        Assert.Equal(alone, DrawStill(hasSeaOnAnotherLayer: true));

        byte[] DrawStill(bool hasSeaOnAnotherLayer)
        {
            StartWaterFrame(pitch: -0.5f);

            if (hasSeaOnAnotherLayer)
            {
                Frame.Draw(new Sea(Waves, new WaterLook()) { Height = -1000f, Layer = -1 });
            }

            // The ground hides the sea completely.
            DrawPlate(new Vector3(0f, -9f, 0f), halfSize: 600f);
            DrawBox(Orange, new Vector3(3f, -4f, 2f));
            Frame.Draw(new Water(surface, new WaterLook()) { Seconds = 2f });
            return Draw().Pixels.ToArray();
        }
    }

    /// <summary>The net of light is on the ground only where the sun reaches it, and it is weaker the deeper it is.</summary>
    [Fact]
    public void LightMovesOverTheGroundAndGetsWeakerWithTheDepth()
    {
        float shallow = MeasureUnevenness(depth: 6f, patterns: 1f, hasShadow: false);
        float deep = MeasureUnevenness(depth: 100f, patterns: 1f, hasShadow: false);

        Assert.Equal(0f, MeasureUnevenness(depth: 6f, patterns: 0f, hasShadow: false), 0.0005f);
        Assert.True(shallow > 0.01f, $"The light differs only by {shallow}.");
        Assert.True(deep < shallow * 0.6f, $"{deep} in the deep, and {shallow} where it is shallow.");
        Assert.True(MeasureUnevenness(depth: 6f, patterns: 1f, hasShadow: true) < shallow * 0.2f);
    }

    [Fact]
    public void TheLightUnderWaterMoves()
    {
        Assert.NotEqual(DrawPatterns(2f, 1f, false, seconds: 1f).Pixels.ToArray(), DrawPatterns(2f, 1f, false, seconds: 1.4f).Pixels.ToArray());
    }

    /// <summary>The ripples of a river begin again and again. When they do, nothing may jump.</summary>
    [Fact]
    public void ARiverFlowsWithoutAJump()
    {
        River river = new([new RiverPoint(new Vector3(-60f, 0f, 0f), 60f), new RiverPoint(new Vector3(60f, 0f, 0f), 60f)]) { Speed = 6f };
        using Mesh mesh = Device.CreateMesh(river.CreateSurface(cellSize: 2f));
        List<double> changes = [];
        byte[] before = DrawRiver(0f);

        for (int step = 1; step < 80; step++)
        {
            byte[] now = DrawRiver(step / 30f);
            changes.Add(before.Zip(now, (first, second) => Math.Abs(first - second)).Average());
            before = now;
        }

        Assert.True(changes.Min() > 0.05, $"It stands still. In one picture, it changes only by {changes.Min()}.");
        Assert.True(changes.Max() < changes.Average() * 2.0, $"It changes by {changes.Average()} in most pictures and by {changes.Max()} in one.");

        byte[] DrawRiver(float seconds)
        {
            StartWaterFrame(pitch: -0.7f);
            Frame.UseSky(new Sky());
            WaterLook look = new() { RippleSize = 6f, ShoreDepth = 0f };
            Frame.Draw(new Water(mesh, look) { River = river, Seconds = seconds });
            return Draw().Pixels.ToArray();
        }
    }

    [Fact]
    public void FoamIsWhiteBelowAFall()
    {
        River river = new(
            [
                new RiverPoint(new Vector3(-60f, 0f, 0f), 60f), new RiverPoint(new Vector3(0f, 0f, 0f), 60f) { Fall = 1f },
                new RiverPoint(new Vector3(60f, -1f, 0f), 60f),
            ]);
        using Mesh mesh = Device.CreateMesh(river.CreateSurface(cellSize: 1f));

        Assert.True(MeasureRed(foam: 1f, x: 3f) > MeasureRed(foam: 0f, x: 3f) + 0.2f);
        Assert.Equal(MeasureRed(foam: 0f, x: -20f), MeasureRed(foam: 1f, x: -20f), 0.05f);

        float MeasureRed(float foam, float x)
        {
            StartWaterFrame(Down);
            WaterLook look = CreateDark();
            look.Foam = foam;
            Frame.Draw(new Water(mesh, look) { River = river });
            Image picture = Draw();
            float sum = 0f;

            for (int z = -10; z < 10; z++)
            {
                Vector2 pixel = FindOnPicture(new Vector3(x, 0f, z));
                sum += picture.GetPixel((int)pixel.X, (int)pixel.Y).Red / 20f;
            }

            return sum;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASeaWorksWithGlowAndFromBelow(bool hasBrightLight)
    {
        foreach (float height in (ReadOnlySpan<float>)[-10f, 400f])
        {
            StartWaterFrame(pitch: -0.3f, hasBrightLight);
            Frame.UseSky(new Sky());
            Frame.UseEffects(new WorldEffects());
            DrawSprite(Red, new Vector3(0f, 8f, 0f), 8f, new Glow(1f, 1f));
            Frame.Draw(new Sea(Waves, new WaterLook()) { Height = height });

            Assert.True(Draw().Pixels.ToArray().Distinct().Count() > 10);
        }
    }

    /// <summary>Something that shines behind a wave must not shine through it.</summary>
    [Fact]
    public void TheSeaHidesTheGlowBelowIt()
    {
        byte[] without = DrawWithGlow(default);

        Assert.Equal(without, DrawWithGlow(new Glow(1f, 1f)));

        byte[] DrawWithGlow(Glow glow)
        {
            StartWaterFrame(pitch: -0.6f);
            Frame.UseEffects(new WorldEffects());
            Frame.Draw(new Sea(Waves, CreateDark()));
            DrawSprite(Red, new Vector3(0f, -30f, 0f), 12f, glow);
            return Draw().Pixels.ToArray();
        }
    }

    [Fact]
    public void AMovingSeaMakesNoGarbage()
    {
        StartWaterFrame(pitch: -0.4f);
        long picture = MeasureGarbage();
        StartWaterFrame(pitch: -0.4f);
        Frame.Draw(new Sea(Waves, new WaterLook { LightPatterns = 1f }) { Seconds = 4f });

        Assert.Equal(picture, MeasureGarbage());
    }

    [Fact]
    public void ImpossibleMovingWaterIsRefused()
    {
        WaterLook look = new();

        Assert.ThrowsAny<ArgumentException>(() => look.LightPatterns = 1.1f);
        Assert.ThrowsAny<ArgumentException>(() => look.Foam = -0.1f);
        Assert.ThrowsAny<ArgumentException>(() => DrawAndCheck(new Sea(Waves, look) { Height = float.NaN }));
        Assert.ThrowsAny<ArgumentException>(() => DrawAndCheck(new Sea(null!, look)));
        Assert.ThrowsAny<ArgumentException>(() => DrawAndCheck(new Sea(Waves, null!)));

        void DrawAndCheck(Sea sea)
        {
            StartWaterFrame(Down);
            Frame.Draw(sea);
            Frame.ThrowIfWrong();
        }
    }

    private static MeshData CreateLevel(float halfSize)
    {
        MeshVertex Corner(float x, float z)
        {
            return new MeshVertex(new Vector3(x * halfSize, 0f, z * halfSize), Vector2.Zero, Color.White);
        }

        return new MeshData([Corner(-1f, -1f), Corner(-1f, 1f), Corner(1f, 1f), Corner(1f, -1f)], [0, 1, 2, 0, 2, 3]);
    }

    /// <summary>Black water without foam that lets nothing through and mirrors nothing.</summary>
    private static WaterLook CreateDark()
    {
        return new WaterLook
        {
            DeepColor = Color.Black, CrestColor = Color.Black, ClearDistance = 0.001f, RippleStrength = 0f, Mirror = 0f, Glitter = 0f,
            ShoreDepth = 0f, Foam = 0f,
        };
    }

    /// <summary>Places in a grid that is not quite straight, so that they meet all parts of the waves.</summary>
    private static Vector2 GetPlatePlace(int index)
    {
        (int row, int column) = Math.DivRem(index, 5);
        return new Vector2(((column - 2) * 9.5f) + (row * 0.7f), ((row - 2) * 9.5f) - (column * 0.6f));
    }

    private static Quaternion FindRotationTo(Vector3 up)
    {
        Vector3 axis = Vector3.Cross(Vector3.UnitY, up);
        return axis.Length() < 0.0001f
            ? Quaternion.Identity
            : Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Acos(Math.Clamp(up.Y, -1f, 1f)));
    }

    /// <summary>Gives how much the light changes the brightness of a plain ground.</summary>
    private float MeasureUnevenness(float depth, float patterns, bool hasShadow)
    {
        Image picture = DrawPatterns(depth, patterns, hasShadow, seconds: 1f);
        Image without = DrawPatterns(depth, 0f, hasShadow, seconds: 1f);
        float sum = 0f;

        for (int y = 16; y < 48; y++)
        {
            for (int x = 16; x < 48; x++)
            {
                float before = without.GetPixel(x, y).Green;
                sum += MathF.Abs(picture.GetPixel(x, y).Green - before) / before;
            }
        }

        return sum / (32f * 32f);
    }

    private Image DrawPatterns(float depth, float patterns, bool hasShadow, float seconds)
    {
        StartWaterFrame(Down);
        Frame.UseLight(new Light { Direction = -Vector3.UnitY, ShadowDistance = 200f });
        DrawPlate(new Vector3(0f, -depth, 0f), halfSize: 120f);

        if (hasShadow)
        {
            // It is above the camera, so that only its shadow is in the picture.
            DrawPlate(new Vector3(0f, 120f, 0f), halfSize: 54f);
        }

        WaterLook look = new()
        {
            LightPatterns = patterns, RippleSize = 8f, RippleStrength = 1f, Mirror = 0f, Glitter = 0f, Bending = 0f, ShoreDepth = 0f, ClearDistance = 20f,
        };
        Frame.Draw(new Water(surface, look) { Seconds = seconds });
        return Draw();
    }

    private void DrawPlate(Vector3 top, float halfSize)
    {
        Frame.Draw(new MeshInstance(Box, White.Texture)
        {
            Position = top - new Vector3(0f, 0.06f, 0f), Scale = new Vector3(halfSize / 6f, 0.01f, halfSize / 6f), Tint = Gray,
        });
    }

    private void DrawBox(Color color, Vector3 position)
    {
        Frame.Draw(new MeshInstance(Box, White.Texture) { Position = position, Tint = color });
    }

    private void StartWaterFrame(float pitch, bool hasBrightLight = false)
    {
        Frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        Frame.UseCamera(new Camera
        {
            ViewHeight = Size,
            View = CameraView.Perspective,
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch),
        });

        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight { WhiteFrom = 1f, GlareStrength = 0f });
        }
    }

    private Vector2 FindOnPicture(Vector3 place)
    {
        Vector4 onPicture = Vector4.Transform(new Vector4(place, 1f), Frame.CameraPose.GetWorldToClip(aspectRatio: 1f));
        return new Vector2((onPicture.X / onPicture.W) + 1f, 1f - (onPicture.Y / onPicture.W)) * Middle;
    }
}
