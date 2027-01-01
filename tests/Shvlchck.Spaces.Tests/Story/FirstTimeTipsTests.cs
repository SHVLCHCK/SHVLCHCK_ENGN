// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Story.FirstTimeTips;

namespace Shvlchck.Spaces.Tests.Story;

/// <summary>Walks past everything that needs a tip, with the real data.</summary>
public sealed class FirstTimeTipsTests
{
    private const string Name = "story/first-time-tips";

    [Fact]
    public void EachTipShowsOnceAlsoAfterTheGameWasStartedAgain()
    {
        PlayerFiles playerFiles = PlayerFiles.InMemory();

        using (HeadlessGame<SpacesGame> game = SpaceGames.Start(Name, playerFiles))
        {
            TipsSpace space = game.Get<TipsSpace>();
            game.Play("wait 1 step");
            Assert.Equal("walk", space.Tips.Current);
            Assert.StartsWith("Tip: Walk with", space.TopText, StringComparison.Ordinal);
            List<string?> read = [];

            foreach (Vector2 place in (Vector2[])[new(12.3f, 9f), new(14.5f, 9f), new(16f, 9f), new(19.5f, 10f)])
            {
                ReadAll(game, space, read);
                game.WalkTo(() => space.Player.Feet, place);
                ReadAll(game, space, read);
                game.Play("press use");
            }

            ReadAll(game, space, read);
            Assert.Equal(["danger", "door", "slowly", "thing", "walk"], read.Order());
            Assert.Contains("You have read all tips", space.TopText, StringComparison.Ordinal);
            game.AssertPlayed("sounds/placeholder_open.wav");
        }

        using HeadlessGame<SpacesGame> restarted = SpaceGames.Start(Name, playerFiles);
        TipsSpace again = restarted.Get<TipsSpace>();
        restarted.Play("wait 200 steps");
        Assert.Null(again.Tips.Current);

        // Off and on again shows them from the beginning.
        restarted.Play("press change\nwait 100 steps");
        Assert.Null(again.Tips.Current);
        restarted.Play("press change\nwait 1 step");
        Assert.Equal("walk", again.Tips.Current);
    }

    [Fact]
    public void ATipWaitsUntilThePlayerComesBack()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TipsSpace space = game.Get<TipsSpace>();
        ReadAll(game, space, []);
        game.WalkTo(() => space.Player.Feet, new Vector2(12.3f, 9f));
        Assert.Equal("door", space.Tips.Current);

        game.WalkTo(() => space.Player.Feet, new Vector2(8f, 9f));
        Assert.Null(space.Tips.Current);
        Assert.False(space.Tips.WasRead("door"));

        game.WalkTo(() => space.Player.Feet, new Vector2(12.3f, 9f));
        Assert.Equal("door", space.Tips.Current);

        // The first press reads the tip, and only the next one opens the door.
        int left = space.Left.Count;
        game.Play("press press\nwait 1 step");
        Assert.True(space.Tips.WasRead("door"));
        Assert.Equal(left, space.Left.Count);
        game.Play("press use");
        Assert.Equal(left - 1, space.Left.Count);
    }

    /// <summary>Reads what shows, and waits for the next tip until none comes any more.</summary>
    private static void ReadAll(HeadlessGame<SpacesGame> game, TipsSpace space, List<string?> read)
    {
        game.Play("wait 70 steps");

        while (space.Tips.Current is string tip)
        {
            read.Add(tip);
            game.Play("press use\nhold move-left for 1 step\nwait 70 steps");
        }
    }
}
