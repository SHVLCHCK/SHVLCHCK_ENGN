// 270101_code
// 270101_documentation
using Shvlchck.Audio;
using Shvlchck.Cars;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Figures;
using Shvlchck.Graphics;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;
using Shvlchck.JointedFigures;
using Shvlchck.MapRooms;
using Shvlchck.Samples.Tests.Guide;
using Shvlchck.Scenes;
using Shvlchck.Tests.Shared;
using Shvlchck.Voices;

namespace Shvlchck.Samples.Tests;

/// <summary>
/// Whatever a player breaks, the original is used and the player hears about it. These are the kinds of files that Common Ground does not
/// have. Its own tests do the same with its files.
/// </summary>
public sealed class ChangedFilesOfEveryKindTests : IDisposable
{
    private const string Guide = "tests/Shvlchck.Samples.Tests/Guide/";
    private const string CommonGround = "games/Spaces/src/data";
    private const string LargePeople = "tests/Shvlchck.Figures.Tests/Data";

    /// <summary>The folder with the data, the file, what is in it, what the player makes of that, and how a game reads it.</summary>
    private static readonly Dictionary<string, (string Folder, string File, string Right, string Wrong, Action<GameData> Read)> Mistakes = new()
    {
        ["a car that changes its gears all the time"] = (
            Guide + "drive-game", "car.json", "\"shiftDownAt\": 0.6", "\"shiftDownAt\": 0.9", data => CarSettings.Load(data, "car.json")),
        ["a road that is checked by the game"] = (
            Guide + "drive-game", "drive.json", "\"edgeSurface\": \"curb\"", "\"edgeSurface\": \"lava\"",
            data => data.ReadChecked(() => DriveFile.Load(data))),
        ["a figure with its shoulders below its hips"] = (
            LargePeople, "figures/badger.json", "\"shouldersY\": 190", "\"shouldersY\": 10", data => FigureFile.Load(data, "figures/badger.json")),
        ["voices"] = (
            Guide + "voice-game", "voices/voices.json", "\"voices\"", "\"noises\"", data => VoiceBank.Load(data, "voices/voices.json")),
        ["an effect that starts after nothing"] = (
            Guide + "spell-game", "effects/frozen.json", "\"startAfter\": \"ice\"", "\"startAfter\": \"fire\"",
            data => Effect.Load(data, "effects/frozen.json")),
        ["an effect whose sound is missing"] = (
            Guide + "spell-game", "effects/frozen.json", "sounds/ice-grow.wav", "sounds/nowhere.wav",
            data => Effect.Load(data, "effects/frozen.json")),
        ["a chest that begins with something unknown"] = (
            Guide + "chest-game", "inventory.json", "\"begins\": { \"cheese\": 7", "\"begins\": { \"bread\": 7",
            data => InventoryFile.Load(data, "inventory.json")),
        ["a page without a place for the chest"] = (
            Guide + "chest-game", "bag-page.json", "\"chest\"", "\"cupboard\"",
            data => InventoryLookFile.Load(data, "bag-page.json", InventoryFile.Load(data, "inventory.json").CreateGrids().Grids)),
        ["a figure with a part on a joint that does not exist"] = (
            Guide + "robot-game", "figures/robot.json", "\"on\": \"antenna\"", "\"on\": \"nothing\"",
            data => JointedFigure.Load(data, "figures/robot.json", "figures/robot-movements.json")),
        ["a movement of a joint that does not exist"] = (
            Guide + "robot-game", "figures/robot-movements.json", "\"right-foot\": { \"move\": [4", "\"nothing\": { \"move\": [4",
            data => JointedFigure.Load(data, "figures/robot.json", "figures/robot-movements.json")),
        ["a model of nothing"] = (
            CommonGround, "levels/rooms-in-3d/placeholder_models.json", "\"shape\": \"box\"", "\"shape\": \"nothing\"",
            data => ModelsFile.Load(data, "levels/rooms-in-3d/placeholder_models.json")),
    };

    private readonly TemporaryFolder mods = new();

    public static TheoryData<string> MistakeNames => [.. Mistakes.Keys];

    /// <summary>Files that hold no text, by the folder with the data.</summary>
    public static TheoryData<string, string> BrokenFiles => new()
    {
        { Guide + "voice-game", "voices/voices.json" },
        { LargePeople, "art/badger.png" },
        { Guide + "chest-game", "inventory.json" },
        { CommonGround, "levels/rooms-in-3d/placeholder_models.json" },
        { "editors/Shelf/src/data", "fonts/roboto-bold.ttf" },
        { Guide + "spell-game", "sounds/ice-grow.wav" },
    };

