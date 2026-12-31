// 261231_code
// 261231_documentation
namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about plans of rooms.</summary>
public sealed class CavePlanTests
{
    [Fact]
    public void EveryWayThroughTheCaveEndsAtTheTreasure()
    {
        Assert.Empty(CavePlan.FindMistakes());

        for (int number = 1; number <= 100; number++)
        {
            string[] rooms = [.. CavePlan.Walk(CavePlan.Make(number))];
            Assert.Equal(3, rooms.Distinct().Count());
            Assert.Equal("gold-room", rooms[^1]);
        }
    }

    [Fact]
    public void TheSameNumberGivesTheSameCaveAndOthersAreDifferent()
    {
        Assert.Equal(CavePlan.Make(5).Describe(), CavePlan.Make(5).Describe());
        Assert.True(Enumerable.Range(1, 30).Select(number => CavePlan.Make(number).Describe()).Distinct().Count() > 5);
    }
}
