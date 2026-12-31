// 261231_code
// 261231_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Effects;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

public sealed class EffectsCommandTests : IDisposable
{
    private static readonly string Engine = SavedSchema.FindRepository();

    private readonly TemporaryGames games = new();
    private readonly StringWriter output = new();
    private readonly StringWriter errors = new();

    public void Dispose()
    {
        games.Dispose();
    }

    [Fact]
    public void EveryEffectIsListedWithItsSentence()
    {
        Assert.Equal(ExitCode.Success, new EffectsCommand(output, errors).List(Engine));

        Assert.Equal("", errors.ToString());
        Assert.Contains("Light and moods", output.ToString());
        Assert.Contains("A small open flame with an uneasy light and rising sparks. (2D)", output.ToString());
    }

    [Theory]
    [InlineData("heavy-hit")]
    [InlineData("Heavy hit")]
    public void ACopyBringsItsSoundAndIsGoodData(string name)
    {
        string game = games.AddGame("First");
        UseRealSchemas(game);

        Assert.Equal(ExitCode.Success, Copy(name, game));

        Assert.True(File.Exists(Path.Combine(game, "src/data/sounds/heavy-hit.wav")));
        DataFolderReport report = DataFolderChecker.Check(Path.Combine(game, "src/data"));
        Assert.Empty(report.Problems);
        Assert.Equal(3, report.FileCount);
    }

    [Theory]
    [InlineData("healing", true)]
    [InlineData("torch", false)]

    // Footprints have no parts, only marks.
    [InlineData("footprints-in-sand", false)]
    public void ACopyOfAnEffectWithWordsSaysThatItNeedsAFont(string name, bool hasWords)
    {
        Assert.Equal(ExitCode.Success, Copy(name, games.AddGame("First")));

        Assert.Equal(hasWords, output.ToString().Contains("WordFont", StringComparison.Ordinal));
    }

    [Fact]
    public void ThunderThatNeverEndsIsBadData()
    {
        string game = games.AddGame("First");
        UseRealSchemas(game);
        Assert.Equal(ExitCode.Success, Copy("thunderstorm", game));
        string thunder = Path.Combine(game, "src/data/effects/sounds/thunder-over-the-hills.json");
        Assert.Equal(ExitCode.Success, new CheckCommand(output, errors).Run(game));

        File.Copy(Path.Combine(Engine, "editors/SFXEDTR/src/data/effects/sounds/steady-rain.json"), thunder, overwrite: true);

        Assert.Equal(ExitCode.Failed, new CheckCommand(output, errors).Run(game));
        Assert.Contains("goes on until a game stops it", errors.ToString());
    }

    [Fact]
    public void AGameOutsideTheEngineGetsOneToo()
    {
        string game = games.AddGameOutside("Far");

        Assert.Equal(ExitCode.Success, Copy("torch", game));

        Assert.True(File.Exists(Path.Combine(game, "src/data/effects/torch.json")));
        Assert.DoesNotContain("does not use", output.ToString());
    }

    [Fact]
    public void AGameWithoutTheLibraryIsToldAboutIt()
    {
        Assert.Equal(ExitCode.Success, Copy("torch", games.AddGame("First", hasLibrary: false)));

        Assert.Contains("does not use Shvlchck.Effects yet", output.ToString());
    }

    [Fact]
    public void AnotherFileIsReplacedOnlyWhenAsked()
    {
        string game = games.AddGame("First");
        string path = Path.Combine(game, "src/data/effects/torch.json");
        Copy("torch", game);
        string good = File.ReadAllText(path);
        File.WriteAllText(path, "{}");

        Assert.Equal(ExitCode.Failed, Copy("torch", game));
        Assert.Contains("--replace", errors.ToString());
        Assert.Equal("{}", File.ReadAllText(path));

        Assert.Equal(ExitCode.Success, new EffectsCommand(output, errors).Copy(Engine, "torch", game, canReplace: true));
        Assert.Equal(good, File.ReadAllText(path));
    }

    [Fact]
    public void AnUnknownEffectOrGameIsExplained()
    {
        Assert.Equal(ExitCode.Failed, Copy("tortch", games.AddGame("First")));
        Assert.Contains("There is no effect 'tortch'", errors.ToString());

        Assert.Equal(ExitCode.Failed, Copy("torch", games.Folder));
        Assert.Contains("There is no game in", errors.ToString());
    }

    [Fact]
    public void CheckFindsWhatASchemaCannotSay()
    {
        string game = games.AddGame("First");
        UseRealSchemas(game);
        Copy("torch", game);
        string path = Path.Combine(game, "src/data/effects/torch.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"color\": \"hot\"", "\"color\": \"hott\""));

        Assert.Equal(ExitCode.Failed, new CheckCommand(output, errors).Run(game));

        Assert.Contains("hott", errors.ToString());
    }

    private int Copy(string name, string game)
    {
        return new EffectsCommand(output, errors).Copy(Engine, name, game, canReplace: false);
    }

    /// <summary>Lets game.json name its schema, as the check command wants it.</summary>
    private void UseRealSchemas(string game)
    {
        File.Copy(Path.Combine(Engine, "schemas/game.schema.json"), Path.Combine(games.Folder, "schemas/game.schema.json"));
        string path = Path.Combine(game, "src/data/game.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("{ \"formatVersion\"", "{ \"$schema\": \"../../../../schemas/game.schema.json\", \"formatVersion\""));
    }
}
