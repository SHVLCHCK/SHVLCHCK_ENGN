// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.JointedFigures;

/// <summary>Where a figure or its movements come from, for messages about mistakes that the formats cannot find by themselves.</summary>
/// <param name="name">The name of the file.</param>
/// <param name="contents">Its contents, or null when there is no file. Then messages have no line.</param>
internal sealed class FigureSource(string name, byte[]? contents = null)
{
    private const int NumbersOfAPlace = 3;

    /// <summary>Adds a name to the path of a value in the file. A name with a dot would look like two names, so the path then ends before it.</summary>
    public static string GetPath(string group, string name)
    {
        return name.AsSpan().ContainsAny('.', '[') ? group : $"{group}.{name}";
    }

    /// <summary>Describes a mistake.</summary>
    /// <param name="path">The names that lead to it in the file.</param>
    /// <param name="message">What is wrong, and what to do.</param>
    public ShvlchckException DescribeMistake(string path, string message)
    {
        string place = contents is null ? name : $"{name}, {JsonPlaceFinder.FindValue(contents, path)}";
        return new ShvlchckException(JointedFiguresErrorCodes.WrongFigure, $"{place}: {message}");
    }

    /// <summary>Reads a place or a turn, which is a list of three numbers.</summary>
    /// <param name="numbers">The numbers.</param>
    /// <param name="path">The names that lead to them in the file.</param>
    public Vector3 ReadPlace(IReadOnlyList<float> numbers, string path)
    {
        return numbers.Count == NumbersOfAPlace
            ? new Vector3(numbers[0], numbers[1], numbers[2])
            : throw DescribeMistake(path, $"This needs 3 numbers, forward, up and to the right, but it has {numbers.Count}.");
    }
}