    public void Dispose()
    {
        mods.Dispose();
    }

    [Theory]
    [MemberData(nameof(MistakeNames))]
    public void AMistakeGivesTheOriginal(string mistake)
    {
        (string folder, string file, string right, string wrong, Action<GameData> read) = Mistakes[mistake];
        string contents = File.ReadAllText(Path.Combine(FindFolder(folder), file));
        Assert.Contains(right, contents);
        File.WriteAllText(PrepareMod(file), contents.Replace(right, wrong, StringComparison.Ordinal));

        using GameData data = OpenWithMods(folder);
        read(data);

        Assert.Contains($"/{file}", Assert.Single(data.ChangeProblems));
    }

    [Theory]
    [MemberData(nameof(BrokenFiles))]
    public void AFileCutShortGivesTheOriginal(string folder, string file)
    {
        byte[] contents = File.ReadAllBytes(Path.Combine(FindFolder(folder), file));
        File.WriteAllBytes(PrepareMod(file), contents[..(contents.Length / 3)]);

        using GameData data = OpenWithMods(folder);
        Read(data, file);

        Assert.Contains($"/{file}", Assert.Single(data.ChangeProblems));
    }

    /// <summary>A scene is right by itself, and the story is not.</summary>
    [Fact]
    public void AStoryThatLeadsNowhereGivesTheOriginalScene()
    {
        const string Scene = "scenes/bucket.json";
        string folder = FindFolder(Guide + "market-game");
        File.WriteAllText(
            PrepareMod(Scene), File.ReadAllText(Path.Combine(folder, Scene)).Replace("\"goTo\": \"take\"", "\"goTo\": \"nowhere\""));

        // The font of the example is that of a new game.
        using GuideGameData game = new("market-game");
        game.Data.UseChangedFiles(mods.FullPath);
        StorySettings settings = new()
        {
            Cast = new Dictionary<string, SceneCastMember> { ["girl"] = new("Girl", StageSpot.Left), ["smith"] = new("Smith", StageSpot.Right) },
            Looks = [new SceneLook(game.Data.Read("market.json", MarketFile.Format).Box)],
        };
        Story story = Story.Load(game.Data, "story.json", settings, SceneFormat.Create(MarketJson.Default.SceneFile));

        Assert.True(StoryExplorer.Explore(story, startingFacts: [["has-bucket"]]).Mistakes.Count == 0);
        Assert.Contains($"/{Scene}", Assert.Single(game.Data.ChangeProblems));
    }

    [Fact]
    public void PronunciationsWithAnUnknownSoundGiveTheOriginal()
    {
        File.WriteAllText(
            PrepareMod("words.json"),
            File.ReadAllText(Path.Combine(FindFolder(Guide + "voice-game"), "words.json")).Replace("K L AA1 Z", "K L QQ1 Z"));
        File.Copy(Path.Combine(FindFolder(Guide + "voice-game"), "voices/voices.json"), mods.PathTo("voices.json"));

        using GameData data = OpenWithMods(Guide + "voice-game");
        VoiceBank.Load(data, "voices.json", "words.json");

        Assert.Contains("/words.json", Assert.Single(data.ChangeProblems));
    }

    private static void Read(GameData data, string file)
    {
        switch (Path.GetExtension(file))
        {
            case ".png":
                Image.Load(data, file);
                break;

            case ".wav":
                Sound.Load(data, file);
                break;

            case ".ttf":
                Font.LoadTrueType(data, file, lineHeight: 20, graphics: null);
                break;

            case ".json" when file.EndsWith("inventory.json", StringComparison.Ordinal):
                InventoryFile.Load(data, file);
                break;

            case ".json" when file.EndsWith("models.json", StringComparison.Ordinal):
                ModelsFile.Load(data, file);
                break;

            default:
                VoiceBank.Load(data, file);
                break;
        }
    }

    private static string FindFolder(string folder)
    {
        return Path.Combine(SavedSchema.FindRepository(), folder);
    }

    private GameData OpenWithMods(string folder)
    {
        GameData data = GameData.OpenFolder(FindFolder(folder));
        data.UseChangedFiles(mods.FullPath);
        return data;
    }

    private string PrepareMod(string name)
    {
        string path = mods.PathTo(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }
}
