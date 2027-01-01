// 270101_code
// 261226_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the examples of the guide for games seen from above, and the one with a scrolling list.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class VillageGameTests : IDisposable
{
    private const string WayToTheRoad = "hold move-up for 12 steps\nhold move-right for 130 steps\nhold move-down and move-right for 45 steps\nwait 40 steps";

    private readonly GuideGameData folder = new("village-game");
    private readonly PlayerFiles player = PlayerFiles.InMemory();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheDogFollowsAroundTheWalls()
    {
        using HeadlessGame<VillageGame> game = Start();

        game.Play("hold move-up for 12 steps\nhold move-right for 125 steps\nhold move-up for 60 steps\nwait 60 steps");

        JsonNode state = Read(game);
        Vector2 her = new((float)state["x"]!, (float)state["y"]!);
        Vector2 dog = new((float)state["dogX"]!, (float)state["dogY"]!);
        Assert.InRange(her.Y, 4f, 5f);
        Assert.InRange(Vector2.Distance(her, dog), 0.5f, 1.6f);
    }

    /// <summary>She arrives beside the way back, and comes back when she takes it.</summary>
    [Fact]
    public void TheRoadLeadsToTheMeadowAndBack()
    {
        using HeadlessGame<VillageGame> game = Start();

        game.Play(WayToTheRoad);
        Assert.Equal("Meadow", (string?)Read(game)["area"]);

        game.Play("hold move-left for 30 steps\nwait 40 steps");
        Assert.Equal("Village", (string?)Read(game)["area"]);
        Assert.False((bool)Read(game)["isTraveling"]!);
    }

    [Theory]
    [InlineData(true, "hungry")]
    [InlineData(false, "busy")]
    public void WhatTheSmithSaysDependsOnTheBread(bool hasBread, string expected)
    {
        const string SmithFile = "conversations/smith.json";
        VillageFile village = folder.Data.Read("village.json", VillageFile.Format);
        ConversationFile file = ConversationFile.LoadAll(folder.Data, [SmithFile], village.Talk, otherFacts: ["has-bread"])[SmithFile];
        Conversation talk = new(file, fact => hasBread && fact == "has-bread", _ => { });

        talk.GoOn();

        Assert.Same(file.Parts[expected].Lines[0], talk.Line);
    }

    [Fact]
    public void TheBakerRemembersTheBreadAfterARestart()
    {
        using (HeadlessGame<VillageGame> game = Start())
        {
            game.Play("hold move-up for 12 steps\npress use\npress use");
            Assert.Contains("The bread is still warm.", game.GetState().ToJson(), StringComparison.Ordinal);
            game.Play("wait 30 steps\npress use\npress use\npress use");
            Assert.Null(Read(game)["talk"]);
            game.Play("hold move-right for 10 steps\npress save");
        }

        using HeadlessGame<VillageGame> restarted = Start();
        Assert.InRange((float)Read(restarted)["x"]!, 3f, 4f);
        restarted.Play("press use\npress use");
        Assert.Contains("How was the bread?", restarted.GetState().ToJson(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheVillageLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using HeadlessGame<VillageGame> game = Start(canTakeScreenshots: true);
            game.Play("hold move-up for 12 steps\npress use\npress use\nwait 30 steps");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Village.png", picture);
    }

    [Fact]
    public void TheBagScrollsAndThingsCanBeTakenOut()
    {
        using GuideGameData bagFolder = new("bag-game");
        using HeadlessGame<BagGame> game = HeadlessGame.Start(start => new BagGame(start), data: bagFolder.Data);

        game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-down");
        Assert.Equal(("Whistle", 1), GetBag(game));

        game.Play("press menu-select");
        Assert.Equal(("Old key", 1), GetBag(game));

        // Past the last thing comes the first one again.
        game.Play("press menu-down");
        Assert.Equal(("Lamp", 0), GetBag(game));
    }

    [Fact]
    public void TheBagLooksLikeTheSavedPicture()
    {
        Image picture = SavedPicture.Draw(() =>
        {
            using GuideGameData bagFolder = new("bag-game");
            using HeadlessGame<BagGame> game = HeadlessGame.Start(
                start => new BagGame(start), canTakeScreenshots: true, data: bagFolder.Data);
            game.Play("press menu-down\npress menu-down\npress menu-down\npress menu-down");
            return game.TakeScreenshot();
        });

        SavedPicture.AssertLooksLike("Bag.png", picture);
    }

    private HeadlessGame<VillageGame> Start(bool canTakeScreenshots = false)
    {
        return HeadlessGame.Start(
            start => new VillageGame(start), canTakeScreenshots: canTakeScreenshots, data: folder.Data, playerFiles: player);
    }

    private static (string? Selected, int FirstVisible) GetBag(HeadlessGame<BagGame> game)
    {
        JsonNode state = Read(game);
        return ((string?)state["selected"], (int)state["firstVisible"]!);
    }

    private static JsonNode Read<TGame>(HeadlessGame<TGame> game)
        where TGame : Game
    {
        return JsonNode.Parse(game.GetState().ToJson())!;
    }
}
