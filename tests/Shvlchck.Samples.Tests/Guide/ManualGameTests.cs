// 261229_code
// 261229_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about the manual inside a game.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class ManualGameTests : IDisposable
{
    private readonly GuideGameData folder = new(["keys-game", "manual-game"]);
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public ManualGameTests()
    {
        folder.AddManual("manual-game-docs");
        Directory.CreateDirectory(Path.Combine(folder.ManualPath, "img"));
        File.Copy(Path.Combine(folder.FolderPath, "art/parts.png"), Path.Combine(folder.ManualPath, "img/parts.png"));
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>A gamepad has a button for each of these actions, and none that the mouse alone has is among them.</summary>
    [Fact]
    public void TheManualIsReadWithoutAMouseWhileTheGameWaits()
    {
        using HeadlessGame<ManualGame> game = Start();
        game.Play("press pause");
        float seconds = game.Game.Seconds;

        // The second line of the list is the second page.
        game.Play("press menu-down\npress menu-select");
        Assert.Equal(("Every kind of block", null), (Read(game, "manualPage"), Read(game, "selectedLink")));

        game.Play("press menu-down");
        Assert.Equal("link", Read(game, "selectedLink"));
        game.Play("press menu-select");
        Assert.Equal("On a gamepad", Read(game, "manualPage"));

        // Back leads to the page with the link, to the list, and out.
        game.Play("press menu-back");
        Assert.Equal("Every kind of block", Read(game, "manualPage"));
        game.Play("press menu-back");
        Assert.Equal("How to play", Read(game, "manualPage"));
        game.Play("press menu-back");
        Assert.False(game.Game.IsReading);
        Assert.Equal(seconds, game.Game.Seconds, tolerance: 0.05f);
    }

    [Fact]
    public void AWebPageIsOpenedOnlyAfterAQuestion()
    {
        using HeadlessGame<ManualGame> game = Start();
        game.Play("press pause\npress menu-down\npress menu-down\npress menu-select\npress menu-down\npress menu-select");
        Assert.Equal("https://example.com/tips", Read(game, "askedAddress"));
        Assert.Empty(game.OpenedWebPages);

        // Staying is selected at first, so that nobody leaves the game by accident.
        game.Play("press menu-select");
        Assert.Equal(("Tips", null), (Read(game, "manualPage"), Read(game, "askedAddress")));
        Assert.Empty(game.OpenedWebPages);

        game.Play("press menu-select\npress menu-up\npress menu-select");
        Assert.Equal(["https://example.com/tips"], game.OpenedWebPages);
        Assert.Equal("Tips", Read(game, "manualPage"));
    }

    [Fact]
    public void TheMouseFollowsLinksAndUsesTheButtons()
    {
        using HeadlessGame<ManualGame> game = Start();
        game.Play("press pause");

        ClickLink(game, "Every kind of block");
        Assert.Equal("Every kind of block", Read(game, "manualPage"));
        ClickLink(game, "link");
        Assert.Equal("On a gamepad", Read(game, "manualPage"));
        ClickButton(game, ManualButton.Previous);
        Assert.Equal("Controls", Read(game, "manualPage"));
        ClickButton(game, ManualButton.Next);
        Assert.Equal("On a gamepad", Read(game, "manualPage"));
        ClickButton(game, ManualButton.Contents);
        Assert.Equal("How to play", Read(game, "manualPage"));

        ClickButton(game, ManualButton.Back);
        Assert.False(game.Game.IsReading);
    }

    /// <summary>The bar is dragged from its top to its bottom, and the wheel turns back.</summary>
    [Fact]
    public void TheBarAndTheWheelScroll()
    {
        using HeadlessGame<ManualGame> game = Start();
        game.Play("press pause\npress menu-down\npress menu-select");
        ManualMenu page = game.Game.Page;
        (MenuBox whole, MenuBox full) = page.FindBar()!.Value;

        game.Play($"move mouse to {full.Center.X:0} {full.Center.Y:0}\nhold menu-click for 1 step");
        game.Play($"move mouse to {full.Center.X:0} {whole.Bottom:0}\nhold menu-click for 1 step\nwait 60 steps");
        Assert.Equal(page.Reading.LastScroll, page.Reading.Scroll);

        game.Play("move mouse to 600 300\nturn wheel up 100\nwait 60 steps");
        Assert.Equal(0f, page.Reading.Scroll);
    }

    [Fact]
    public void AChangedKeyIsInTheTable()
    {
        ControlsFile chosen = new() { Actions = new Dictionary<string, ChosenKeys> { ["jump"] = new() { Keyboard = ["keyJ"] } } };
        player.Write(ControlsFile.FileName, chosen, ControlsFile.Format);
        using HeadlessGame<ManualGame> game = Start();

        game.Play("press pause");
        ClickLink(game, "Controls");

        string[] words = [.. game.Game.Page.Reading.Layout.Texts.Select(text => text.Content)];
        Assert.Contains("J", words);
        Assert.DoesNotContain("Space", words);
    }

    /// <summary>Every kind of block is in the picture, and the largest texts too.</summary>
    [Fact]
    public void EveryKindOfBlockLooksRight()
    {
        SavedPicture.AssertLooksLike("Manual.png", SavedPicture.Draw(() =>
        {
            using HeadlessGame<ManualGame> game = Start(canDraw: true);
            game.Play("press pause\npress menu-down\npress menu-select\npress menu-down");
            return game.TakeScreenshot();
        }));
        SavedPicture.AssertLooksLike("Manual-Scrolled.png", SavedPicture.Draw(() =>
        {
            using HeadlessGame<ManualGame> game = Start(canDraw: true);
            game.Play("press pause\npress menu-down\npress menu-select\nhold menu-down for 200 steps\nwait 60 steps");
            return game.TakeScreenshot();
        }));
    }

    [Fact]
    public void ScrollingAndDrawingMakeNoGarbage()
    {
        SavedPicture.Draw(() =>
        {
            using HeadlessGame<ManualGame> game = Start(canDraw: true);
            game.Play("press pause\npress menu-down\npress menu-select");
            ManualMenu page = game.Game.Page;
            bool isGoingDown = true;
            GarbageCheck.AssertMakesNone(() =>
            {
                for (int step = 0; step < 120; step++)
                {
                    ReadingInput input = new() { IsDownDown = isGoingDown, IsUpDown = !isGoingDown };
                    page.Reading.Step(input, 1f / 60f);
                }

                isGoingDown = !isGoingDown;
            });
            return game.TakeScreenshot();
        });
    }

    [Fact]
    public void DrawingThePageMakesNoGarbage()
    {
        SavedPicture.Draw(() =>
        {
            using HeadlessGame<DrawnPage> game = HeadlessGame.Start(
                start => new DrawnPage(start), canTakeScreenshots: true, data: folder.Data, playerFiles: player);
            return game.TakeScreenshot();
        });
    }

    private static string? Read(HeadlessGame<ManualGame> game, string name)
    {
        return (string?)JsonNode.Parse(game.GetState().ToJson())![name];
    }

    private static void ClickLink(HeadlessGame<ManualGame> game, string words)
    {
        Click(game, game.Game.Page.GetLink(words));
    }

    private static void ClickButton(HeadlessGame<ManualGame> game, ManualButton button)
    {
        Click(game, game.Game.Page.GetButton(button));
    }

    private static void Click(HeadlessGame<ManualGame> game, MenuBox box)
    {
        game.Play($"move mouse to {box.Center.X:0} {box.Center.Y:0}\nwait 1 step\npress menu-click");
    }

    private HeadlessGame<ManualGame> Start(bool canDraw = false)
    {
        return HeadlessGame.Start(
            start => new ManualGame(start), canTakeScreenshots: canDraw, data: folder.Data, playerFiles: player);
    }

    /// <summary>Draws the page with every kind of block several times into one picture.</summary>
    private sealed class DrawnPage(GameStart start) : Game
    {
        private MenuPainter? painter;
        private ManualMenu? page;

        protected override void Load(GameDevices devices)
        {
            MenuStyle style = start.Data.Read("keys.json", KeysFile.Format).Style;
            ManualScreen screen = start.Data.Read(ManualScreen.FileName, ManualScreen.Format);
            Font font = Font.Load(start.Data, screen.Font, devices.Graphics);
            painter = new MenuPainter(style, font, devices.Graphics);
            page = new ManualMenu(GameManual.Open(start.Data), screen, style, font, devices.Graphics);
            page.Open("#every-kind-of-block");
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
            frame.Clear(Color.Black);
            GarbageCheck.AssertMakesNone(() => painter!.Draw(frame, page!));
        }
    }
}
