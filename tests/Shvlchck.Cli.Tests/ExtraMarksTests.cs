// 270101_code
// 270101_documentation
using Shvlchck.Cli.New;

namespace Shvlchck.Cli.Tests;

public sealed class ExtraMarksTests
{
    private const string Code = """
        // 270101_code
        // 261230_documentation
        internal sealed class Game
        {
            // Only with the times.
            private int coins;

            // Only with the music, the pictures or the times. It counts from 1.
            private int round;

            private int step;

            // Only with the weather.
            private void Jump()
            {
                step++;
            }
        }

        """;

    [Fact]
    public void AMarkedParagraphStaysOnlyWithItsExtras()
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
            Apply(Code, "pictures"));
    }

    /// <summary>A using line has no paragraph of its own, so its mark counts only for that line.</summary>
    [Fact]
    public void AMarkAboveAUsingLineIsOnlyForThatLine()
    {
        const string code = "// Only with the times.\nusing Shvlchck.Quests;\nusing Shvlchck.Core;\n\nnamespace Games;\n";

        Assert.Equal("using Shvlchck.Core;\n\nnamespace Games;\n", Apply(code, "pictures"));
        Assert.Equal("using Shvlchck.Quests;\nusing Shvlchck.Core;\n\nnamespace Games;\n", Apply(code, "times"));
    }

    [Fact]
    public void WithAllExtrasOnlyTheMarksGo()
    {
        string code = Apply(Code, "music", "weather", "pictures", "times")!;

        Assert.DoesNotContain("Only with", code);
        Assert.Contains("coins", code);
        Assert.Contains("Jump", code);
    }

    [Theory]
    [InlineData("// Only with the times.", "times", true)]
    [InlineData("// Only with the times.", "music", false)]
    [InlineData("// Only for tests.", "music", true)]
    public void AMarkBelowTheDatesIsForTheWholeFile(string mark, string extra, bool stays)
    {
        string? code = Apply($"// 270101_code\n// 261230_documentation\n{mark}\nusing System;\n\ninternal sealed class Story;\n", extra);

        Assert.Equal(stays, code is not null);
        Assert.True(!stays || code!.Contains("class Story", StringComparison.Ordinal));
    }

    private static string? Apply(string code, params string[] extras)
    {
        return ExtraMarks.Apply(code.ReplaceLineEndings("\n"), extras);
    }
}
