// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;

namespace Shvlchck.CallASpade.Tests;

/// <summary>A mistake in the files of the story, the lines or the music is named when the game starts.</summary>
public sealed class StoryFileTests
{
    [Theory]
    [InlineData("story.json", "\"The smith\": \"conversations/smith.json\"", "\"The miller\": \"conversations/smith.json\"", "The miller")]
    [InlineData("lines.json", "\"The smith\": {", "\"The miller\": {", "The miller")]
    [InlineData("music.json", "\"badger\": \"badger\"", "\"badger\": \"wolf\"", "wolf")]
    [InlineData("music.json", "\"slyGuest\": \"The badger\"", "\"slyGuest\": \"The wolf\"", "The wolf")]
    public void TheMistakeIsNamed(string file, string oldText, string newText, string named)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(file, oldText, newText);

        ShvlchckException exception = Assert.ThrowsAny<ShvlchckException>(
            () => HeadlessGame.Start(start => new CallASpadeGame(start), data: folder.Data).Dispose());

        Assert.Contains(named, exception.Message);
    }
}
