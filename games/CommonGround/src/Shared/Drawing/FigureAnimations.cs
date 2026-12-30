// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>
/// The animations of one kind of figure, drawn from 16 sides. Their names are a movement and a side, such as <c>walk-down</c>, or
/// <c>walk-down-1</c> for one of 16 steps from there to the right. A movement can also have only the four main sides.
/// </summary>
internal sealed class FigureAnimations
{
    /// <summary>From how many sides a figure is drawn. 0 is down, 4 right, 8 up and 12 left.</summary>
    public const int SideCount = 16;

    private const int StepsPerMainSide = 4;
    private static readonly string[] MainSides = ["down", "right", "up", "left"];

    private readonly Dictionary<string, (int Sheet, string[] Names)> movements = [];

    /// <param name="data">The game's data.</param>
    /// <param name="files">The files with the animations.</param>
    /// <param name="neededMovements">The movements that the game plays.</param>
    /// <exception cref="ShvlchckException">Thrown when one of them is missing.</exception>
    public FigureAnimations(GameData data, IReadOnlyList<string> files, params IReadOnlyList<string> neededMovements)
    {
        Sheets = [.. files.Select(file => AnimationSheet.Load(data, file))];

        foreach (string movement in neededMovements)
        {
            int sheet = Sheets.ToList().FindIndex(one => one.Contains(GetName(movement, 0)));
            movements.Add(movement, sheet >= 0
                ? (sheet, [.. Enumerable.Range(0, SideCount).Select(side => FindName(Sheets[sheet], movement, side))])
                : throw DataMistake.In(string.Join(", ", files), $"There is no animation '{GetName(movement, 0)}'."));
        }
    }

    public IReadOnlyList<AnimationSheet> Sheets { get; }

    /// <summary>Finds the sheet and the name of a movement from a side.</summary>
    public (int Sheet, string Name) Find(string movement, int side)
    {
        (int sheet, string[] names) = movements[movement];
        return (sheet, names[side]);
    }

    /// <summary>Gives the side for a way over the ground, from 0 to 16, where 16 is down again. Y points up.</summary>
    public static float FindSide(Vector2 way)
    {
        float side = MathF.Atan2(way.X, -way.Y) / MathF.Tau * SideCount;
        return side < 0f ? side + SideCount : side;
    }

    private static string FindName(AnimationSheet sheet, string movement, int side)
    {
        string name = GetName(movement, side);
        int nearestMain = (side + (StepsPerMainSide / 2)) / StepsPerMainSide * StepsPerMainSide % SideCount;
        return sheet.Contains(name) ? name : GetName(movement, nearestMain);
    }

    private static string GetName(string movement, int side)
    {
        int steps = side % StepsPerMainSide;
        string main = MainSides[side / StepsPerMainSide];
        return steps == 0 ? $"{movement}-{main}" : $"{movement}-{main}-{steps}";
    }
}
