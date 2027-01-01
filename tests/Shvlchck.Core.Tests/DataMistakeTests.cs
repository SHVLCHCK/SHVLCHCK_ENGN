// 270101_code
// 270101_documentation
namespace Shvlchck.Core.Tests;

/// <summary>The errors for mistakes that only a game can find in its files.</summary>
public sealed class DataMistakeTests
{
    [Fact]
    public void TheMessageNamesTheFile()
    {
        ShvlchckException error = DataMistake.In("rules.json", "'start' is not on the map. Write a place that the map has.");

        Assert.Equal("SHV3008: rules.json: 'start' is not on the map. Write a place that the map has.", error.Message);
        Assert.Equal("SHV3008", DataMistake.ErrorCode);
    }

    [Fact]
    public void AFileAndAMessageAreNeeded()
    {
        Assert.Throws<ArgumentException>(() => DataMistake.In("", "Something is wrong."));
        Assert.Throws<ArgumentException>(() => DataMistake.In("rules.json", " "));
    }
}
