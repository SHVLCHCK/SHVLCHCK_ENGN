// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.QuestsAndThings.QuestsKeysAndChests;

namespace Shvlchck.Spaces.Tests.QuestsAndThings;

/// <summary>Plays the quest with its real data.</summary>
public sealed class QuestTests
{
    [Fact]
    public void TheQuestCanBePlayedToItsEnd()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("quests-and-things/quests-keys-and-chests");
        QuestSpace space = game.Get<QuestSpace>();
        Assert.Contains("open the yellow chest", space.TopText);

        WalkTo(game, space, new Vector2(3.5f, 8f));
        Assert.Equal("Open it: {use}", space.HelpText);
        game.Play("press use");
        Assert.True(space.Places.IsOpen("first-chest"));
        Assert.Equal("Found: Key", space.HelpText);
        Assert.Contains("You carry: Key", space.TopText);

        WalkTo(game, space, new Vector2(14.4f, 5.6f));
        game.Play("press use");
        Assert.True(space.Places.IsOpen("door"));
        Assert.Contains("behind the door", space.TopText);

        WalkTo(game, space, new Vector2(19.2f, 6f));
        game.Play("press use");
        Assert.True(space.Places.IsOpen("second-chest"));
        Assert.Contains("The quest is done", space.TopText);
        Assert.Equal(3, game.PlayedSounds.Count(sound => sound.File == "sounds/placeholder_open.wav"));
    }

    [Fact]
    public void ALockedDoorSaysWhatIsMissingAndStopsThePlayer()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("quests-and-things/quests-keys-and-chests");
        QuestSpace space = game.Get<QuestSpace>();
        game.Play("hold move-right for 200 steps");
        Assert.InRange(space.Player.Feet.X, 14f, 15f);

        game.Play("press use");
        Assert.False(space.Places.IsOpen("door"));
        Assert.Contains("The key is in the first chest", space.HelpText);
        Assert.Contains(game.PlayedSounds, sound => sound.File == "sounds/placeholder_locked.wav");

        // The words go away by themselves.
        game.Play("hold move-left for 60 steps\nwait 300 steps");
        Assert.StartsWith("Walk:", space.HelpText);
    }

    /// <summary>Goes sideways first, and then up or down.</summary>
    private static void WalkTo(HeadlessGame<SpacesGame> game, QuestSpace space, Vector2 place)
    {
        for (int step = 0; step < 600 && Vector2.Distance(space.Player.Feet, place) > 0.15f; step++)
        {
            Vector2 way = place - space.Player.Feet;
            string direction = MathF.Abs(way.X) > 0.1f
                ? way.X > 0f ? "move-right" : "move-left"
                : way.Y > 0f ? "move-up" : "move-down";
            game.Play($"hold {direction} for 1 step");
        }
    }
}
