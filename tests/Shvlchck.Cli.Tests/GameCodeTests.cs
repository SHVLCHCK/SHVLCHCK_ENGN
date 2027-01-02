// 270102_code
// 270102_documentation
using Shvlchck.Cli.New;

namespace Shvlchck.Cli.Tests;

/// <summary>Looking for words in the code of a game and of the engine.</summary>
public sealed class GameCodeTests
{
    /// <summary>Git gives files Windows line endings on some computers. A list of all data files must not count as using them there either.</summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void AListForReadingJsonUsesNothing(string lineEnding)
    {
        string code = string.Join(lineEnding, "[JsonSerializable(typeof(RoomsLook))]", "[JsonSerializable(typeof(CardsLook))]", "internal partial class LooksJson;", "");

        Assert.Equal(["LooksJson", "class", "internal", "partial"], GameCode.FindWords(code).Order(StringComparer.Ordinal));
    }
}
