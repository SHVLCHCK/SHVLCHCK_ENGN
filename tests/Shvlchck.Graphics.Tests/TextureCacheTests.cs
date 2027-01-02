// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

public sealed class TextureCacheTests : IDisposable
{
    /// <summary>A picture of 500 by 500 pixels takes a million bytes without smaller copies.</summary>
    private const int Side = 500;

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(30);

    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-cache-").FullName;
    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly GameData data;

    public TextureCacheTests()
    {
        byte[] picture = new Image(Side, Side).ToPng();

        for (int number = 1; number <= 6; number++)
        {
            File.WriteAllBytes(Path.Combine(folder, $"{number}.png"), picture);
        }

        File.WriteAllText(Path.Combine(folder, "broken.jpg"), "no picture");
        data = GameData.OpenFolder(folder);
    }

    public void Dispose()
    {
        ((IDisposable)graphics).Dispose();
        data.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void APictureIsThereAMomentAfterTheGameAsked()
    {
        using TextureCache cache = new(graphics, data);

        Assert.Null(cache.Find("1.png"));
        Assert.True(cache.IsLoading);

        WaitFor(cache, () => cache.Find("1.png") is not null);

        Assert.False(cache.IsLoading);
        Assert.Equal(Side, cache.Find("1.png")!.Width);
        Assert.Equal(3, cache.Find("1.png")!.SmallerCopies);
        Assert.Equal(1, cache.Count);
        Assert.Same(cache.Find("1.png"), cache.Find("1.png"));
    }

    [Fact]
    public void AGameCanWaitForAllPictures()
    {
        using TextureCache cache = new(graphics, data);

        for (int number = 1; number <= 6; number++)
        {
            cache.Find($"{number}.png");
        }

        cache.FinishLoading();

        Assert.Equal(6, cache.Count);
        Assert.NotNull(cache.Find("6.png"));
    }

    [Fact]
    public void WithoutAPlayerAPictureIsThereAtOnce()
    {
        graphics.WaitsForPictures = true;
        using TextureCache cache = new(graphics, data);

        Assert.NotNull(cache.Find("1.png"));
    }

    [Fact]
    public void ThePicturesThatWereNotNeededForTheLongestTimeAreFreed()
    {
        using TextureCache cache = new(graphics, data, new TextureCacheSettings { MostMegabytes = 2, SmallerCopies = 0 });
        graphics.WaitsForPictures = true;
        Texture first = cache.Find("1.png")!;
        cache.Update();
        Texture second = cache.Find("2.png")!;
        cache.Update();
        Assert.Equal(2f, cache.Megabytes);

        for (int step = 0; step < 100; step++)
        {
            cache.Find("3.png");
            cache.Update();
        }

        Assert.True(first.IsFreed);
        Assert.False(second.IsFreed);
        Assert.Equal(2, cache.Count);
        Assert.Equal(2f, cache.Megabytes);
        Assert.False(cache.Find("1.png")!.IsFreed);
    }

    /// <summary>Otherwise a page with too many pictures would load them again and again.</summary>
    [Fact]
    public void WhatIsOnTheScreenStaysAlsoAboveTheLimit()
    {
        using TextureCache cache = new(graphics, data, new TextureCacheSettings { MostMegabytes = 2, SmallerCopies = 0 });
        graphics.WaitsForPictures = true;

        for (int step = 0; step < 100; step++)
        {
            for (int number = 1; number <= 5; number++)
            {
                Assert.False(cache.Find($"{number}.png")!.IsFreed);
            }

            cache.Update();
        }

        Assert.Equal(5, cache.Count);
    }

    [Theory]
    [InlineData("broken.jpg", "broken.jpg")]
    [InlineData("nobody.png", "nobody.png")]
    public void AMistakeInAPictureIsThrownByTheGamesOwnThread(string name, string expected)
    {
        using TextureCache cache = new(graphics, data);
        cache.Find(name);

        ShvlchckException error = Assert.Throws<ShvlchckException>(() => WaitFor(cache, () => false));

        Assert.Contains(expected, error.Message);
        Assert.False(cache.IsLoading);
    }

    [Fact]
    public void AfterTheEndAllPicturesAreFreed()
    {
        TextureCache cache = new(graphics, data);
        cache.Find("1.png");
        cache.FinishLoading();
        Texture texture = cache.Find("1.png")!;
        cache.Find("2.png");
        cache.Update();

        cache.Dispose();
        cache.Dispose();

        Assert.True(texture.IsFreed);
        Assert.Equal(0, cache.Count);
        Assert.Throws<ObjectDisposedException>(() => cache.Find("1.png"));
    }

    [Fact]
    public void ImpossibleSettingsAreRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextureCache(graphics, data, new TextureCacheSettings { MostMegabytes = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextureCache(graphics, data, new TextureCacheSettings { SmallerCopies = -1 }));
    }

    private static void WaitFor(TextureCache cache, Func<bool> isDone)
    {
        long start = Environment.TickCount64;

        while (!isDone())
        {
            Assert.True(Environment.TickCount64 - start < LongestWait.TotalMilliseconds, "The picture never came.");
            cache.Update();
            Thread.Sleep(1);
        }
    }
}
