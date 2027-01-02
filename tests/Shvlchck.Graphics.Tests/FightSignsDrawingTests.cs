// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Graphics.Tests;

/// <summary>The hearts and the bar of a boss, which are drawn on the screen.</summary>
[Collection(GraphicsCard.CollectionName)]
public sealed class FightSignsDrawingTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int StepsPerSecond = 60;

    [Fact]
    public void TheSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (HeartsFile.Format.CreateSchema(), "schemas/hearts.schema.json"),
            (BossBarFile.Format.CreateSchema(), "schemas/boss-bar.schema.json"));
    }

    [Fact]
    public void AHeartThatIsLostHasAnotherColor()
    {
        using TemporaryFolder folder = new();
        using HeartsPicture hearts = HeartsPicture.Load(WriteHearts(folder, """["##", "##"]"""), "hearts.json", Device);
        hearts.Draw(Frame, left: 2, most: 3);
        Image picture = Draw();

        // Each heart is 16 pixels wide, with nothing between them.
        Color[] colors = [.. new[] { 8, 24, 40, 56 }.Select(x => picture.GetPixel(x, 8))];
        Assert.Equal(colors[0], colors[1]);
        Assert.Equal(3, colors.Distinct().Count());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""["##", "#"]""")]
    public void AHeartWithUnevenRowsIsRefused(string rows)
    {
        using TemporaryFolder folder = new();
        GameData data = WriteHearts(folder, rows);
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => HeartsPicture.Load(data, "hearts.json", Device));
        Assert.Contains("SHV28001", mistake.Message, StringComparison.Ordinal);
    }

    /// <summary>On a flat map a heart flies above everything. In a 3D world it stands on the ground, so a wall can hide it.</summary>
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void AHeartOnTheGroundOfA3DWorldIsHiddenByAWall(bool is3D, bool hasWall, bool isSeen)
    {
        using TemporaryFolder folder = new();
        using HeartsPicture hearts = HeartsPicture.Load(WriteHearts(folder, """["##", "##"]"""), "hearts.json", Device);
        hearts.ToWorld = is3D ? place => new Vector3(place.X, 0f, -place.Y) : null;
        using Mesh wall = Device.CreateMesh(MeshData.CreateBox(new Vector3(2f, 2f, 0.2f)));
        EnemyGroup enemies = new(new Fight(StepsPerSecond), WithHearts, map: null, new RandomNumbers(1), StepsPerSecond);
        enemies.Drop("heart", Vector2.Zero);
        Frame.UseCamera(new Camera { Target = new Vector3(0f, 0.2f, 0f), ViewHeight = 1f });

        if (hasWall)
        {
            Frame.Draw(new MeshInstance(wall, White.Texture) { Position = Vector3.UnitZ, Tint = Color.Black, IsLit = false });
        }

        hearts.DrawOnGround(Frame, enemies.Things, blend: 1f);

        Assert.Equal(isSeen, Draw().GetPixel(Middle, Middle).Red > 0.5f);
    }

    [Fact]
    public void TheBarShowsOnlyABossWhoIsAfterTheHeroAndGetsShorter()
    {
        using TemporaryFolder folder = new();
        File.WriteAllText(folder.PathTo("boss-bar.json"), """
            {
              "formatVersion": 1, "widthShare": 1, "heightShare": 0.2, "upShare": 0.5, "gapShare": 0, "left": "#ff0000", "lost": "#0000ff",
              "panel": "#00000000"
            }
            """);
        BossBar bar = BossBar.Load(GameData.OpenFolder(folder.FullPath), "boss-bar.json", Device);
        Fight fight = new(StepsPerSecond);
        EnemyGroup enemies = new(fight, BossFile, map: null, new RandomNumbers(1), StepsPerSecond);
        Fighter hero = fight.Add(FightSide.Players, HeroSettings, HeroMoves, new Vector2(0.6f, 0.4f), Vector2.Zero);
        Image nothing = Draw();
        bar.Draw(Frame, enemies);
        Assert.Equal(nothing.Pixels.ToArray(), Draw().Pixels.ToArray());

        Enemy giant = enemies.Add("giant", new Vector2(1f, 0f));
        hero.Wish("swing");

        while (giant.Fighter.Health == giant.Fighter.MostHealth || enemies.FollowingBoss is null)
        {
            if (fight.BeginStep())
            {
                enemies.Step(hero);
                fight.EndStep();
            }
        }

        Assert.Same(giant, enemies.FollowingBoss);
        bar.Draw(Frame, enemies);
        Image picture = Draw();

        // Two stages, and the first one is the right half. It has lost one half of its health.
        Assert.Equal(picture.GetPixel(8, Middle), picture.GetPixel(Middle + 8, Middle));
        Assert.NotEqual(picture.GetPixel(8, Middle), picture.GetPixel(Size - 8, Middle));
    }

    private static EnemiesFile BossFile { get; } = new()
    {
        MakesRoom = new MakingRoom { TilesApart = 0.1f, TilesPerSecond = 2.5f },
        Enemies = new Dictionary<string, EnemySettings>
        {
            ["giant"] = new()
            {
                Box = new BoxSize { TilesWide = 1f, TilesHigh = 1f },
                Goes = new EnemyWalk { TilesPerSecond = 1f, SecondsToFullSpeed = 0.1f },
                WhenHit = new WhenHit { DazedSeconds = 0f, StopsMove = false },
                BeatenSeconds = 0.3f,
                Stages = [CreateStage(), CreateStage()],
            },
        },
    };

    private static EnemiesFile WithHearts { get; } = BossFile with
    {
        Things = new Dictionary<string, DroppedThingSettings> { ["heart"] = new() { FliesWithinTiles = 1f, TilesPerSecond = 1f } },
    };

    private static FighterSettings HeroSettings { get; } = new() { Health = 5, WhenHit = new WhenHit { DazedSeconds = 0.2f, StopsMove = true }, BeatenSeconds = 1f };

    private static MovesFile HeroMoves { get; } = new()
    {
        Moves = new Dictionary<string, IReadOnlyList<MovePart>>
        {
            ["swing"] = [new StrikePart { Seconds = 0.1f, Damage = 2, Area = new CircleArea { Tiles = 3f } }],
        },
    };

    private static BossStage CreateStage()
    {
        return new BossStage { Health = 4, Moves = [], SecondsBetweenMoves = 1f };
    }

    private static GameData WriteHearts(TemporaryFolder folder, string rows)
    {
        File.WriteAllText(folder.PathTo("hearts.json"), $$"""
            {
              "formatVersion": 1, "rows": {{rows}}, "edge": "#ff0000", "middle": "#ff8080", "lost": "#303030",
              "heightShare": 0.25, "marginShare": 0, "tilesWideOnGround": 0.4
            }
            """);
        return GameData.OpenFolder(folder.FullPath);
    }
}
