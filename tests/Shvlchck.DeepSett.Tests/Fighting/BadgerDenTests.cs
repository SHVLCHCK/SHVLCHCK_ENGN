// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.DeepSett;
using Shvlchck.Games.DeepSett.Files;

namespace Shvlchck.DeepSett.Tests.Fighting;

/// <summary>An area in which nobody could win against the badger is a mistake that is found while loading.</summary>
public sealed class BadgerDenTests
{
    private const string Open = "................";
    private const string WithSoftGround = "...,,,....,,,...";

    [Fact]
    public void AnOpenDenWithSoftGroundIsFine()
    {
        using TemporaryDataFolder folder = DrawDen("D", Open, Open, WithSoftGround, Open, Open, Open, Open);

        Area area = Load(folder);

        Assert.Equal((0, 7), area.BadgerHome);
        Assert.Empty(area.Enemies);
    }

    [Fact]
    public void ADenNeedsRoom()
    {
        using TemporaryDataFolder folder = DrawDen("D", Open, WithSoftGround, Open, Open);
        AssertIsMistake(folder, "has 16 x 5 tiles, but it needs at least 14 x 8");
    }

    [Fact]
    public void ADenNeedsSoftGround()
    {
        using TemporaryDataFolder folder = DrawDen("D", Open, Open, "....,,,,........", Open, Open, Open, Open);
        AssertIsMistake(folder, "has 4 tiles of soft ground, but it needs at least 6");
    }

    [Fact]
    public void ThereIsOnlyOneBadger()
    {
        using TemporaryDataFolder folder = DrawDen("DD", Open, Open, WithSoftGround, Open, Open, Open, Open);
        AssertIsMistake(folder, "there is only one giant honey badger");
    }

    /// <param name="badgers">What the upper left corner of the map has.</param>
    /// <param name="rows">The rows below the first one.</param>
    private static TemporaryDataFolder DrawDen(string badgers, params string[] rows)
    {
        TemporaryDataFolder folder = new();
        string first = badgers + "S" + Open[(badgers.Length + 1)..];
        folder.Write(
            Path.Combine("areas", "test-area.json"),
            $$"""
            {
              "formatVersion": 1,
              "name": "Den",
              "place": "burrow",
              "map": {
                "legend": {
                  ".": { "shape": "empty" },
                  "S": { "shape": "empty", "mark": "start" },
                  "D": { "shape": "empty", "mark": "badger" },
                  ",": { "shape": "empty", "mark": "soft-ground" }
                },
                "rows": [
            {{string.Join(",\n", rows.Prepend(first).Select(row => $"\"{row}\""))}}
                ]
              }
            }
            """);
        return folder;
    }

    private static void AssertIsMistake(TemporaryDataFolder folder, string expected)
    {
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => Load(folder));
        Assert.Contains("areas/test-area.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains(expected, mistake.Message, StringComparison.Ordinal);
    }

    private static Area Load(TemporaryDataFolder folder)
    {
        LookFile look = folder.Data.Read(LookFile.FileName, LookFile.Format);
        return Area.Load(folder.Data, "areas/test-area.json", AreaPictures.Read(folder.Data, look));
    }
}
