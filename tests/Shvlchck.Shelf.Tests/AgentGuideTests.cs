// 261229_code
// 261229_documentation
using System.Text.RegularExpressions;
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed partial class AgentGuideTests
{
    private static readonly string Document = File.ReadAllText(Path.Combine(SavedSchema.FindRepository(), AgentGuide.RelativePath));

    private static readonly PromptValues Values = new()
    {
        Title = "Star Catch",
        Author = "Zoë",
        Version = "1.0.0.0",
        Name = "StarCatch",
        EngineFolder = @"C:\SHVLCHCK",
        GameFolder = @"D:\my games\StarCatch",
    };

    [Theory]
    [InlineData("## What an AI agent is")]
    [InlineData("## Programs that can do it")]
    [InlineData(AgentGuide.StepsHeading)]
    [InlineData("## Without the shelf")]
    [InlineData(AgentGuide.PromptHeading)]
    [InlineData("## What it asks for on the way")]
    [InlineData("## How to go on")]
    [InlineData("## Keep a version that works")]
    [InlineData("## When it is stuck, or says it is done although it is not")]
    public void TheDocumentHasEveryPart(string heading)
    {
        Assert.Contains($"\n{heading}\n", Document.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void TheStepsAreReadWithoutTheMarksOfTheDocument()
    {
        AgentGuide guide = AgentGuide.Read(Document);

        Assert.InRange(guide.Steps.Count, 6, 10);
        Assert.All(guide.Steps, step => Assert.DoesNotMatch(@"\*\*|`|\]\(", step));
        Assert.Contains(guide.Steps, step => step.Contains("Copy game generation prompt", StringComparison.Ordinal));
        Assert.Contains(guide.Steps, step => step.Contains("start/Windows/Shelf.cmd", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCopiedPromptHasNoBlanksLeft()
    {
        AgentGuide guide = AgentGuide.Read(Document);
        Assert.NotEmpty(Blanks().Matches(guide.Prompt));

        string prompt = guide.Fill(Values);

        // The one blank that stays is filled in by the agent itself, once for each effect that it copies.
        Assert.Equal(["<effect>"], Blanks().Matches(prompt).Select(blank => blank.Value));
        Assert.Contains("THE GAME: " + AgentGuide.NotDescribed + "\n\nTitle: Star Catch\nMade by: Zoë\nVersion: 1.0.0.0\n", prompt);
        Assert.Contains("Name: StarCatch\n", prompt);
        Assert.Contains("Folder of the engine: C:\\SHVLCHCK\n", prompt);
        Assert.Contains("Folder for the game: D:\\my games\\StarCatch\n", prompt);
        Assert.Contains("-- new StarCatch \"D:\\my games\\StarCatch\"", prompt);
        Assert.DoesNotContain("\nDESCRIPTION:", prompt);
        Assert.DoesNotContain("\nRESOURCES:", prompt);
        Assert.DoesNotContain("\nSubtitle:", prompt);
        Assert.DoesNotContain("\n\n\n", prompt);
    }

    /// <summary>Below the lines about the game, the shelf changes nothing but the name and the folder of the game.</summary>
    [Fact]
    public void TheCopiedPromptIsThePromptOfThePage()
    {
        AgentGuide guide = AgentGuide.Read(Document);
        string page = Document.ReplaceLineEndings("\n");
        int start = page.IndexOf("\nSETUP:\n", StringComparison.Ordinal);
        int end = page.IndexOf("\n```\n", start, StringComparison.Ordinal);

        string prompt = guide.Fill(Values);

        Assert.Equal(
            page[start..end].Replace("<GameName>", Values.Name).Replace("<folder for the game>", Values.GameFolder),
            prompt[prompt.IndexOf("\nSETUP:\n", StringComparison.Ordinal)..]);
        Assert.Contains("\nSPECIAL EFFECTS:\n", prompt);
        Assert.Contains("-- effects <effect> \"D:\\my games\\StarCatch\"", prompt);
    }

    [Fact]
    public void EverythingThatWasFilledInIsInThePrompt()
    {
        AgentGuide guide = AgentGuide.Read(Document);

        string prompt = guide.Fill(Values with
        {
            Summary = "Catch stars",
            Description = "Ten stars a round.\r\n\r\nName: not this\r\n",
            Subtitle = "Catch them all",
            Resources = ["- a.png: use it in the game.", "- b.wav: music or sound."],
        });

        Assert.Contains(
            "THE GAME: Catch stars\n\nDESCRIPTION:\nTen stars a round.\n\nName: not this\n\n"
                + "RESOURCES:\n- a.png: use it in the game.\n- b.wav: music or sound.\n\n"
                + "Title: Star Catch\nSubtitle: Catch them all\nMade by: Zoë\n",
            prompt);
    }

    [Fact]
    public void ADescriptionWithoutASummaryIsPointedTo()
    {
        AgentGuide guide = AgentGuide.Read(Document);

        string prompt = guide.Fill(Values with { Description = "Ten stars." });

        Assert.Contains("THE GAME: " + AgentGuide.SeeDescription + "\n\nDESCRIPTION:\nTen stars.\n\nTitle:", prompt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ABlankIsNeverLeftEmpty(string title)
    {
        AgentGuide guide = AgentGuide.Read(Document);

        Assert.ThrowsAny<ArgumentException>(() => guide.Fill(Values with { Title = title }));
    }

    [Theory]
    [InlineData("# Nothing", "numbered list")]
    [InlineData("## From nothing to a game\n1. Do it.\n", "block of text")]
    public void ADocumentWithoutAPartSaysWhich(string document, string part)
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => AgentGuide.Read(document));

        Assert.Contains(part, error.Message);
    }

    [GeneratedRegex("<[^>\n]+>")]
    private static partial Regex Blanks();
}
