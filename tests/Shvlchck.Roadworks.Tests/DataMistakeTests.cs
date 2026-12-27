// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Files;

namespace Shvlchck.Roadworks.Tests;

/// <summary>Mistakes that no schema finds must still say which file and which value to correct.</summary>
public sealed class DataMistakeTests
{
    [Theory]
    [InlineData("car.json", "\"slidingSlip\": 0.5", "\"slidingSlip\": 0.1", "'tires.slidingSlip'")]
    [InlineData("car.json", "\"shiftDownAt\": 0.6", "\"shiftDownAt\": 0.9", "'engine.shiftDownAt'")]
    [InlineData("car.json", "\"topSpeed\": 25", "\"topSpeed\": 12", "'engine.gears[1].topSpeed'")]
    public void TwoValuesThatDoNotFitTogetherAreRefused(string fileName, string oldText, string newText, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(fileName, oldText, newText);
        using GameData data = GameData.OpenFolder(folder.Path);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameFiles.Read(data));

        Assert.Equal("ROADWORKS1", exception.Code);
        Assert.Contains(fileName, exception.Message, StringComparison.Ordinal);
        Assert.Contains(expected, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACameraWithoutAViewIsRefused()
    {
        using TemporaryGameFolder folder = new();
        File.WriteAllText(Path.Combine(folder.Path, "camera.json"), "{ \"formatVersion\": 1, \"views\": [] }");
        using GameData data = GameData.OpenFolder(folder.Path);

        Assert.Equal("ROADWORKS1", Assert.Throws<ShvlchckException>(() => GameFiles.Read(data)).Code);
    }
}
