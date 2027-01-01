// 270101_code
// 270101_documentation
namespace Shvlchck.Walk.Tests;

public sealed class WalkArgumentsTests
{
    [Theory]
    [InlineData("spaces/fights/from-above", true)]
    [InlineData("spaces/fights-of-snails", false)]
    [InlineData("spaces/map", true)]
    [InlineData("starter/title", false)]
    public void ANameChoosesAStopAndEverythingInside(string stop, bool isIncluded)
    {
        Assert.Equal(isIncluded, WalkArguments.Read(["spaces/fights", "spaces/map"]).Includes(stop));
    }

    [Fact]
    public void WithoutNamesTheWalkGoesEverywhere()
    {
        WalkArguments arguments = WalkArguments.Read([]);

        Assert.True(arguments.Includes("starter/title"));
        Assert.False(arguments.AcceptsResults);
    }

    [Fact]
    public void TheOptionIsNoName()
    {
        WalkArguments arguments = WalkArguments.Read(["--accept", "starter"]);

        Assert.True(arguments.AcceptsResults);
        Assert.Equal(["starter"], arguments.Names);
    }

    [Fact]
    public void AnUnknownOptionIsNamed()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => WalkArguments.Read(["--fast"]));

        Assert.Contains("'--fast'", error.Message, StringComparison.Ordinal);
    }
}
