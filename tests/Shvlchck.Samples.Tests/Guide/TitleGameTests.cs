// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>The example of the guide for a title with a painting that lives, and what a menu with a look of its own needs.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class TitleGameTests : IDisposable
{
    private readonly GuideGameData folder = new("painted-title");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheMenuStandsBesideThePainting()
    {
        SavedPicture.AssertLooksLike("PaintedTitle.png", Draw(isCalm: false, steps: 90));
    }

    [Fact]
    public void ACalmTitleHasOnlyItsLight()
    {
        SavedPicture.AssertLooksLike("CalmTitle.png", Draw(isCalm: true, steps: 90));
    }

    /// <summary>A menu that has words without raised letters, such as in another language, uses the font for them.</summary>
    [Fact]
    public void AHeadingWithOtherLettersIsWrittenInTheFont()
    {
        ChangeMenus("\"Lamp\"", "\"Light\"");

        SavedPicture.AssertLooksLike("TitleInFont.png", Draw(isCalm: true, steps: 1));
    }

    [Fact]
    public void AStyleWithALookNeedsItsFiles()
    {
        MenuStyle style = folder.Data.Read("menus.json", MenusFile.Format).Style;

        Play(graphics =>
        {
            Font font = Font.Load(folder.Data, style.Font, graphics);
            ArgumentException mistake = Assert.Throws<ArgumentException>(() => new MenuPainter(style, font, graphics));
            Assert.Contains("MenuPainter.Load(data, style, graphics)", mistake.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AMarkThatIsNotInItsFileIsExplained()
    {
        File.WriteAllText(
            Path.Combine(folder.FolderPath, "mark.json"),
            """{ "formatVersion": 1, "signs": { "star": { "shapes": ["M 0 0 H 100 V 100 Z"] } } }""");
        ChangeMenus("\"selectedRow\": [", """
            "mark": { "file": "mark.json", "sign": "moon", "size": 20, "parts": [ { "look": { "shape": "sign", "material": "paper" }, "color": "#ffffff" } ] },
            "selectedRow": [
            """);
        MenuStyle style = folder.Data.Read("menus.json", MenusFile.Format).Style;

        Play(graphics =>
        {
            ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => MenuPainter.Load(folder.Data, style, graphics));
            Assert.Equal(MenuErrorCodes.MistakeInMenu, mistake.Code);
            Assert.Contains("moon", mistake.Message, StringComparison.Ordinal);
            Assert.Contains("star", mistake.Message, StringComparison.Ordinal);
        });
    }

    private void ChangeMenus(string from, string to)
    {
        string path = Path.Combine(folder.FolderPath, "menus.json");
        string contents = File.ReadAllText(path);
        Assert.Contains(from, contents, StringComparison.Ordinal);
        File.WriteAllText(path, contents.Replace(from, to, StringComparison.Ordinal));
    }

    private void Play(Action<GraphicsDevice> check)
    {
        using HeadlessGame<LoadingGame> game = HeadlessGame.Start(_ => new LoadingGame(check), data: folder.Data);
    }

    private Image Draw(bool isCalm, int steps)
    {
        return SavedPicture.Draw(() =>
        {
            using HeadlessGame<TitleGame> game = HeadlessGame.Start(
                start => new TitleGame(start) { IsCalm = isCalm }, data: folder.Data, screenSize: new(640, 360), canTakeScreenshots: true);
            game.Play($"wait {steps} steps");
            return game.TakeScreenshot();
        });
    }

    /// <summary>A game that only loads something.</summary>
    private sealed class LoadingGame(Action<GraphicsDevice> check) : Game
    {
        protected override void Load(GameDevices devices)
        {
            check(devices.Graphics);
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
        }
    }
}
