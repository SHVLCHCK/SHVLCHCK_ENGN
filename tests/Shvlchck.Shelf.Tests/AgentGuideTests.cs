// 261228_code
// 261228_documentation
using System.Text.RegularExpressions;
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed partial class AgentGuideTests
{
    private static readonly string Document = File.ReadAllText(Path.Combine(SavedSchema.FindRepository(), AgentGuide.RelativePath));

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
        Assert.Contains(guide.Steps, step => step.Contains("Copy the prompt", StringComparison.Ordinal));
    }

    [Fact]
    public void TheCopiedPromptHasNoBlanksLeft()
    {
        AgentGuide guide = AgentGuide.Read(Document);
        Assert.NotEmpty(Blanks().Matches(guide.Prompt));

        string prompt = guide.Fill("Catch stars", "Zoë", "StarCatch", @"C:\SHVLCHCK", @"D:\my games\StarCatch");

        Assert.Empty(Blanks().Matches(prompt));
        Assert.Contains("THE GAME: Catch stars\n", prompt);
        Assert.Contains("Name: StarCatch\n", prompt);
        Assert.Contains("Made by: Zoë\n", prompt);
        Assert.Contains("Folder of the engine: C:\\SHVLCHCK\n", prompt);
        Assert.Contains("Folder for the game: D:\\my games\\StarCatch\n", prompt);
        Assert.Contains("-- new StarCatch \"D:\\my games\\StarCatch\"", prompt);
    }

    [Fact]
    public void TheDetailsAreInThePromptWithTheirLines()
    {
        AgentGuide guide = AgentGuide.Read(Document);

        string prompt = guide.Fill("Catch stars", "Zoë", "StarCatch", "engine", "game", "Ten stars a round.\r\n\r\nName: not this\r\n");

        Assert.Contains("THE GAME: Catch stars\n\nDETAILS:\nTen stars a round.\n\nName: not this\n\nName: StarCatch\n", prompt);
    }

    [Fact]
    public void WithoutDetailsNothingIsLeftOfTheirLine()
    {
        AgentGuide guide = AgentGuide.Read(Document);
        Assert.Contains("\nDETAILS: <", guide.Prompt);

        string prompt = guide.Fill("Catch stars", "Zoë", "StarCatch", "engine", "game", "  ");

        Assert.Contains("THE GAME: Catch stars\n\nName: StarCatch\n", prompt);
        Assert.DoesNotContain("DETAILS", prompt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ABlankIsNeverLeftEmpty(string idea)
    {
        AgentGuide guide = AgentGuide.Read(Document);

        Assert.ThrowsAny<ArgumentException>(() => guide.Fill(idea, "Zoë", "StarCatch", "engine", "game"));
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
