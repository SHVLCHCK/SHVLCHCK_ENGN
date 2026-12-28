// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests that a mistake in a file stops the game at its start, and that the message says where it is.</summary>
public sealed class GameFilesCheckTests
{
    private const string Scene = "story/first-jar.json";

    [Theory]
    [InlineData(Scene, "\"who\": \"smith\", \"says\": \"Mind the third", "\"who\": \"smiht\", \"says\": \"Mind the third", "There is no person 'smiht'")]
    [InlineData(Scene, "\"feeling\": \"afraid\"", "\"feeling\": \"scared\"", "There is no feeling 'scared'")]
    [InlineData(Scene, "\"feeling\": \"afraid\"", "\"voice\": \"nobody\"", "There is no voice 'nobody'")]
    [InlineData(Scene, "\"changePlace\": \"shaft\"", "\"changePlace\": \"moon\"", "There is no place 'moon'")]
    [InlineData(Scene, "\"playSound\": \"knock\"", "\"playSound\": \"bang\"", "There is no sound 'bang'")]
    [InlineData(Scene, "{ \"leave\": \"smith\" }", "{ \"leave\": \"smith\", \"wait\": 1 }", "exactly one of")]
    [InlineData(Scene, "{ \"leave\": \"smith\" }", "{ \"leave\": \"smith\", \"at\": \"left\" }", "needs 'enter'")]
    [InlineData(Scene, "{ \"leave\": \"smith\" }", "{ \"lookAt\": \"smith\" }", "both of them need 'who'")]
    [InlineData(Scene, "\"who\": \"heroine\", \"lookAt\": \"well digger\"", "\"who\": \"heroine\", \"lookAt\": \"heroine\"", "look at themselves")]
    [InlineData(Scene, "\"next\": [{ \"scene\": \"story/the-promise.json\" }]", "\"next\": []", "always goes on")]
    [InlineData(Scene, "\"next\": [{ \"scene\": \"story/the-promise.json\" }]", "\"next\": [{ \"scene\": \"story/first-jar.json\" }]", "cannot lead to itself")]
    [InlineData(Scene, "\"next\": [{ \"scene\": \"story/the-promise.json\" }]", "\"title\": \"Mud\"", "either 'next' or 'ending'")]
    [InlineData(Scene, "\"next\": [{ \"scene\": \"story/the-promise.json\" }]", "\"next\": [{ \"scene\": \"cast.json\" }, { \"scene\": \"stage.json\", \"needs\": [\"x\"] }]", "sets the fact 'x'")]
    [InlineData(Scene, "It jumped, and then it talked.", "It jumped, and then it talked. It jumped, and then it talked. It jumped, and then it "
        + "talked. It jumped, and then it talked. It jumped, and then it talked. It jumped, and then it talked.", "but only 3 fit into the box")]
    [InlineData("menus.json", "\"deep-water\": {", "\"dry-water\": {", "There is no ending 'dry-water'")]
    [InlineData("menus.json", "\"deep-water\": {", "\"dry-water\": {", "The ending 'deep-water' has no screen")]
    [InlineData("cast.json", "\"echo\": \"jar\"", "\"echo\": \"cave\"", "There is no echo 'cave'")]
    [InlineData("places.json", "\"echo\": \"well\"", "\"echo\": \"cave\"", "There is no echo 'cave'")]
    [InlineData("stage.json", "\"titlePlace\": \"well\"", "\"titlePlace\": \"moon\"", "There is no place 'moon'")]
    [InlineData("places.json", "\"picture\": \"den\"", "\"picture\": \"cellar\"", "There is no painted place 'cellar'")]
    [InlineData("places.json", "\"light\": \"evening\"", "\"light\": \"noon\"", "There is no light 'noon'")]
    [InlineData("places.json", "\"thing\": \"moon\"", "\"thing\": \"sun\"", "'sun'")]
    [InlineData("places.json", "\"place\": \"den with two halves\"", "\"place\": \"room\"", "'room' has another echo")]
    [InlineData("places.json", "\"badger-heard-its-mother\"", "\"nobody-knows\"", "There is no fact 'nobody-knows'")]
    [InlineData(Scene, "\"open\": \"well digger\"", "\"open\": \"smith\"", "There is no jar in cast.json with the name 'smith'")]
    [InlineData(Scene, "\"feels\": \"touched\"", "\"feels\": \"sentimental\"", "There is no face for the feeling 'sentimental'")]
    [InlineData(Scene, "{ \"leave\": \"smith\" }", "{ \"feels\": \"sad\" }", "need 'who'")]
    [InlineData("faces.json", "\"whisper\": {", "\"murmur\": {", "The feeling 'whisper' of the voices has no face")]
    [InlineData("faces.json", "\"badger\": {", "\"bear\": {", "There is no person 'bear'")]
    [InlineData("cast.json", "\"jar\": { \"opensByItself\": true }", "\"jar\": { \"opensByItself\": true }, \"person\": "
        + "{ \"figure\": \"figures/smith.json\", \"room\": 200, \"depth\": 1 }", "either 'person' or 'jar'")]
    [InlineData("places.json", "\"sound\": \"rain\"", "\"sound\": \"hail\"", "There is no sound")]
    [InlineData("places.json", "\"steps\": \"step-grass\"", "\"steps\": \"step-sand\"", "There is no sound")]
    [InlineData("sounds.json", "\"waxOff\": \"wax-off\"", "\"waxOff\": \"wax-gone\"", "There is no sound")]
    [InlineData("menus.json", "\"scene\": \"story/the-stone.json\"", "\"scene\": \"cast.json\"", "no scene in story.json")]
    [InlineData("menus.json", "\"voice\": \"well digger\"", "\"voice\": \"tailor\"", "tailor")]
    public void AMistakeIsReportedWithItsPlace(string file, string oldText, string newText, string expected)
    {
        using TemporaryGameFolder folder = new();

        if (newText == "\"title\": \"Mud\"")
        {
            // Without what follows, the scene has neither of both.
            folder.Replace(file, ",\n  " + oldText, "");
        }
        else
        {
            folder.Replace(file, oldText, newText);
        }

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Contains(exception.Code, new[] { "WELLSPOKEN1", "SHV15001" });
        Assert.Contains(expected, exception.Message);
        Assert.Matches($"{file}: line \\d+", exception.Message);
    }

    [Fact]
    public void SomebodyWithoutAVoiceStopsTheGame()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("voices/voices.json", "\"name\": \"smith\"", "\"name\": \"tailor\"");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Equal("WELLSPOKEN1", exception.Code);
        Assert.Matches("cast.json: line \\d+.*There is no voice 'smith'", exception.Message);
    }

    [Fact]
    public void ATextThatDoesNotFitWithLargeWordsStopsTheGame()
    {
        using TemporaryGameFolder folder = new();

        // Only the words of the large size get bigger.
        folder.Replace("reading.json", "\"text\": { \"lineHeight\": 48", "\"text\": { \"lineHeight\": 160");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        // The scenes are checked before all other texts.
        Assert.Contains("with large words", exception.Message);
    }

    [Fact]
    public void TheEngineFindsDeadEndsInAScene()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(Scene, "\"goTo\": \"good-wax\"", "\"goTo\": \"gone\"");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Equal("SHV11001", exception.Code);
        Assert.Contains("gone", exception.Message);
    }
}
