// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Story.LargePeople;
using Shvlchck.Scenes;

namespace Shvlchck.Spaces.Tests.Story;

/// <summary>Plays the scene with large people, with the real data.</summary>
public sealed class LargePeopleTests
{
    [Fact]
    public void EveryWayThroughTheStoryHasAnEnd()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("story/large-people");
        PeopleSpace space = game.Get<PeopleSpace>();

        // The second beginning is that of somebody who sees the scene again.
        StoryReport report = StoryExplorer.Explore(space.Story, startingFacts: [["told-a-joke"]]);
        Assert.True(report.Mistakes.Count == 0, string.Join(Environment.NewLine, report.Mistakes));
    }

    [Fact]
    public void TheSceneRemembersTheJokeWhenItBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("story/large-people");
        PeopleSpace space = game.Get<PeopleSpace>();
        game.PlayUntil("press use\nwait 30 steps", () => space.Reader is null);
        Assert.Equal(["told-a-joke"], space.Facts);

        game.Play("press use");
        Assert.NotNull(space.Reader);
        game.Play("wait 90 steps");
        game.PlayUntil("wait 10 steps", () => space.Reader.Speaker is not null);
        Assert.Equal("green", space.Reader.Speaker);
    }
}
