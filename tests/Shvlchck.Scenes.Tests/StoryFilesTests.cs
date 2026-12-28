// 261228_code
// 261228_documentation
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Scenes.Tests;

/// <summary>Tests that a story is read from its files, and that each mistake is found with its place and with what to do about it.</summary>
public sealed class StoryFilesTests : IDisposable
{
    private const string Hello = "story/hello.json";
    private const string Next = "\"next\": [{ \"scene\": \"story/night.json\" }]";

    private static readonly StorySettings Settings = new()
    {
        Cast = TestStories.Cast,
        Looks = [new SceneLook(TestStories.Box), new SceneLook(TestStories.Box with { Width = 400f }, Name: "a narrow box")],
        Places = ["well", "shaft"],
        Sounds = ["knock"],
        Voices = ["whispering heroine", "smith"],
        Feelings = ["proud"],
        Faces = ["sad"],
    };

    private readonly TemporaryFolder folder = new();

    public StoryFilesTests()
    {
        foreach (string file in Directory.EnumerateFiles(TestStories.DataFolder, "*", SearchOption.AllDirectories))
        {
            string copy = folder.PathTo(Path.GetRelativePath(TestStories.DataFolder, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
    }

    public void Dispose()
    {
        folder.Dispose();
    }

    /// <summary>When a record in the folder Files changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        SavedSchema.AssertAreCurrent(
            (SceneFormat.Usual.CreateSchema(), "schemas/scene.schema.json"), (StoryFile.Format.CreateSchema(), "schemas/story.schema.json"));
    }

    [Fact]
    public void AStoryIsReadWithAllItsScenes()
    {
        Story story = Load(Settings);

        Assert.Equal(Hello, story.FirstScene);
        Assert.Equal(["night"], story.Endings);
        Assert.Equal(["has-bucket"], story.Facts);
        Assert.Equal("Smith", story.Scenes[Hello].Conversation.Parts["hello"].Lines[0].Who);
        Assert.Empty(StoryExplorer.Explore(story).Mistakes);
    }

    [Theory]
    [InlineData("\"who\": \"smith\", \"feels\"", "\"who\": \"tailor\", \"feels\"", "There is no person 'tailor'")]
    [InlineData("\"voice\": \"whispering heroine\"", "\"voice\": \"nobody\"", "There is no voice 'nobody'")]
    [InlineData("\"feeling\": \"proud\"", "\"feeling\": \"scared\"", "There is no feeling 'scared'")]
    [InlineData("\"feels\": \"sad\"", "\"feels\": \"proud\"", "There is no face for the feeling 'proud'")]
    [InlineData("\"changePlace\": \"well\"", "\"changePlace\": \"moon\"", "There is no place 'moon'")]
    [InlineData("\"playSound\": \"knock\"", "\"playSound\": \"bang\"", "There is no sound 'bang'")]
    [InlineData("{ \"playSound\": \"knock\" }", "{ \"playSound\": \"knock\", \"wait\": 1 }", "exactly one of")]
    [InlineData("{ \"playSound\": \"knock\" }", "{ \"playSound\": \"knock\", \"at\": \"left\" }", "needs 'enter'")]
    [InlineData("{ \"playSound\": \"knock\" }", "{ \"lookAt\": \"smith\" }", "both of them need 'who'")]
    [InlineData("\"lookAt\": \"smith\"", "\"lookAt\": \"heroine\"", "look at themselves")]
    [InlineData(Next, "\"next\": []", "always goes on")]
    [InlineData(Next, "\"next\": [{ \"scene\": \"story/hello.json\" }]", "cannot lead to itself")]
    [InlineData(Next, "\"next\": [{ \"scene\": \"story.json\" }]", "There is no scene in story.json with the name 'story.json'")]
    [InlineData(Next, Next + ", \"ending\": \"night\"", "either 'next' or 'ending'")]
    [InlineData(Next, "\"next\": [{ \"scene\": \"story/night.json\" }, { \"scene\": \"story/night.json\", \"needs\": [\"x\"] }]", "sets the fact 'x'")]
    [InlineData("It has a hole.", "It has a hole, and another one, and a third, and I can see the moon through it.", "with a narrow box, but only 3 fit")]
    public void AMistakeIsReportedWithItsPlace(string oldText, string newText, string expected)
    {
        Replace(Hello, oldText, newText);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load(Settings));

        Assert.Equal("SHV15001", exception.Code);
        Assert.Contains(expected, exception.Message);
        Assert.Matches($"{Hello}: line \\d+", exception.Message);
    }

    [Fact]
    public void AListWithTheSameSceneTwiceIsWrong()
    {
        Replace("story.json", "\"story/night.json\"", "\"story/hello.json\"");

        Assert.Equal("SHV15001", Assert.Throws<ShvlchckException>(() => Load(Settings)).Code);
    }

    /// <summary>What a game does not name is not checked, except places, because a scene cannot change to one that nobody has.</summary>
    [Fact]
    public void AGameWithoutSoundsVoicesOrFacesNamesNone()
    {
        StorySettings few = new() { Cast = TestStories.Cast, Looks = Settings.Looks, Places = Settings.Places };

        Assert.Equal(Hello, Load(few).FirstScene);
        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => Load(few with { Places = null }));
        Assert.Contains("'Places'", exception.Message);
    }

    [Fact]
    public void AStoryWithDirectionsOfTheGameIsReadAndChecked()
    {
        Replace(Hello, "{ \"playSound\": \"knock\" }", "{ \"lock\": \"smith\" }");
        Assert.Contains("lock", Assert.Throws<ShvlchckException>(() => Load(Settings)).Message);

        Story story = LoadWithLocks();
        Assert.True(LockDirection.IsLocked(StoryProgress.Begin(story).Stage, "smith"));

        Replace(Hello, "{ \"lock\": \"smith\" }", "{ \"lock\": \"tailor\" }");
        Assert.Contains("There is no person 'tailor'", Assert.Throws<ShvlchckException>(LoadWithLocks).Message);
    }

    private Story LoadWithLocks()
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return Story.Load(data, "story.json", Settings, SceneFormat.Create(LockJson.Default.SceneFile));
    }

    private Story Load(StorySettings settings)
    {
        using GameData data = GameData.OpenFolder(folder.FullPath);
        return Story.Load(data, "story.json", settings);
    }

    private void Replace(string file, string oldText, string newText)
    {
        string contents = File.ReadAllText(folder.PathTo(file));
        Assert.Contains(oldText, contents);
        File.WriteAllText(folder.PathTo(file), contents.Replace(oldText, newText, StringComparison.Ordinal));
    }
}
