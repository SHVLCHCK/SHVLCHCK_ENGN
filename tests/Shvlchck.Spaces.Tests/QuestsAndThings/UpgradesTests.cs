// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.QuestsAndThings.Upgrades;

namespace Shvlchck.Spaces.Tests.QuestsAndThings;

/// <summary>Collects blocks and chooses upgrades, with the real data.</summary>
public sealed class UpgradesTests
{
    [Fact]
    public void ThreeBlocksBringAChoiceThatCountsAtOnce()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start("quests-and-things/upgrades");
        UpgradesSpace space = game.Get<UpgradesSpace>();
        Assert.Contains("until the next upgrade: 3", space.TopText);

        for (int step = 0; step < 3000 && space.Offered.Count == 0; step++)
        {
            Vector2 closest = space.Lying.MinBy(block => Vector2.Distance(block.Center, space.Player.Feet))!.Center;
            game.Play($"hold {SpaceGames.FindDirection(space.Player.Feet, closest)} for 1 step");
        }

        Assert.Equal(3, space.Offered.Count);
        Assert.Equal(3, space.Offered.Distinct().Count());
        Vector2 feet = space.Player.Feet;
        game.Play("hold move-left for 10 steps");
        Assert.Equal(feet, space.Player.Feet);

        string first = space.Offered[0];
        game.Play("press menu-select");
        Assert.Empty(space.Offered);
        Assert.Equal(1, space.Owned[first]);
        Assert.Contains("x1", space.TopText);
        game.AssertPlayed("sounds/placeholder_open.wav");
    }
}
