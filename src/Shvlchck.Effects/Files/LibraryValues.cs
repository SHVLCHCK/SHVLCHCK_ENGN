// 261228_code
// 261228_documentation
using System.Reflection;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Reads the small data files that are inside this library.</summary>
internal static class LibraryValues
{
    private const string Folder = "Effects/";

    /// <summary>Gets the curves that every effect can use, by name.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<CurvePoint>> UsualCurves { get; } =
        Read("curves.json", CurvesFile.Format).Curves;

    public static T Read<T>(string name, DataFormat<T> format)
        where T : class
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Folder + name)
            ?? throw new InvalidOperationException($"The library has no {name}.");
        using MemoryStream contents = new();
        stream.CopyTo(contents);
        return format.Read(contents.ToArray(), name, otherFiles: null, DataErrorCodes.MistakeInFile);
    }
}

/// <summary>The curves that every effect can use.</summary>
internal sealed record CurvesFile
{
    public static DataFormat<CurvesFile> Format { get; } = new(
        "curves", version: 1, "The curves that every effect can use.", EffectsJson.Default.CurvesFile);

    [DataValue("The points of each curve, by its name.")]
    public required IReadOnlyDictionary<string, IReadOnlyList<CurvePoint>> Curves { get; init; }
}
