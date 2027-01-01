// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests;

/// <summary>The way from the map into every space and back, with the real data and without a window.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class SpacesGameTests
{
    public static TheoryData<string> BuiltSpaces => [.. SpaceGames.BuiltNames];

    [Theory]
    [MemberData(nameof(BuiltSpaces))]
    public void AClickLeadsIntoEverySpaceAndEscapeLeadsBack(string name)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        Click(game, name);

        Assert.Equal((GameScreen.Playing, name), (game.Game.Flow.Screen, game.Game.Flow.Space?.Name));
        Assert.NotNull(game.Game.Space);

        game.Play("wait 30 steps\npress back-to-map\nwait 1 step");

        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);
        Assert.Null(game.Game.Space);
        Assert.Equal(name, game.Game.Flow.Map.Selected.Entry?.Name);
    }

    [Theory]
    [MemberData(nameof(BuiltSpaces))]
    public void APauseStopsASpaceUntilThePlayerGoesOn(string name)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(name);
        game.Play("wait 5 steps\npress pause");
        string paused = game.GetState().ToJson();

        game.Play("wait 60 steps");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        Assert.Equal(paused, game.GetState().ToJson());

        ISpace before = game.Game.Space!;
        game.Play("press pause\nwait 10 steps");
        Assert.Same(before, game.Game.Space);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    /// <summary>Every name of an action in braces has become a key, so no text names something that does not exist.</summary>
    [Theory]
    [MemberData(nameof(BuiltSpaces))]
    public void TheWordsOfASpaceOnlyNameActionsThatPlayersCanChange(string name)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(name);
        MenusFile menus = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data")).Read(MenusFile.FileName, MenusFile.Format);
        string words = game.Game.Space!.TopText + game.Game.Space.HelpText;

        foreach (string action in menus.Keys.Actions.Select(action => action.Action))
        {
            words = words.Replace("{" + action + "}", "", StringComparison.Ordinal);
        }

        Assert.DoesNotContain("{", words);
    }

    [Fact]
    public void ASpaceThatIsOverLeadsBackToTheMap()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("fights/from-above");

        game.Game.Flow.LeaveSpace();

        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheKeysLeadIntoASpace()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);

        game.Play("press menu-left\npress menu-left\npress menu-select");

        Assert.Equal("quests-and-things/quests-keys-and-chests", game.Game.Flow.Space?.Name);
    }

    [Fact]
    public void ASpaceLeadsToItsFirstBuiltSubspace()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        Click(game, "fights");
        Assert.Equal("fights/from-above", game.Game.Flow.Space?.Name);
    }

    [Theory]
    [InlineData("fights/in-turns-without-a-map")]
    [InlineData("moving/climb-and-swim")]
    public void WhatIsMissingIsOnlySelected(string name)
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        Click(game, name);

        Assert.Equal((GameScreen.Map, name), (game.Game.Flow.Screen, game.Game.Flow.Map.Selected.Entry?.Name));
        Assert.Contains("\"selectedState\": \"missing\"", game.GetState().ToJson());
    }

    [Fact]
    public void EscapeOnTheMapOpensTheMenuAndClosesItAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        game.Play("press menu-back");
        Assert.Equal(GameScreen.Main, game.Game.Flow.Screen);
        game.Play("press menu-back");
        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);

        // The middle of the map leads there too.
        game.Play("press menu-select");
        Assert.Equal(GameScreen.Main, game.Game.Flow.Screen);
    }

    [Fact]
    public void TheMenuCanQuitAndShowTheLicenses()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start();
        game.Play("press menu-back");
        SelectLine(game, MenuAction.Licenses);
        game.Play("hold menu-select for 1 step");
        Assert.True(game.Game.Flow.AreLicensesRequested);

        game.Play("wait 1 step");
        SelectLine(game, MenuAction.Quit);
        game.Play("press menu-select");
        Assert.True(game.IsClosed);
    }

    [Fact]
    public void ASpaceBeginsAgainFromThePauseMenu()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        ISpace before = game.Game.Space!;
        game.Play("press pause");
        SelectLine(game, MenuAction.Again);
        game.Play("press menu-select\nwait 1 step");

        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
        Assert.NotSame(before, game.Game.Space);
    }

    [Fact]
    public void ASpacePausesWhenTheWindowLosesTheFocus()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        game.Play("lose focus\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
    }

    [Fact]
    public void ThePagesLeadBackToTheMenuThatOpenedThem()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("moving/from-above");
        game.Play("press pause");

        foreach ((MenuAction action, GameScreen screen) in (ReadOnlySpan<(MenuAction, GameScreen)>)
            [(MenuAction.Manual, GameScreen.Manual), (MenuAction.Settings, GameScreen.Settings)])
        {
            SelectLine(game, action);
            game.Play("press menu-select\nwait 1 step");
            Assert.Equal(screen, game.Game.Flow.Screen);
            game.Play("press menu-back\nwait 1 step");
            Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        }
    }

    [Fact]
    public void AChangedSettingIsStillThereAfterARestart()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();
        int before;

        using (HeadlessGame<SpacesGame> game = SpaceGames.Start(playerFiles: playerFiles))
        {
            before = game.Game.Flow.Settings.Current.MusicVolume;
            game.Play("press menu-back");
            SelectLine(game, MenuAction.Settings);
            game.Play("press menu-select\npress menu-left\npress menu-back");
        }

        using HeadlessGame<SpacesGame> restarted = SpaceGames.Start(playerFiles: playerFiles);
        Assert.True(restarted.Game.Flow.Settings.Current.MusicVolume < before);
    }

    [Fact]
    public void EverySpaceAndTheMapCanBeDrawn()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            using HeadlessGame<SpacesGame> game = HeadlessGame.Start(start => new SpacesGame(start), canTakeScreenshots: true);
            AssertShowsSomething(game.TakeScreenshot());

            foreach (string name in SpaceGames.BuiltNames)
            {
                Click(game, name);
                game.Play("hold move-right for 10 steps");
                AssertShowsSomething(game.TakeScreenshot());
                game.Play("press back-to-map\nwait 1 step");
            }

            game.Play("press menu-back");
            AssertShowsSomething(game.TakeScreenshot());
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
        }
    }

    private static void Click(HeadlessGame<SpacesGame> game, string name)
    {
        MapPlace place = game.Game.Flow.Map.Map.Places.Single(place => place.Entry?.Name == name);

        // Without a size of its own, the picture of a game without a window is as large as the map is made for.
        Vector2 point = place.Box.Center;
        game.Play(FormattableString.Invariant($"move mouse to {(int)point.X} {(int)point.Y}\npress menu-click"));
    }

    private static void SelectLine(HeadlessGame<SpacesGame> game, MenuAction action)
    {
        for (int line = 0; line < 30 && game.Game.Flow.Menu!.Screen.Items[game.Game.Flow.Menu.SelectedIndex].Action != action; line++)
        {
            game.Play("press menu-down");
        }

        Assert.Equal(action, game.Game.Flow.Menu!.Screen.Items[game.Game.Flow.Menu.SelectedIndex].Action);
    }

    private static void AssertShowsSomething(Image picture)
    {
        Color corner = picture.GetPixel(0, 0);
        IEnumerable<Color> everyEighthPixel =
            from y in Enumerable.Range(0, picture.Height / 8)
            from x in Enumerable.Range(0, picture.Width / 8)
            select picture.GetPixel(x * 8, y * 8);
        Assert.Contains(everyEighthPixel, color => color != corner);
    }
}
