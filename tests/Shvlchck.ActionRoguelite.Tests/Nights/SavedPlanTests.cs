// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;

namespace Shvlchck.ActionRoguelite.Tests.Nights;

/// <summary>The nights of this game stay the same.</summary>
public sealed class SavedPlanTests
{
    private const string SavedPlansFolder = "SavedPlans";

    /// <summary>
    /// A number has to give the same night on every computer and in every version, so these are compared with files. When a room is added or the rules
    /// change, all nights are others. Then look at the new files in the folder of the test, and copy them over the saved ones.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4711)]
    [InlineData(10000)]
    public void ANumberGivesTheSavedPlan(int number)
    {
        using GameData data = TestRoom.OpenGame();
        string plan = TestRoom.LoadTunnels(data).MakePlan(number).Describe();
        string fileName = $"{number}.txt";
        Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "NewPlans"));
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "NewPlans", fileName), plan);

        string saved = Path.Combine(AppContext.BaseDirectory, "Nights", SavedPlansFolder, fileName);
        Assert.True(File.Exists(saved), $"There is no saved plan {fileName}. The new one is in {AppContext.BaseDirectory}NewPlans.");
        Assert.Equal(File.ReadAllText(saved).ReplaceLineEndings("\n"), plan);
    }
}
