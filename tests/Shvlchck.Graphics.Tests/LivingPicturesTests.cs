// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Graphics.Tests;

public sealed class LivingPicturesTests : IDisposable
{
    private const string Looks =
        """
        "looks": {
          "sea": {
            "view": { "leastZoom": 1.05, "greatestZoom": 1.2, "speed": 1 },
            "ripple": { "form": "water", "strength": 0.01, "waves": 3, "speed": 0.5 },
            "glow": { "color": "#3399ff", "least": 0.1, "most": 0.3, "seconds": 4, "reach": 0.5 },
            "bits": { "form": "bubble", "way": "up", "color": "#ffffff", "count": 6, "size": 0.02, "speed": 0.1, "strength": 0.8 },
            "eyeColor": "#ff0000"
          },
          "still": {}
        },
        "shines": { "golden": { "color": "#ffdd88", "strength": 0.6, "width": 0.2, "seconds": 1.2, "secondsBetween": 6 } }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly Texture texture = FakeGraphics.CreateTexture();

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((LivingPicturesFile.Format.CreateSchema(), "schemas/living-pictures.schema.json"));
    }

    [Fact]
    public void APictureGetsWhatTheFileSays()
    {
        LivingPictures living = Load(Looks + """, "eyes": { "kraken": [ { "x": 0.4, "y": 0.3, "size": 0.02 } ] } """);
        living.Step(0.5f);
        living.Step(0.25f);

        LivingPicture kraken = living.Create("kraken", texture, new Vector2(4f, 3f), "sea", "golden");
        LivingPicture crab = living.Create("crab", texture, new Vector2(4f, 3f), "still");

        Assert.Equal(LivingRippleForm.Water, kraken.Look!.Ripple!.Form);
        Assert.Equal(6f, kraken.Shine!.SecondsBetween);
        Assert.Equal(0.4f, Assert.Single(kraken.Eyes!).X);
        Assert.Equal(0.75f, kraken.Seconds);
        Assert.Null(crab.Shine);
        Assert.Null(crab.Eyes);
    }

    [Fact]
    public void ANameAlwaysGivesTheSameSeedAndNeighborsGetOthers()
    {
        LivingPictures living = Load(Looks);
        float[] seeds = [.. Enumerable.Range(0, 400).Select(number => living.Create($"card-{number}", texture, Vector2.One, "sea").Seed)];

        Assert.Equal(seeds.Length, seeds.Distinct().Count());
        Assert.All(seeds, seed => Assert.InRange(seed, 0f, 1f));
        Assert.Equal(seeds[7], Load(Looks).Create("card-7", texture, Vector2.One, "still").Seed);
    }

    [Fact]
    public void CalmPicturesKnowIt()
    {
        LivingPictures living = Load(Looks);
        living.IsCalm = true;

        Assert.True(living.Create("kraken", texture, Vector2.One, "sea").IsCalm);
    }

    [Fact]
    public void AnUnknownNameLeadsToThoseThereAre()
    {
        LivingPictures living = Load(Looks);

        ShvlchckException look = Assert.Throws<ShvlchckException>(() => living.Create("kraken", texture, Vector2.One, "see"));
        ShvlchckException shine = Assert.Throws<ShvlchckException>(() => living.Create("kraken", texture, Vector2.One, "sea", "gold"));

        Assert.Contains("SHV2008", look.Message);
        Assert.Contains("has no look 'see'. It has these: sea, still.", look.Message);
        Assert.Contains("has no shine 'gold'. It has these: golden.", shine.Message);
    }

    [Fact]
    public void TooManyEyesAreExplained()
    {
        string eyes = string.Join(", ", Enumerable.Repeat("""{ "x": 0.4, "y": 0.3, "size": 0.02 }""", 5));

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load($$"""{{Looks}}, "eyes": { "spider": [ {{eyes}} ] } """));

        Assert.Contains("The picture 'spider' has 5 glowing eyes, but there can be at most 4.", mistake.Message);
    }

    private LivingPictures Load(string contents)
    {
        File.WriteAllText(folder.PathTo("living-pictures.json"), $$"""{ "formatVersion": 1, {{contents}} }""");
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return LivingPictures.Load(data, "living-pictures.json");
    }
}
