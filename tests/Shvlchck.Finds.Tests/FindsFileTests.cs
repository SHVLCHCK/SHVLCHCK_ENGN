// 270101_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Finds.Tests;

/// <summary>Mistakes inside the finds file.</summary>
public sealed class FindsFileTests
{
    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((FindsFileContents.Format.CreateSchema(), "schemas/finds.schema.json"));
    }

    [Theory]
    [InlineData("\"needsThing\": \"gate-key\", \"lockedSays\"", "\"needsThing\": \"gate-kee\", \"lockedSays\"", "There is no thing 'gate-kee'")]
    [InlineData("\"usesItUp\": true", "\"usesItUp\": true, \"needsFacts\": [\"x\"] }, \"other\": { \"usesItUp\": true", "has 'usesItUp', but no 'needsThing'")]
    [InlineData("\"about\": \"It breaks in the lock.\", \"canBeSeveral\": true", "\"about\": \"It breaks in the lock.\"", "uses up 'small-key'")]
    [InlineData("\"about\": \"Sweet.\", \"canBeSeveral\": true", "\"about\": \"Sweet.\"", "'canBeSeveral'")]
    [InlineData("\"cake-chest\": { \"holds\": { \"cake\": 2, \"small-key\": 1 }, \"sets\": [\"opened-the-pantry\"] }", "\"cake-chest\": {}", "holds nothing and sets nothing")]
    [InlineData("\"small-door\": {", "\"cake-chest\": {", "is a chest and a door")]
    [InlineData("\"was-kind\": \"cake\"", "\"was-kind\": \"pie\"", "There is no thing 'pie'")]
    public void AWrongFileIsRefused(string old, string changed, string message)
    {
        string contents = TestFinds.Usual.Replace(old, changed, StringComparison.Ordinal);
        Assert.NotEqual(TestFinds.Usual, contents);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => TestFinds.Load(contents));

        Assert.Equal("SHV24001", mistake.Code);
        Assert.Contains(message, mistake.Message, StringComparison.Ordinal);
        Assert.Contains("finds.json, ", mistake.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRulesListEveryFactThatTheySet()
    {
        Assert.Superset(
            new HashSet<string> { "found-gate-key", "found-cake", "opened-key-chest", "opened-gate", "opened-the-pantry" },
            TestFinds.Load().ListFacts().ToHashSet());
    }
}
