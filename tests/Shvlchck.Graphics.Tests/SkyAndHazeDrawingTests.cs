// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Platform;
using static Shvlchck.Graphics.Tests.PictureAssert;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws skies and hazes with the real graphics card, and looks at single pixels.</summary>
/// <remarks>
/// The camera is at 0,0,0 and looks along negative Z. A wall fills the picture, so its middle is as far away as the test says.
/// </remarks>
[Collection(GraphicsCard.CollectionName)]
public sealed class SkyAndHazeDrawingTests : IDisposable
{
    private const int Size = 32;
    private const int Middle = Size / 2;

    private static readonly Color Red = new(1f, 0f, 0f);
    private static readonly Color Green = new(0f, 1f, 0f);
    private static readonly Color Blue = new(0f, 0f, 1f);

    private readonly GraphicsDevice device;
    private readonly ImageRenderer renderer;
    private readonly Frame frame;
    private readonly Texture white;
    private readonly Mesh wall;

    private readonly Sky sky = new() { TopColor = Blue, HorizonColor = Color.White, GroundColor = Green, HorizonDegrees = 10f };

    public SkyAndHazeDrawingTests(GraphicsCard graphicsCard)
    {
        device = graphicsCard.Device;
        renderer = new ImageRenderer(device, new ScreenSize(Size, Size));
        frame = new Frame(device);
        white = device.CreateTexture(TestImages.CreatePlain(1, 1, Color.White));
        wall = device.CreateMesh(MeshData.CreateBox(new Vector3(1000f, 1000f, 2f)));
        StartFrame();
    }

    public void Dispose()
    {
        wall.Dispose();
        white.Dispose();
        renderer.Dispose();
    }

    [Theory]
    [InlineData(90f, 0f, 0f, 1f)]
    [InlineData(-90f, 0f, 1f, 0f)]
    [InlineData(0f, 1f, 1f, 1f)]
    [InlineData(10f, 0.5f, 0.5f, 1f)]
    [InlineData(20f, 0.25f, 0.25f, 1f)]
    [InlineData(-10f, 0.5f, 1f, 0.5f)]
    public void TheSkyHasAColorForEachHeight(float degreesUp, float red, float green, float blue)
    {
        UseCamera(degreesUp);
        frame.UseSky(sky);

        // The two middle pixels are a little above and below the middle, so the answer is between them.
        Image picture = renderer.Draw(frame);
        Color above = picture.GetPixel(Middle, Middle - 1);
        Color below = picture.GetPixel(Middle, Middle);
        Color middle = new((above.Red + below.Red) / 2f, (above.Green + below.Green) / 2f, (above.Blue + below.Blue) / 2f);
        Assert.Equal(red, middle.Red, 0.08f);
        Assert.Equal(green, middle.Green, 0.08f);
        Assert.Equal(blue, middle.Blue, 0.08f);
        Assert.Equal(1f, above.Alpha);
    }

    [Fact]
    public void TheTopOfThePictureShowsTheHigherPartOfTheSky()
    {
        frame.UseSky(sky);

        Image picture = renderer.Draw(frame);

        Assert.True(picture.GetPixel(Middle, 0).Red < picture.GetPixel(Middle, Middle - 4).Red);
        Assert.Equal(1f, picture.GetPixel(Middle, 0).Blue, 0.01f);
        Assert.Equal(1f, picture.GetPixel(Middle, Size - 1).Green, 0.01f);
        Assert.Equal(picture.GetPixel(0, 3).Red, picture.GetPixel(Size - 1, 3).Red, 0.01f);
    }

    [Fact]
    public void EverythingCoversTheSkyAndKeepsItsLight()
    {
        frame.UseSky(sky);
        DrawWall(50f, new Color(0.2f, 0.5f, 0.8f));
        frame.UseLight(new Light { Direction = -Vector3.UnitZ, Strength = 1f, AmbientStrength = 0f });

        AssertPlain(new Color(0.2f, 0.5f, 0.8f), renderer.Draw(frame));
    }

    [Fact]
    public void TheNextPictureHasNoSkyAndNoHazeUnlessTheGameAsksAgain()
    {
        frame.UseSky(sky);
        frame.UseHaze(new Haze { HalfDistance = 1f });
        renderer.Draw(frame);

        StartFrame();
        frame.Clear(Red);
        AssertPlain(Red, renderer.Draw(frame));

        StartFrame();
        DrawWall(50f, Red);
        AssertPlain(Red, renderer.Draw(frame));
    }

    [Theory]
    [InlineData(true, 20f, 1f)]
    [InlineData(true, 40f, 0.5f)]
    [InlineData(true, 60f, 0.25f)]
    [InlineData(false, 20f, 1f)]
    [InlineData(false, 40f, 0.5f)]
    [InlineData(false, 60f, 0.25f)]
    public void TheHazeHalvesAColorAgainAndAgain(bool isLit, float distance, float expectedShare)
    {
        frame.UseHaze(new Haze { Color = Blue, StartDistance = 20f, HalfDistance = 20f });
        frame.UseLight(new Light { Direction = -Vector3.UnitZ, Strength = 1f, AmbientStrength = 0f });
        DrawWall(distance, Red, isLit);

        AssertColor(new Color(expectedShare, 0f, 1f - expectedShare), renderer.Draw(frame), Middle, Middle);
    }

