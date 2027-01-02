// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardFaces;

/// <summary>Finds the colors, looks and signs for one group and grade. The grade comes first, then the group, then what all cards share.</summary>
internal sealed class CardStyleFinder(string fileName, CardFacesFile file, SignSheet signs, string group, string? grade)
{
    private readonly CardStyle groupStyle = file.Groups.TryGetValue(group, out CardStyle? found)
        ? found
        : throw CreateMistake(fileName, "group", group, file.Groups.Keys);

    private readonly CardStyle? gradeStyle = grade is null
        ? null
        : file.Grades?.GetValueOrDefault(grade) ?? throw CreateMistake(fileName, "grade", grade, file.Grades?.Keys ?? []);

    public string? Grade { get; } = grade;

    public Color FindColor(string name)
    {
        if (gradeStyle?.Colors?.TryGetValue(name, out Color color) == true
            || groupStyle.Colors?.TryGetValue(name, out color) == true
            || file.Colors.TryGetValue(name, out color))
        {
            return color;
        }

        throw CreateMistake(fileName, "color", name, [.. file.Colors.Keys, .. groupStyle.Colors?.Keys ?? [], .. gradeStyle?.Colors?.Keys ?? []]);
    }

    public ReliefLook FindLook(string name)
    {
        string chosen = gradeStyle?.Looks?.GetValueOrDefault(name) ?? groupStyle.Looks?.GetValueOrDefault(name) ?? name;
        return file.Looks.TryGetValue(chosen, out ReliefLook? look) ? look : throw CreateMistake(fileName, "look", chosen, file.Looks.Keys);
    }

    public string FindSign(string name)
    {
        string chosen = gradeStyle?.Signs?.GetValueOrDefault(name) ?? groupStyle.Signs?.GetValueOrDefault(name) ?? name;
        return signs.Has(chosen) ? chosen : throw CreateMistake(fileName, "sign", chosen, signs.Names);
    }

    public static ShvlchckException CreateMistake(string fileName, string kind, string name, IEnumerable<string> others)
    {
        return new ShvlchckException(
            CardFaceErrorCodes.WrongFaces, $"{fileName} has no {kind} '{name}'. It has these: {string.Join(", ", others.Distinct())}.");
    }
}
