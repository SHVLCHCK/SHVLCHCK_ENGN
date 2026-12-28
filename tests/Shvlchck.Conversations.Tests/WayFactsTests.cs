// 261228_code
// 261228_documentation
namespace Shvlchck.Conversations.Tests;

public sealed class WayFactsTests
{
    [Theory]
    [InlineData(null, null, true)]
    [InlineData("", "", true)]
    [InlineData("found", null, true)]
    [InlineData("found told", null, true)]
    [InlineData("found lost", null, false)]
    [InlineData(null, "lost", true)]
    [InlineData(null, "lost told", false)]
    [InlineData("found", "told", false)]
    [InlineData("found", "lost", true)]
    public void AWayIsOpenWithAllThatItNeedsAndNothingThatClosesIt(string? needs, string? unless, bool isOpen)
    {
        HashSet<string> facts = ["found", "told"];

        Assert.Equal(isOpen, WayFacts.IsOpen(Split(needs), Split(unless), facts.Contains));
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("", "", true)]
    [InlineData("found", null, false)]
    [InlineData(null, "lost", false)]
    public void AWayWithoutFactsIsAlwaysOpen(string? needs, string? unless, bool isOpenAlways)
    {
        Assert.Equal(isOpenAlways, WayFacts.IsOpenAlways(Split(needs), Split(unless)));
    }

    private static string[]? Split(string? facts)
    {
        return facts?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
