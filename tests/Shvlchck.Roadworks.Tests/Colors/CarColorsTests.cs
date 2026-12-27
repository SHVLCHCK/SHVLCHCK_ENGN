// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Colors;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Racing;

namespace Shvlchck.Roadworks.Tests.Colors;

public sealed class CarColorsTests
{
    private static readonly IReadOnlyList<CarColor> All = TestFiles.Game.Colors.Colors;
    private static readonly IReadOnlyList<DriverSettings> Drivers = TestFiles.Game.Drivers.Drivers;

    [Fact]
    public void WithAColorOfTheirOwnEveryoneKeepsTheirs()
    {
        IReadOnlyList<Color> shared = CarColors.Share(All, Get("yellow"), Drivers);

        Assert.Equal([Get("yellow").Color, .. Drivers.Select(driver => Get(driver.Color).Color)], shared);
    }

    [Fact]
    public void ADriverWhoseColorThePlayerTakesGetsTheFirstFreeOne()
    {
        IReadOnlyList<Color> shared = CarColors.Share(All, Get("blue"), Drivers);

        Assert.Equal(
            Drivers.Select(driver => driver.Color == "blue" ? Get("yellow").Color : Get(driver.Color).Color), shared.Skip(1));
    }

    [Fact]
    public void NoTwoCarsEverHaveTheSameColor()
    {
        DriverSettings[] sameColors = [.. Drivers.Select(driver => driver with { Color = "red" })];

        foreach (CarColor color in All)
        {
            Assert.Equal(Drivers.Count + 1, CarColors.Share(All, color, Drivers).Distinct().Count());
            Assert.Equal(Drivers.Count + 1, CarColors.Share(All, color, sameColors).Distinct().Count());
        }
    }

    [Fact]
    public void AChosenColorThatIsGoneBecomesTheFirstOne()
    {
        PlayerFiles files = PlayerFiles.InMemory();
        PlayerColor color = new(new SafePlayerFiles(files), All);
        color.Choose(3);

        Assert.Equal(All[3], new PlayerColor(new SafePlayerFiles(files), All).Current);
        Assert.Equal(All[0], new PlayerColor(new SafePlayerFiles(files), [.. All.Take(3)]).Current);
    }

    private static CarColor Get(string id)
    {
        return All.Single(color => color.Id == id);
    }
}
