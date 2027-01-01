// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

/// <summary>Uses the cartridges in the wooden case with the mouse and the keyboard.</summary>
public sealed class WoodenCaseTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly FakePrograms programs = new();
    private HeadlessGame<ShelfProgram> shelf;

    public WoodenCaseTests()
    {
        shelf = Start(new ScreenSize(1280, 720));
    }

    private CartridgePage Page => shelf.Game.Cartridges;

    public void Dispose()
    {
        shelf.Dispose();
        folder.Dispose();
    }

    [Fact]
    public void ACartridgeIsRaisedWhileTheMouseIsOnIt()
    {
        PointAt(150f, 235f);
        Assert.Equal((true, false), (Page.IsRaised(0), Page.IsRaised(1)));

        PointAt(382f, 235f);
        Assert.Equal((false, true), (Page.IsRaised(0), Page.IsRaised(1)));

        PointAt(1100f, 235f);
        Assert.Equal((false, false), (Page.IsRaised(0), Page.IsRaised(1)));
    }

    [Fact]
    public void TheKeyboardRaisesACartridgeToo()
    {
        Assert.True(shelf.Game.Screen.GiveKeyboardTo("SFXEDTR"));
        shelf.Play("wait 1 step");
        Assert.True(Page.IsRaised(0));

        shelf.Play("press key right\nwait 1 step");
        Assert.Equal((false, true), (Page.IsRaised(0), Page.IsRaised(1)));

        shelf.Play("press key right\nwait 1 step\npress key down\nwait 1 step\npress key enter\nwait 1 step");
        Assert.Equal(ShelfPage.Agent, shelf.Game.Page);
    }

    [Fact]
    public void TabReachesEverything()
    {
        List<string> reached = [];

        for (int press = 0; press < 6; press++)
        {
            shelf.Play("press key tab\nwait 1 step");
            reached.Add(shelf.GetState().ToJson().Split("\"keyboard\": \"")[1].Split('"')[0]);
        }

        Assert.Equal(["Manual", "SFXEDTR", "IMGEDTR", "Starter", "Common Ground", "Use an AI Agent"], reached);
    }

    /// <summary>A click gives the keyboard to the cartridge, but nobody sees that.</summary>
    [Fact]
    public void AClickedCartridgeGoesDownWhenTheMouseLeaves()
    {
        PointAt(150f, 235f);
        shelf.Play("press press\nwait 1 step");
        Assert.Single(programs.Started);
        Assert.True(Page.IsRaised(0));

        PointAt(1100f, 235f);

        Assert.False(Page.IsRaised(0));
    }

    [Theory]
    [InlineData(614f, 135f)]
    [InlineData(532f, 330f)]
    [InlineData(614f, 359f)]
    public void TheWholeCartridgeAndItsNameCanBeClicked(float x, float y)
    {
        PointAt(x, y);
        shelf.Play("press press\nwait 1 step");

        Assert.Equal(ShelfPage.NewGame, shelf.Game.Page);
    }

    [Fact]
    public void TheButtonsAreWhereTheyWereDrawn()
    {
        ScreenArea agent = FindArea("Use an AI Agent");
        Assert.Equal((392f, 30f), (agent.Top, agent.Height));
        Assert.InRange(agent.Center.X, 613f, 615f);

        ScreenArea manual = FindArea("Manual");
        Assert.Equal((14f, 1265f), (manual.Top, manual.Right));
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1400)]
    public void ALargeEnoughWindowDoesNotScroll(int width, int height)
    {
        Restart(new ScreenSize(width, height));
        float before = FindArea("SFXEDTR").Top;

        shelf.Play($"move mouse to 700 300\nturn wheel down 5\nwait 2 steps");

        Assert.Equal(before, FindArea("SFXEDTR").Top);
    }

    [Fact]
    public void TheCaseScrollsWithThePageInALowWindow()
    {
        Restart(new ScreenSize(1280, 500));
        float before = FindArea("SFXEDTR").Top;

        shelf.Play("move mouse to 700 300\nturn wheel down 20\nwait 2 steps");

        Assert.Equal(before - 220f, FindArea("SFXEDTR").Top);
        PointAt(150f, 15f);
        Assert.True(Page.IsRaised(0));
    }

    /// <summary>At 150 percent, sizes do not fit into whole pixels, but everything stays in its place.</summary>
    [Fact]
    public void EverythingGrowsWithTheSettingOfTheSystem()
    {
        Restart(new ScreenSize(1920, 1080) { DisplayScale = 1.5f });

        ScreenArea cartridge = FindArea("Starter");
        ScreenArea agent = FindArea("Use an AI Agent");

        Assert.InRange(cartridge.Center.X, 919f, 923f);
        Assert.InRange(cartridge.Top, 174f, 178f);
        Assert.InRange(agent.Top, 586f, 590f);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(60, 900)]
    [InlineData(300, 90)]
    public void AnyWindowWorks(int width, int height)
    {
        Restart(new ScreenSize(width, height));

        shelf.Play("wait 3 steps");
        Assert.True(shelf.Game.Screen.GiveKeyboardTo("Starter"));
        shelf.Play("press key enter\nwait 1 step");

        Assert.Equal(ShelfPage.NewGame, shelf.Game.Page);
    }

    [Fact]
    public void TheDetailsAreBelowTheBoard()
    {
        PointAt(150f, 235f);
        shelf.Play("press press\nwait 1 step");
        programs.Last.End(1, "error CS1002");
        shelf.Play("wait 1 step");

        ScreenArea copy = FindArea("Copy the details");
        Assert.Equal(56f, copy.Left);
        Assert.True(copy.Top > 326f + 162f);
        Click(copy.Center);

        Assert.Contains("CS1002", shelf.CopiedText);
    }

    [Theory]
    [InlineData("Make fire, smoke, explosions and other special effects.", "Make fire, smoke, explosions|and other special effects.")]
    [InlineData("Make a new game of your own.", "Make a new game|of your own.")]
    [InlineData("Paint.", "Paint.")]
    public void ASentenceIsDividedIntoEqualLines(string sentence, string lines)
    {
        Assert.Equal(lines.Split('|'), new SentenceLines(sentence).Find(shelf.Game.Screen, 200f));
    }

    /// <summary>A plain color stands in for each picture, and the shelf still works.</summary>
    [Fact]
    public void WithoutAnyPictureTheShelfWorks()
    {
        shelf.Dispose();
        shelf = Start(new ScreenSize(1280, 720), folder.PathTo("no-pictures"));

        PointAt(614f, 235f);
        Assert.Null(Page.Cartridges[2].Picture);
        Assert.True(Page.IsRaised(2));
        shelf.Play("press press\nwait 1 step");

        Assert.Equal(ShelfPage.NewGame, shelf.Game.Page);
    }

    private HeadlessGame<ShelfProgram> Start(ScreenSize size, string? picturesFolder = null)
    {
        ShelfServices services = new(programs, _ => true, SavedSchema.FindRepository(), folder.FullPath);

        if (picturesFolder is not null)
        {
            services = services with { PicturesFolder = picturesFolder };
        }

        HeadlessGame<ShelfProgram> started = HeadlessGame.Start(start => new ShelfProgram(start, services), screenSize: size);
        started.Play("wait 2 steps");
        return started;
    }

    private void Restart(ScreenSize size)
    {
        shelf.Dispose();
        shelf = Start(size);
    }

    private void PointAt(float x, float y)
    {
        shelf.Play($"move mouse to {(int)x} {(int)y}\nwait 1 step");
    }

    private void Click(Vector2 place)
    {
        PointAt(place.X, place.Y);
        shelf.Play("press press\nwait 1 step");
    }

    private ScreenArea FindArea(string control)
    {
        return Assert.NotNull(shelf.Game.Screen.FindControl(control)).Area;
    }
}
