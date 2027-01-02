// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Blank;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Blank.Tests;

/// <summary>What is true for every place in SpaceList. A new place is tested without a change here.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class PlacesTests
{
    public static TheoryData<string> Places => [.. SpaceGames.BuiltNames];

    [Theory]
    [MemberData(nameof(Places))]
    public void APlaceCanBeStartedByItsNameAndStandsStillInAPause(string name)
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start(name);
        game.Play("wait 5 steps\nlose focus\nwait 1 step");
        Assert.Equal((GameScreen.Paused, name), (game.Game.Flow.Screen, game.Game.Flow.Space?.Name));
        ISpace before = game.Game.Space!;
        string paused = game.GetState().ToJson();

        game.Play("wait 60 steps");
        Assert.Equal(paused, game.GetState().ToJson());

        game.Play("press menu-back\nwait 10 steps");
        Assert.Same(before, game.Game.Space);
        Assert.Equal(GameScreen.Playing, game.Game.Flow.Screen);
    }

    /// <summary>Every name of an action in braces has become a key, so no text names something that does not exist.</summary>
    [Theory]
    [MemberData(nameof(Places))]
    public void TheWordsOfAPlaceOnlyNameActionsThatPlayersCanChange(string name)
    {
        using HeadlessGame<BlankGame> game = SpaceGames.Start(name);
        MenusFile menus = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data")).Read(MenusFile.FileName, MenusFile.Format);
        string words = game.Game.Space!.TopText + game.Game.Space.HelpText;

        foreach (string action in menus.Keys.Actions.Select(action => action.Action))
        {
            words = words.Replace("{" + action + "}", "", StringComparison.Ordinal);
        }

        Assert.DoesNotContain("{", words);
    }

    [Fact]
    public void EveryPlaceCanBeDrawn()
    {
        _ = SavedPicture.Draw(() =>
        {
            Image picture = new(1, 1);

            foreach (string name in SpaceGames.BuiltNames)
            {
                using HeadlessGame<BlankGame> game = SpaceGames.Start(name, canTakeScreenshots: true);
                game.Play("hold move-right for 10 steps");
                picture = game.TakeScreenshot();
                SpaceGames.AssertShowsSomething(picture);
            }

            return picture;
        });
    }
}
