// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Lets it rain and snow with the real graphics card, on a floor with and without a roof.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class WeatherDrawingTests : DrawingTest
{
    private static readonly ScreenSize Large = new(240, 160);

    private readonly ImageRenderer large;
    private readonly Mesh floor;
    private readonly Mesh roof;
    private readonly Material stone;

    public WeatherDrawingTests(GraphicsCard graphicsCard)
        : base(graphicsCard)
    {
        large = CreateRenderer(Large, hasSmoothEdges: true);
        floor = Device.CreateMesh(MeshData.CreateBox(new Vector3(60f, 1f, 60f)));
        roof = Device.CreateMesh(MeshData.CreateBox(new Vector3(100f, 0.4f, 100f)));
        stone = new Material { Color = Gray, Roughness = 0.8f };
    }

    public override void Dispose()
    {
        roof.Dispose();
        floor.Dispose();
        large.Dispose();
        base.Dispose();
    }

    public static TheoryData<FallingKind, bool> KindsAndLights()
    {
        TheoryData<FallingKind, bool> data = [];

        foreach (FallingKind kind in Enum.GetValues<FallingKind>())
        {
            data.Add(kind, false);
            data.Add(kind, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(KindsAndLights))]
    public void NothingFallsUnderARoofAndTheGroundStaysAsItWas(FallingKind kind, bool hasBrightLight)
    {
        Weather weather = CreateHeavy(kind);

        Assert.Equal(0, CountChanges(DrawWorld(null, hasRoof: true, hasBrightLight), DrawWorld(weather, hasRoof: true, hasBrightLight)));
        int inTheOpen = CountChanges(DrawWorld(null, hasRoof: false, hasBrightLight), DrawWorld(CreateHeavy(kind), hasRoof: false, hasBrightLight));
        Assert.True(inTheOpen > 5000, $"Only {inTheOpen} pixels changed in the open.");
    }

    [Theory]
    [InlineData(FallingKind.Rain)]
    [InlineData(FallingKind.Hail)]
    [InlineData(FallingKind.Snow)]
    [InlineData(FallingKind.Ash)]
    public void OneSeesWhatFalls(FallingKind kind)
    {
        // Nothing gets wet or white here, so only what is in the air changes the picture.
        Weather weather = new() { Kind = kind, Amount = 1f, MostWetness = 0f, MostCover = 0f, Size = 2f };
        weather.Step(1f);

        int changed = CountChanges(DrawWorld(null), DrawWorld(weather));
        Assert.InRange(changed, 60, Large.Width * Large.Height / 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ADryWorldWithoutSnowLooksAsBefore(bool hasBrightLight)
    {
        Weather weather = new();
        weather.Step(1f);

        Assert.Equal(DrawWorld(null, hasBrightLight: hasBrightLight).Pixels.ToArray(), DrawWorld(weather, hasBrightLight: hasBrightLight).Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WetGroundIsDarkerAndSnowIsBrighter(bool hasMaterial)
    {
        float dry = FindFloorLight(DrawWorld(null, hasMaterial: hasMaterial));
        float wet = FindFloorLight(DrawWorld(new Weather { Wetness = 0.4f, Puddles = 0f }, hasMaterial: hasMaterial));
        float white = FindFloorLight(DrawWorld(new Weather { SnowCover = 1f }, hasMaterial: hasMaterial));

        Assert.True(wet < dry * 0.95f, $"Dry is {dry}, and wet is {wet}.");
        Assert.True(white > dry * 1.1f, $"Dry is {dry}, and white is {white}.");
    }

    [Fact]
    public void TheSameStepsGiveTheSamePicture()
    {
        Assert.Equal(DrawWorld(CreateHeavy(FallingKind.Rain)).Pixels.ToArray(), DrawWorld(CreateHeavy(FallingKind.Rain)).Pixels.ToArray());
        Assert.NotEqual(DrawWorld(CreateHeavy(FallingKind.Rain)).Pixels.ToArray(), DrawWorld(CreateHeavy(FallingKind.Rain, chance: 5)).Pixels.ToArray());
    }

    [Fact]
    public void ALoadedWorldLooksLikeTheSavedOne()
    {
        Weather played = new() { Kind = FallingKind.Snow, Amount = 1f, SecondsToCover = 4f, Wetness = 0.8f };
        played.Step(2f);
        played.Amount = 0f;
        Weather loaded = new() { Wetness = played.Wetness, SnowCover = played.SnowCover };

        Assert.True(played.SnowCover > 0.1f);
        Assert.Equal(DrawWorld(Rest(played)).Pixels.ToArray(), DrawWorld(loaded).Pixels.ToArray());
    }

    [Fact]
    public void AFlatViewHasNoWeather()
    {
        StartFrame();
        DrawSprite(Red, Vector3.Zero, 30f);
        Image before = Draw();
        StartFrame();
        Frame.UseWeather(CreateHeavy(FallingKind.Rain));
        DrawSprite(Red, Vector3.Zero, 30f);

        Assert.Equal(before.Pixels.ToArray(), Draw().Pixels.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HeavyRainMakesNoGarbage(bool hasBrightLight)
    {
        long pictureAlone = MeasureGarbage();
        Weather weather = CreateHeavy(FallingKind.Rain);
        weather.MirrorArea = new PuddleArea(new Vector2(-30f), new Vector2(30f), Height: 0f);
        PrepareWorld(weather, hasRoof: false, hasBrightLight, hasMaterial: true);

        Assert.Equal(pictureAlone, MeasureGarbage());
    }

    private static Weather CreateHeavy(FallingKind kind, int chance = 0)
    {
        // All of it falls near enough that the picture of the roofs reaches there.
        Weather weather = new() { Kind = kind, Amount = 1f, Reach = 10f, Chance = chance, SecondsToWet = 1f, SecondsToCover = 1f, Wind = new Wind { Speed = 3f } };

        for (int step = 0; step < 90; step++)
        {
            weather.Wind.Step(1f / 60f);
            weather.Step(1f / 60f);
        }

        return weather;
    }

    /// <summary>A step without time, after which nothing is on its way from the state before.</summary>
    private static Weather Rest(Weather weather)
    {
        weather.Wetness = weather.Wetness;
        weather.SnowCover = weather.SnowCover;
        return weather;
    }

    private Image DrawWorld(Weather? weather, bool hasRoof = false, bool hasBrightLight = false, bool hasMaterial = true)
    {
        PrepareWorld(weather, hasRoof, hasBrightLight, hasMaterial);
        return large.Draw(Frame);
    }

    private void PrepareWorld(Weather? weather, bool hasRoof, bool hasBrightLight, bool hasMaterial)
    {
        Frame.Begin(blend: 1f, Large);
        Camera camera = new() { View = CameraView.Perspective };
        camera.LookFrom(new Vector3(0f, 2f, 6f), new Vector3(0f, 0.6f, 0f));
        Frame.UseCamera(camera);
        Frame.Clear(CreateGray(0.2f));
        Frame.UseLight(new Light { Direction = new Vector3(0.3f, -1f, -0.4f) });

        if (hasBrightLight)
        {
            Frame.UseBrightLight(new BrightLight());
        }

        if (weather is not null)
        {
            Frame.UseWeather(weather);
        }

        Vector3 place = new(0f, -0.5f, 0f);
        Frame.Draw(hasMaterial
            ? new MeshInstance(floor, stone) { Position = place }
            : new MeshInstance(floor, White.Texture) { Position = place, Tint = Gray });

        if (hasRoof)
        {
            Frame.Draw(new MeshInstance(roof, White.Texture) { Position = new Vector3(0f, 6f, 0f) });
        }
    }

    private static int CountChanges(Image one, Image other)
    {
        int count = 0;

        for (int y = 0; y < one.Height; y++)
        {
            for (int x = 0; x < one.Width; x++)
            {
                count += one.GetPixel(x, y) != other.GetPixel(x, y) ? 1 : 0;
            }
        }

        return count;
    }

    private static float FindFloorLight(Image picture)
    {
        float sum = 0f;
        int first = picture.Height * 3 / 4;

        for (int y = first; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                sum += picture.GetPixel(x, y).Green;
            }
        }

        return sum / (picture.Width * (picture.Height - first));
    }
}
