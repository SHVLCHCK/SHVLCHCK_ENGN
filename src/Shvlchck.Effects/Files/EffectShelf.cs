// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>One effect of a library, with its file as it is.</summary>
/// <param name="Name">The name of the file from the data folder, such as <c>effects/hits/small-hit.json</c>.</param>
/// <param name="Contents">The bytes of the file.</param>
/// <param name="File">What is in it, without the changes of its controls and styles.</param>
internal sealed record ShelfEffect(string Name, byte[] Contents, EffectFile File)
{
    /// <summary>Gets the name of the file alone. A game keeps its copy under it.</summary>
    public string FileName => Name[(Name.LastIndexOf('/') + 1)..];

    /// <summary>Gets the sounds that the effect needs.</summary>
    public IEnumerable<string> SoundNames => (File.Parts ?? []).OfType<SoundPart>().Select(part => part.File)
        .Concat(File.Change?.Sound is string sound ? [sound] : [])
        .Concat(File.Weather?.Thunder is string thunder ? [thunder] : [])
        .Distinct();
}

/// <summary>Everything that is in a library, and what is wrong with files that cannot be used.</summary>
internal sealed record EffectShelf(IReadOnlyList<ShelfEffect> Effects, IReadOnlyList<DataProblem> Problems)
{
    public const string Folder = "effects/";
    private const string Ending = ".json";

    /// <summary>Whether a file of a data folder is an effect of its library.</summary>
    public static bool Holds(string fileName)
    {
        return fileName.StartsWith(Folder, StringComparison.Ordinal) && fileName.EndsWith(Ending, StringComparison.Ordinal);
    }

    /// <summary>Reads all effects of a data folder. A file with mistakes is left out and does not stop the others.</summary>
    /// <param name="fileNames">The names of all files in the data folder.</param>
    /// <param name="read">Reads one of them.</param>
    public static EffectShelf Read(IReadOnlyCollection<string> fileNames, Func<string, byte[]> read)
    {
        DataFileIndex index = new(fileNames);
        List<ShelfEffect> effects = [];
        List<DataProblem> problems = [];

        foreach (string name in fileNames.Where(Holds).Order(StringComparer.Ordinal))
        {
            byte[] contents = read(name);
            IReadOnlyList<DataProblem> found = EffectChecker.Check(contents, name, index);

            if (found.Count == 0)
            {
                effects.Add(Create(name, contents));
            }

            problems.AddRange(found);
        }

        problems.AddRange(effects.SelectMany(effect => FindWrongSounds(effect, read)));
        return new EffectShelf(effects, problems);
    }

    /// <summary>Whether the name of a sound is the file of an effect that is only heard, and not a WAV file.</summary>
    public static bool IsMadeSound(string name)
    {
        return name.EndsWith(Ending, StringComparison.Ordinal);
    }

    /// <summary>Finds files that an effect names as its sound, but that have more than a sound, or none, or one that never ends.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="read">Reads a file of its data folder.</param>
    public static IEnumerable<DataProblem> FindWrongSounds(ShelfEffect effect, Func<string, byte[]> read)
    {
        foreach (string name in effect.SoundNames.Where(IsMadeSound))
        {
            byte[] contents = read(name);

            // Mistakes in that file are found where it is checked itself.
            if (EffectChecker.Check(contents, name, otherFiles: null).Count > 0)
            {
                continue;
            }

            EffectFile sound = EffectText.ReadAsWritten(contents);

            if (!sound.IsOnlyHeard || sound.Sound is null)
            {
                yield return new DataProblem(
                    effect.Name,
                    Line: null,
                    $"The sound \"{name}\" is the file of an effect that is not only heard. Name one that has 'sound' and none of the other "
                        + "families, or a WAV file.");
            }
            else if (SoundRules.GoesOn(sound.Sound.Kind))
            {
                yield return new DataProblem(
                    effect.Name,
                    Line: null,
                    $"The sound \"{name}\" goes on until a game stops it, but here a sound is played once. Name one of another kind, or a "
                        + "WAV file. A sound that goes on with the effect is written into 'sound' of its own file.");
            }
        }
    }

    /// <summary>Finds the first mistake in the contents of an effect, or gives null when a game could use it.</summary>
    /// <param name="name">The name of the file.</param>
    /// <param name="contents">What will be in it.</param>
    /// <param name="fileNames">The names of all files in its data folder, such as the sounds that it can name.</param>
    public static string? FindMistake(string name, byte[] contents, IEnumerable<string> fileNames)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.Check(contents, name, new DataFileIndex(fileNames));
        return problems.Count == 0 ? null : problems[0].Message;
    }

    /// <summary>Whether an effect has no mistakes, without looking for the files that it names.</summary>
    public static bool IsRight(string text)
    {
        return EffectChecker.Check(Encoding.UTF8.GetBytes(text), Folder, otherFiles: null).Count == 0;
    }

    /// <summary>Gives a line of text for each mistake, with its file.</summary>
    public IReadOnlyList<string> DescribeProblems()
    {
        return [.. Problems.Select(problem => problem.ToString())];
    }

    /// <summary>Makes the entry for a file without mistakes.</summary>
    public static ShelfEffect Create(string name, byte[] contents)
    {
        return new ShelfEffect(name, contents, EffectText.ReadAsWritten(contents));
    }

    /// <summary>Whether every word that somebody typed is somewhere in what people read about an effect.</summary>
    public static bool Matches(ShelfEffect effect, string typed)
    {
        EffectFile file = effect.File;
        string text = string.Join('\n', [file.Name, file.About, file.Group, EffectNames.Describe(file.Theme), .. file.Tags]);
        return typed.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));
    }
}

/// <summary>How themes, styles and worlds are called on screens and in lists.</summary>
internal static class EffectNames
{
    public static string Describe(EffectTheme theme)
    {
        return Split(theme.ToString());
    }

    public static string Describe(ArtStyleName style)
    {
        return Split(style.ToString());
    }

    public static string Describe(EffectWorld world)
    {
        return world == EffectWorld.Flat ? "2D" : "3D";
    }

    /// <summary>Gives the folder of a theme in the library, such as <c>fire-and-blasts</c>.</summary>
    public static string GetFolder(EffectTheme theme)
    {
        return Split(theme.ToString()).ToLowerInvariant().Replace(' ', '-');
    }

    /// <summary>Makes "Fire and blasts" from FireAndBlasts.</summary>
    private static string Split(string name)
    {
        return string.Concat(name.Select((letter, index) =>
            index > 0 && char.IsUpper(letter) ? $" {char.ToLowerInvariant(letter)}" : letter.ToString()));
    }
}
