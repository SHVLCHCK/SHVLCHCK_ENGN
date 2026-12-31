// 261231_code
// 261226_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Tests.Data;

public sealed class NamesTests
{
    [Theory]
    [InlineData("game.json")]
    [InlineData("art/red-ball.2x.png")]
    [InlineData("levels/01/map.json")]
    [InlineData("console.txt")]
    [InlineData("placeholder_lamp.png")]
    [InlineData("cellar/placeholder_small-lamp.png")]
    public void GoodNamesAreAllowed(string name)
    {
        Assert.Null(DataNames.FindMistake(name));
    }

    [Theory]
    [InlineData("Game.json", "Use 'game.json'.")]
    [InlineData("red ball.png", "Use 'red-ball.png'.")]
    [InlineData("red_ball.png", "Use 'red-ball.png'.")]
    [InlineData("art/Placeholder_Big Lamp.png", "Use 'art/placeholder_big-lamp.png'.")]
    [InlineData("old_art/ball.png", "Use 'old-art/ball.png'.")]
    [InlineData("placeholder_red_ball.png", "Use 'placeholder_red-ball.png'.")]
    [InlineData("placeholder_.png", "Names use only lowercase letters")]
    [InlineData("placeholder_art/ball.png", "Only the beginning placeholder_ has an underscore")]
    [InlineData("a//b.png", "Names use only lowercase letters")]
    [InlineData("a/./b.png", "Names use only lowercase letters")]
    [InlineData("a.", "Names use only lowercase letters")]
    [InlineData("größe.png", "Names use only lowercase letters")]
    [InlineData("game.json\n", "Names use only lowercase letters")]
    [InlineData("art/nul.png", "does not work on Windows, which keeps the name 'nul'")]
    [InlineData("com1/a.png", "does not work on Windows")]
    public void OtherNamesAreExplained(string name, string expectedMessage)
    {
        Assert.Contains(expectedMessage, DataNames.FindMistake(name));
    }

    [Theory]
    [InlineData("widht", "width")]
    [InlineData("Width", "width")]
    [InlineData("titel", "title")]
    [InlineData("steps", null)]
    [InlineData("x", null)]
    public void OnlyACloseNameIsSuggested(string typedName, string? expected)
    {
        Assert.Equal(expected, CloseName.Find(typedName, ["title", "width", "height", "stepsPerSecond"]));
    }
}
