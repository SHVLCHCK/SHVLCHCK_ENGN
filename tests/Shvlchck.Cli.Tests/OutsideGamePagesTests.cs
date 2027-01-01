// 270101_code
// 270101_documentation
using System.Net;
using System.Text.RegularExpressions;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Cli.Tests;

/// <summary>Finds commands that do not exist in the pages for games outside the engine's folder.</summary>
/// <remarks>OutsideGameBuildTests shows that these commands work in the folder of a game.</remarks>
public sealed partial class OutsideGamePagesTests
{
    private const string PromptPage = "docs/man/New-Game-Prompt.md";
    private const string SystemsPage = "docs/man/Engine-Systems.md";
    private const string InstructionsTemplate = "tools/Shvlchck.Cli/New/OutsideGame/AGENTS.md.template";

    [Theory]
    [InlineData(PromptPage)]
    [InlineData("docs/man/README.md")]
    [InlineData("docs/man/Command-Line.md")]
    [InlineData("docs/man/AI-Guide.md")]
    [InlineData(InstructionsTemplate)]
    public async Task TheHelpKnowsEveryCommand(string path)
    {
        using StringWriter help = new();
        using FakeDownloads downloads = new(HttpStatusCode.OK, []);
        await CommandLineTests.CreateCommandLine(downloads, help, TextWriter.Null).RunAsync(["help"]);

        string[] commands = [.. Commands().Matches(Read(path)).Select(match => match.Groups["command"].Value).Distinct()];

        Assert.NotEmpty(commands);
        Assert.All(commands, command => Assert.Matches($"(?m)^  {command}\\b", help.ToString()));
    }

    [Fact]
    public void ThePromptMakesTheGameInAFolderAndNamesTheGuide()
    {
        string prompt = Prompt().Match(Read(PromptPage)).Value;

        Assert.Contains("dotnet run --project tools/Shvlchck.Cli -- new <GameName> \"<folder for the game>\"", prompt);
        Assert.Contains("docs/man/AI-Guide.md", prompt);
        Assert.Contains("AGENTS.md", prompt);
    }

    [Fact]
    public void ThePromptPageGetsTheEngineFromItsRepository()
    {
        string page = Read(PromptPage);

        Assert.Contains("git clone https://github.com/SHVLCHCK/SHVLCHCK_ENGN", page);
        Assert.DoesNotContain("github.com/Shovelchick/", page);
    }

    /// <summary>An AI model takes a system that is not on the page for a missing one.</summary>
    [Fact]
    public void ThePageAboutSystemsNamesEveryLibraryOfTheEngine()
    {
        string page = Read(SystemsPage);
        string sourceFolder = Path.Combine(SavedSchema.FindRepository(), "src");
        string[] projects = Directory.GetFiles(sourceFolder, "*.csproj", SearchOption.AllDirectories);
        string[] libraries = [.. projects.Select(project => Path.GetFileNameWithoutExtension(project))];
        string[] missingLibraries = [.. libraries.Where(library => !page.Contains($"| `{library}`", StringComparison.Ordinal))];

        Assert.NotEmpty(libraries);
        Assert.True(
            missingLibraries.Length == 0,
            $"{SystemsPage} does not list {string.Join(", ", missingLibraries)}. Add a row to \"Systems that the engine has\", and remove "
                + "what is no longer missing from the table below it.");
    }

    /// <summary>The prompt is for the start, and the file in the game for everything that a user wishes later.</summary>
    [Fact]
    public void ThePromptAndTheNewGameHaveTheSameRuleAboutMissingSystems()
    {
        string[] ruleInPrompt = GetLinesBetween(Read(PromptPage), "ONLY THE ENGINE'S SYSTEMS:", "SPECIAL EFFECTS:");
        string[] ruleInGame = GetLinesBetween(Read(InstructionsTemplate), "## Only the engine's systems", "## The engine is read-only");

        Assert.NotEmpty(ruleInPrompt);
        Assert.Contains(ruleInPrompt, line => line.Contains(SystemsPage, StringComparison.Ordinal));
        Assert.Equal(ruleInPrompt, ruleInGame);
    }

    /// <summary>The part about effects follows the rule about missing systems, and nothing else stands before the rules.</summary>
    [Fact]
    public void ThePromptTellsTheAgentAboutTheEffects()
    {
        string[] part = GetLinesBetween(Read(PromptPage), "SPECIAL EFFECTS:", "PICTURES:");

        Assert.Contains("   dotnet run --project tools/Shvlchck.Cli -- effects", part);
        Assert.Contains("   dotnet run --project tools/Shvlchck.Cli -- effects <effect> \"<folder for the game>\"", part);
        Assert.Contains(part, line => line.Contains("Do not build an effect that it already has.", StringComparison.Ordinal));
        Assert.Contains("- List which effect plays at which moment.", Read(PromptPage).ReplaceLineEndings("\n").Split('\n'));
    }

    /// <summary>An agent looks into the library before it draws, and leaves our main characters alone.</summary>
    [Fact]
    public void ThePromptTellsTheAgentAboutThePictures()
    {
        string[] part = GetLinesBetween(Read(PromptPage), "PICTURES:", "RULES:");

        Assert.Contains("   dotnet run --project tools/Shvlchck.Cli -- pictures", part);
        Assert.Contains("   dotnet run --project tools/Shvlchck.Cli -- pictures <picture> \"<folder for the game>\"", part);
        Assert.Contains(part, line => line.StartsWith("- Reserved pictures are", StringComparison.Ordinal));
        Assert.Contains(part, line => line.StartsWith("- Draw a picture of your own only if", StringComparison.Ordinal));
    }

    private static string[] GetLinesBetween(string text, string firstLine, string lastLine)
    {
        return
        [
            .. text.ReplaceLineEndings("\n").Split('\n')
                .SkipWhile(line => line != firstLine)
                .Skip(1)
                .TakeWhile(line => line != lastLine)
                .Where(line => line.Length > 0),
        ];
    }

    private static string Read(string path)
    {
        return File.ReadAllText(Path.Combine(SavedSchema.FindRepository(), path));
    }

    [GeneratedRegex("--project engine -- (?<command>[a-z]+)")]
    private static partial Regex Commands();

    /// <summary>The first block of text, which people copy.</summary>
    [GeneratedRegex("```text.*?```", RegexOptions.Singleline)]
    private static partial Regex Prompt();
}
