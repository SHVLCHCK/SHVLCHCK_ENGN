// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth.Animating;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>Measures whether the player can still see everything that matters where it is darkest.</summary>
public sealed class DarknessTests
{
    /// <summary>So much the pixels of something have to differ from the ground on average. 1 is black on white, and a boar by day has 0.11.</summary>
    private const double SmallestDifference = 0.08;

    /// <summary>The tile is so far from the corner of the picture, in tiles.</summary>
    private const int TilesFromCorner = 3;

    /// <summary>Nothing that is compared is larger, in tiles.</summary>
    private const int TilesCompared = 2 * TilesFromCorner;

    private static readonly ScreenSize Screen = new(1280, 720);

    private static readonly string[] Marks =
    [
        "mark-reach", "mark-danger", "mark-announced", "mark-dig", "mark-target", "mark-special", "mark-push",
        "frame-chosen", "ring-villager", "ring-raider", "way-start-right", "way-right-left", "way-end-right",
    ];

    /// <summary>No lamp shines here, and the tile is in the corner of the picture, where it is darkest.</summary>
    [Theory]
    [InlineData("orchard")]
    [InlineData("mill")]
    [InlineData("burrow")]
    public void EverybodyAndEveryMarkCanBeRecognizedInTheDarkestPlace(string battle)
    {
        GameFiles files = TestFiles.Read(TestFiles.GameFolder, $"battles/{battle}.json");
        using HeadlessGame<LightStage> game = Start(files);
        List<string> tooDark = [];

        foreach (GridPlace tile in FindOneTileOfEachGround(files.Battle.Map))
        {
            Vector2 corner = new(tile.Column, tile.Row);
            Vector2 halfView = new Vector2(Screen.Width, Screen.Height) / LightStage.PixelsPerTile / 2f;
            game.Game.Middle = corner + halfView - new Vector2(TilesFromCorner);
            Image empty = Show(game, null);

            foreach (string mark in Marks)
            {
                Check(mark, tools => tools.Things.Draw(tools.Frame, mark, corner, DrawLayer.Marks, glow: LightPainter.Marks));
            }

            foreach (string kind in files.Look.Pieces.Values.Select(piece => piece.Movements).Distinct())
            {
                string stands = MovementNames.Get(MovementNames.Stand, GridDirection.Right);
                Check(kind, tools => tools.Figures.DrawMoving(tools.Frame, kind, stands, corner + new Vector2(0.5f), 0f, DrawLayer.Standing));
            }

            void Check(string name, Action<LightStage.Tools> draw)
            {
                double difference = MeasureDifference(empty, Show(game, draw));

                if (difference < SmallestDifference)
                {
                    tooDark.Add($"{name} on {files.Battle.Map.GetGround(tile).Key}: {difference:0.000}");
                }
            }
        }

        Assert.Empty(tooDark);
    }

    private static HeadlessGame<LightStage> Start(GameFiles files)
    {
        return HeadlessGame.Start(start => new LightStage(start, files), canTakeScreenshots: true, data: GameData.OpenFolder(TestFiles.GameFolder), screenSize: Screen);
    }

    private static Image Show(HeadlessGame<LightStage> game, Action<LightStage.Tools>? draw)
    {
        game.Game.Show = draw;
        return game.TakeScreenshot();
    }

    private static IEnumerable<GridPlace> FindOneTileOfEachGround(BattleMap map)
    {
        return from row in Enumerable.Range(0, map.Rows)
               from column in Enumerable.Range(0, map.Columns)
               let tile = new GridPlace(column, row)
               where map.GetGround(tile).Steps != GridWays.Closed
               group tile by map.GetGround(tile).Key into tiles
               select tiles.First();
    }

    /// <summary>Compares only the pixels that something has changed, in the lower left corner.</summary>
    private static double MeasureDifference(Image empty, Image shown)
    {
        double sum = 0;
        int count = 0;

        const int Compared = TilesCompared * LightStage.PixelsPerTile;

        for (int y = empty.Height - Compared; y < empty.Height; y++)
        {
            for (int x = 0; x < Compared; x++)
            {
                Color before = empty.GetPixel(x, y);
                Color after = shown.GetPixel(x, y);

                if (before != after)
                {
                    sum += Vector3.Distance(new(before.Red, before.Green, before.Blue), new(after.Red, after.Green, after.Blue)) / MathF.Sqrt(3f);
                    count++;
                }
            }
        }

        return count == 0 ? 0 : sum / count;
    }
}