    [Fact]
    public void ASpriteAndASeeThroughMeshAreInTheHazeToo()
    {
        SpriteSheet sheet = new(white, pixelsPerUnit: 1f);
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 40f });
        frame.Draw(new Sprite(sheet) { Position = new Vector3(0f, 0f, -40f), Size = new Vector2(500f), Tint = Red });
        AssertColor(new Color(0.5f, 0f, 0.5f), renderer.Draw(frame), Middle, Middle);

        // Half of what is seen is the mesh in its haze, and the other half is the green behind it.
        StartFrame();
        frame.Clear(Green);
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 40f });
        DrawWall(40f, Red with { Alpha = 0.5f });
        AssertColor(new Color(0.25f, 0.5f, 0.25f), renderer.Draw(frame), Middle, Middle);
    }

    [Fact]
    public void AMeshCanStayOutOfTheHaze()
    {
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 1f });
        frame.Draw(new MeshInstance(wall, white) { Position = new Vector3(0f, 0f, -51f), Tint = Red, HasHaze = false });

        AssertPlain(Red, renderer.Draw(frame));
    }

    [Fact]
    public void AHazeWithoutAColorHasThatOfTheHorizonOrTheBackground()
    {
        frame.Clear(Green);
        frame.UseHaze(new Haze { HalfDistance = 0.1f });
        DrawWall(50f, Red);
        AssertPlain(Green, renderer.Draw(frame));

        StartFrame();
        frame.UseSky(sky);
        frame.UseHaze(new Haze { HalfDistance = 0.1f });
        DrawWall(50f, Red);
        AssertPlain(sky.HorizonColor, renderer.Draw(frame));
    }

    [Fact]
    public void AHazeCanLeaveFarThingsVisible()
    {
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 0.1f, MostHaze = 0.75f });
        DrawWall(50f, Red);

        AssertPlain(new Color(0.25f, 0f, 0.75f), renderer.Draw(frame));
    }

    [Fact]
    public void AFlatViewAndTheScreenHaveNoHaze()
    {
        SpriteSheet sheet = new(white, pixelsPerUnit: 1f);
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 0.1f });
        DrawWall(50f, Red);
        frame.DrawOnScreen(new Sprite(sheet) { Size = new Vector2(8f), Tint = Green });
        AssertColor(Green, renderer.Draw(frame), 0, 0);

        StartFrame();
        frame.UseCamera(new Camera { ViewHeight = 10f });
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 0.1f });
        DrawWall(50f, Red);
        AssertPlain(Red, renderer.Draw(frame));
    }

    /// <summary>Four samples need other pipelines, and a higher layer needs another pass.</summary>
    [Fact]
    public void SmoothEdgesAndLayersKeepTheSkyAndTheHaze()
    {
        using ImageRenderer smoothRenderer = new(device, new ScreenSize(Size, Size), new EdgeSmoothing(isWanted: true, new StringWriter()));
        frame.UseSky(sky);
        frame.UseHaze(new Haze { Color = Blue, HalfDistance = 40f });
        frame.Draw(new MeshInstance(wall, white) { Position = new Vector3(0f, -520f, -41f), Tint = Red, Layer = 1 });

        frame.Draw(new MeshInstance(wall, white) { Position = new Vector3(0f, -520f, -30f), Tint = Green });
        Image picture = smoothRenderer.Draw(frame);

        Assert.Equal(1f, picture.GetPixel(Middle, 0).Blue, 0.01f);
        Assert.True(picture.GetPixel(Middle, Size - 1).Red > 0.2f);
        Assert.True(picture.GetPixel(Middle, Size - 1).Blue > 0.4f);
    }

    private void StartFrame()
    {
        frame.Begin(blend: 1f, new ScreenSize(Size, Size));
        UseCamera(degreesUp: 0f);
    }

    /// <summary>Puts the camera at 0,0,0. It shows 60 degrees from bottom to top.</summary>
    private void UseCamera(float degreesUp)
    {
        const float FieldOfView = MathF.PI / 3f;
        Quaternion rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(degreesUp));
        frame.UseCamera(new Camera
        {
            View = CameraView.Perspective,
            FieldOfView = FieldOfView,
            Rotation = rotation,
            Target = Vector3.Transform(-Vector3.UnitZ, rotation) * 10f,
            ViewHeight = 20f * MathF.Tan(FieldOfView / 2f),
        });
    }

    /// <summary>Draws a wall whose front is at a distance.</summary>
    private void DrawWall(float distance, Color color, bool isLit = true)
    {
        frame.Draw(new MeshInstance(wall, white) { Position = new Vector3(0f, 0f, -distance - 1f), Tint = color, IsLit = isLit });
    }
}
