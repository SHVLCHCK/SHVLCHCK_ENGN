// 270102_code
// 270102_documentation
using System.Text.Json.Nodes;
using Shvlchck.CardMatches.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardTables.Tests;

/// <summary>Reading the file of a table, and what somebody is told whose file has a mistake.</summary>
public sealed class CardTableFileTests
{
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((CardTableFile.Format.CreateSchema(), $"schemas/{CardTableFile.Format.SchemaFileName}"));
    }

    [Theory]
    [InlineData("looks", "heart", "'looks' has no look with the name: heart.")]
    [InlineData("looks", "spentShard", "'looks' has no look with the name: spentShard.")]
    [InlineData("colors", "oak", "'colors' has no color with the name: oak.")]
    [InlineData("colors", "refusal", "'colors' has no color with the name: refusal.")]
    [InlineData("buttons", "endTurn", "'buttons' has no button with the name: endTurn.")]
    [InlineData("refusals", "isFrozen", "'refusals' has no refusal with the name: isFrozen.")]
    [InlineData("ends", "noLife", "'ends' has no end with the name: noLife.")]
    public void WhatIsMissingIsNamed(string group, string name, string expected)
    {
        string message = Read(file => file[group]!.AsObject().Remove(name));
        Assert.Matches("card-table[.]json, line [0-9]+, column [0-9]+: ", message);
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("buttons", "endTrun", "There is no button 'endTrun' in a match.")]
    [InlineData("events", "cardArrived", "There is no event 'cardArrived' in a match.")]
    public void WhatNobodyKnowsIsNamed(string group, string name, string expected)
    {
        Assert.Contains(expected, Read(file => file[group]!.AsObject().Add(name, file[group]!.AsObject().First().Value!.DeepClone())), StringComparison.Ordinal);
    }

    [Fact]
    public void EachKindThatStaysNeedsARow()
    {
        Assert.Contains("'own.rows' has no row with the name: tool.", Read(file => file["own"]!["rows"]!.AsObject().Remove("tool")), StringComparison.Ordinal);

        // The captain counts as a creature, so it lies among them.
        Assert.Contains(
            "There is no row 'captain' in the rules.",
            Read(file => file["own"]!["rows"]!.AsObject().Add("captain", file["own"]!["rows"]!["tool"]!.DeepClone())),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AGameWithShardsNeedsPlacesForThem()
    {
        Assert.Contains("'ownBar' needs 'shards', because the rules have shards.", Read(file => file["ownBar"]!.AsObject().Remove("shards")), StringComparison.Ordinal);
    }

    [Fact]
    public void ACardWithoutAGroupNeedsAColorAsAShard()
    {
        Assert.Contains("Say with 'colorWithoutGroup'", Read(file => file.Remove("colorWithoutGroup")), StringComparison.Ordinal);
    }

    [Fact]
    public void AStoneNeedsALookAndAColorThatAreThere()
    {
        Assert.Contains("There is no look 'plane' in 'looks'.", Read(file => file["stones"]![0]!["look"] = "plane"), StringComparison.Ordinal);
        Assert.Contains("There is no color 'grene' in 'colors'.", Read(file => file["stones"]![0]!["color"] = "grene"), StringComparison.Ordinal);
    }

    [Fact]
    public void AllMistakesAreToldAtOnce()
    {
        string message = Read(file =>
        {
            file["looks"]!.AsObject().Remove("heart");
            file["buttons"]!.AsObject().Remove("endTurn");
        });
        Assert.Equal(2, message.Split(Environment.NewLine).Length);
    }

    private static string Read(Action<JsonObject> change)
    {
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestTable.Load(TestGames.Forest, change));
        Assert.Equal(CardTableErrorCodes.WrongTable, exception.Code);
        return exception.Message;
    }
}
