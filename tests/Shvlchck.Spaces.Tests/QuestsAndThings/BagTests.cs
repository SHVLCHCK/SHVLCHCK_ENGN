// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.QuestsAndThings.BagAndThingsToWear;
using Shvlchck.Inventory;

namespace Shvlchck.Spaces.Tests.QuestsAndThings;

/// <summary>Takes things and wears them, with the real data.</summary>
public sealed class BagTests
{
    private const string Name = "quests-and-things/bag-and-things-to-wear";

    [Fact]
    public void ThingsGoIntoTheBagAndTheRightOnesMakeThePlayerFaster()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        BagSpace space = game.Get<BagSpace>();
        float before = space.Speed;
        int lying = space.Ground.All.Count;
        game.WalkTo(() => space.Player.Feet, new Vector2(15.5f, 10.1f), within: 0.15f);
        Assert.Equal(lying - 1, space.Ground.All.Count);

        // To use the chosen thing is to put it on.
        game.Play("press bag");
        game.PlayUntil("press menu-right", () => space.Page!.Told is not null, mostTimes: 20);
        game.Play("press bag-use");
        Assert.True(space.Speed > before, $"The speed was {before} and is {space.Speed}.");
    }

    [Fact]
    public void TheWorldWaitsWhileTheBagIsOpen()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        BagSpace space = game.Get<BagSpace>();
        game.Play("press bag");
        Assert.Empty(space.TopText);
        Vector2 feet = space.Player.Feet;
        game.Play("hold move-right for 30 steps");
        Assert.Equal(feet, space.Player.Feet);

        game.Play("press bag");
        Assert.Null(space.Page);
        game.Play("hold move-right for 30 steps");
        Assert.NotEqual(feet, space.Player.Feet);
    }
}
