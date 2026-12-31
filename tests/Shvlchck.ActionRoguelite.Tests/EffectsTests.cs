// 261231_code
// 261231_documentation
using System.Text;
using System.Text.RegularExpressions;
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.ActionRoguelite.Tests.Nights;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;
using Shvlchck.Games.ActionRoguelite.Drawing;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Graphics;
using Shvlchck.MapRooms;
using Shvlchck.Tests.Shared;

namespace Shvlchck.ActionRoguelite.Tests;

/// <summary>Which effects the game has, and when those of a night outside of the fights are seen.</summary>
public sealed partial class EffectsTests
{
    /// <summary>A file that nothing names is only weight, and a name without a file stops the game.</summary>
    [Fact]
    public void EveryEffectThatTheGameNamesExistsAndEveryOneIsUsed()
    {
        using GameData data = TestRoom.OpenGame();
        string[] files = [.. data.FileNames.Where(name => name.EndsWith(".json", StringComparison.Ordinal))];
        string[] effects = [.. files.Where(name => name.StartsWith("effects/", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
        string[] named = [.. files.SelectMany(file => EffectName().Matches(ReadText(data, file))).Select(match => match.Groups[1].Value).Distinct().Order(StringComparer.Ordinal)];

        Assert.Equal(effects, named);
    }

    [Fact]
    public void EverySoundFileIsUsed()
    {
        using GameData data = TestRoom.OpenGame();
        string texts = string.Concat(data.FileNames.Where(name => name.EndsWith(".json", StringComparison.Ordinal)).Select(name => ReadText(data, name)));

        Assert.All(data.FileNames.Where(name => name.EndsWith(".wav", StringComparison.Ordinal)), sound => Assert.Contains($"\"{sound}\"", texts, StringComparison.Ordinal));
    }

    [Fact]
    public void EveryModelIsUsed()
    {
        using GameData data = TestRoom.OpenGame();
        string looks = ReadText(data, RoomLookFile.FileName) + ReadText(data, VillageFile.FileName);

        Assert.All(ModelsFile.Load(data, RoomLookFile.ModelsFileName).Models.Keys, model => Assert.Contains($"\"{model}\"", looks, StringComparison.Ordinal));
    }

    [Fact]
    public void WhatTheSignPromisedShinesFromTheEndOfTheFightUntilSheIsThere()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start("lost-behind-pillars");
        NightRun run = game.Game.Flow.Run;
        VisitShow show = game.Game.VisitShow;
        game.Play("wait 5 steps");
        Assert.False(show.IsSomethingWaiting);

        WinFight(run);
        // After the last blow, everybody stands still for a moment.
        game.Play("wait 20 steps");
        Assert.True(show.IsSomethingWaiting, $"Nothing shines. She is at {run.Visit.Feet}, found: {run.Visit.HasFoundThing}, frozen: {run.Visit.IsFrozen}, screen: {game.Game.Flow.Screen}, cover: {run.Cover}.");

        for (int step = 0; step < 3000 && !run.Visit.HasFoundThing; step++)
        {
            run.Visit.Step(new RoomWish(new AutomaticPlayer().FindWay(run.Visit, run.Visit.ThingPlace!.Value)));
        }

        Assert.True(run.Visit.HasFoundThing);
        run.TryRoom("rope-chamber");
        game.Play("wait 2 steps");
        Assert.False(show.IsSomethingWaiting);
    }

    [Fact]
    public void AVisitorIsNoThingAndDoesNotShine()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start("mole-den");

        game.Play("wait 10 steps");

        Assert.True(game.Game.Flow.Visit.IsWon);
        Assert.False(game.Game.VisitShow.IsSomethingWaiting);
    }

    [Fact]
    public void TheEdgesOfThePictureSayWhenThereIsOnlyOneHeartLeft()
    {
        using HeadlessGame<ActionRogueliteGame> game = Start("wide-hall");
        RoomVisit visit = game.Game.Flow.Visit;
        game.Play("wait 5 steps");
        Assert.False(game.Game.VisitShow.IsLastHeartShown);

        for (int step = 0; step < 7200 && visit.Heroine.Health > 1; step++)
        {
            game.Play("wait 1 step");
        }

        Assert.Equal(1, visit.Heroine.Health);
        game.Play("wait 20 steps");
        Assert.True(game.Game.VisitShow.IsLastHeartShown);

        visit.Heroine.Heal(visit.Heroine.MostHealth);
        game.Play("wait 90 steps");
        Assert.True(visit.Heroine.Health > 1 && !game.Game.VisitShow.IsLastHeartShown, "It has to go when she is well again.");
    }

    /// <summary>The room, its things and everything that lasts are drawn again and again. New effects may make something of their own.</summary>
    [Theory]
    [InlineData("rope-chamber")]
    [InlineData("mole-den")]
    [InlineData("treasure-vault")]
    public void ShowingARoomMakesNoGarbage(string room)
    {
        using HeadlessGame<ActionRogueliteGame> game = Start(room);
        game.Play("wait 30 steps");
        RoomPicture picture = game.Game.Picture;

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                picture.Step(game.Game.Flow.Run, game.Game.View, 1f / TestRoom.StepsPerSecond);
            }
        });
    }

    private static string ReadText(GameData data, string file)
    {
        return Encoding.UTF8.GetString(data.ReadBytes(file));
    }

    private static void WinFight(NightRun run)
    {
        NightPlayer player = new(1);

        for (int step = 0; step < 60 * 180 && !run.Visit.IsWon; step++)
        {
            run.Visit.Heroine.Heal(run.Visit.Heroine.MostHealth);
            run.Step(player.Decide(run));
        }

        Assert.True(run.Visit.IsWon, "The fight does not end.");
    }

    private static HeadlessGame<ActionRogueliteGame> Start(string room)
    {
        return HeadlessGame.Start(start => new ActionRogueliteGame(start, room), canTakeScreenshots: true, screenSize: new ScreenSize(320, 180));
    }

    [GeneratedRegex("\"(effects/[a-z0-9/-]+\\.json)\"")]
    private static partial Regex EffectName();
}
