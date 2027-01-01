// 270101_code
// 261230_documentation
using Shvlchck.Cli.New.Corners;

namespace Shvlchck.Cli.Tests;

public sealed class CornerMarksTests
{
    private const string Code = """
        // 270101_code
        // 261230_documentation
        internal sealed class Game
        {
            // Only with the lane.
            private int coins;

            // Only with the green, the yard or the lane. It counts from 1.
            private int round;

            private int step;

            // Only with the hillside.
            private void Jump()
            {
                step++;
            }
        }

        """;

    [Fact]
    public void AMarkedParagraphStaysOnlyWithItsCorners()
    {
        Assert.Equal(
            """
            // 270101_code
            // 261230_documentation
            internal sealed class Game
            {
                // It counts from 1.
                private int round;

                private int step;
            }

            """.ReplaceLineEndings("\n"),
            Apply(Code, "yard"));
    }

    /// <summary>A using line has no paragraph of its own, so its mark counts only for that line.</summary>
    [Fact]
    public void AMarkAboveAUsingLineIsOnlyForThatLine()
    {
        const string code = "// Only with the lane.\nusing Shvlchck.Quests;\nusing Shvlchck.Core;\n\nnamespace Games;\n";

        Assert.Equal("using Shvlchck.Core;\n\nnamespace Games;\n", Apply(code, "yard"));
        Assert.Equal("using Shvlchck.Quests;\nusing Shvlchck.Core;\n\nnamespace Games;\n", Apply(code, "lane"));
    }

    [Fact]
    public void WithAllCornersOnlyTheMarksGo()
    {
        string code = Apply(Code, "green", "hillside", "yard", "lane")!;

        Assert.DoesNotContain("Only with", code);
        Assert.Contains("coins", code);
        Assert.Contains("Jump", code);
    }

    [Theory]
    [InlineData("// Only with the lane.", "lane", true)]
    [InlineData("// Only with the lane.", "green", false)]
    [InlineData("// Only in Common Ground.", "lane", false)]
    [InlineData("// Only for tests.", "green", true)]
    public void AMarkBelowTheDatesIsForTheWholeFile(string mark, string corner, bool stays)
    {
        string? code = Apply($"// 270101_code\n// 261230_documentation\n{mark}\nusing System;\n\ninternal sealed class Story;\n", corner);

        Assert.Equal(stays, code is not null);
        Assert.True(!stays || code!.Contains("class Story", StringComparison.Ordinal));
    }

    [Fact]
    public void ARecordWithoutItsOnlyMemberEndsWithItsParameters()
    {
        string code = "internal sealed record Tools(\n    int Step)\n{\n    // Only with the lane.\n    public int Story { get; init; }\n}\n";

        Assert.Equal("internal sealed record Tools(\n    int Step);\n", Apply(code, "green"));
    }

    private static string? Apply(string code, params string[] corners)
    {
        return CornerMarks.Apply(code.ReplaceLineEndings("\n"), corners);
    }
}
