// 261230_code
// 261230_documentation
namespace Shvlchck.Finds.Tests;

public sealed class ThingWordsTests
{
    [Fact]
    public void AListHasACountOnlyWhereThereAreSeveral()
    {
        CarriedThings carried = TestFinds.CreateCarried();
        Assert.Equal(string.Empty, ThingWords.Write(carried.List()));

        carried.Give("gate-key");
        carried.Give("cake", 2);

        Assert.Equal("Gate key, 2 x Cake", ThingWords.Write(carried.List()));
    }

    [Theory]
    [InlineData(1, "Cake")]
    [InlineData(3, "3 x Cake")]
    [InlineData(-1, "Cake")]
    [InlineData(-3, "3 x Cake")]
    public void ThingsThatWentAreCountedLikeThoseThatCame(int count, string words)
    {
        Assert.Equal(words, ThingWords.Write("Cake", count));
    }
}
