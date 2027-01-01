// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.PixelArt;

/// <summary>Reads all movements of a body from a folder, and finds the mistakes that no schema can find.</summary>
/// <typeparam name="TFile">The contents of a file.</typeparam>
/// <typeparam name="TMotion">The movement that is made from it.</typeparam>
/// <param name="folder">The folder with the movements, with a slash at its end.</param>
/// <param name="format">The format of the files.</param>
/// <param name="errorCode">The code of every error.</param>
internal abstract class MotionReader<TFile, TMotion>(string folder, DataFormat<TFile> format, string errorCode)
    where TFile : class, IKeyedMotion
{
    private const string FileExtension = ".json";

    /// <summary>Reads every file in the folder. The name of a movement is the name of its file.</summary>
    /// <param name="data">The folder with the text files.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public IReadOnlyDictionary<string, TMotion> Read(GameData data)
    {
        Dictionary<string, TFile> files = data.FileNames
            .Where(name => name.StartsWith(folder, StringComparison.Ordinal) && name.EndsWith(FileExtension, StringComparison.Ordinal))
            .ToDictionary(name => name[folder.Length..^FileExtension.Length], name => data.Read(name, format));
        return Build(files);
    }

    /// <summary>Checks all movements and makes them, each one after those that it copies poses from.</summary>
    /// <param name="files">The contents of the files, by the names of the movements.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public IReadOnlyDictionary<string, TMotion> Build(IReadOnlyDictionary<string, TFile> files)
    {
        foreach ((string name, TFile file) in files)
        {
            if (FindMistake(file, files) is string mistake)
            {
                throw CreateError(name, mistake);
            }
        }

        Dictionary<string, TMotion> motions = [];

        foreach (string name in files.Keys)
        {
            Add(name, files, motions, []);
        }

        return motions;
    }

    /// <summary>Finds a mistake that only this kind of movement can have. Everything that all kinds share is right by then.</summary>
    /// <returns>What is wrong and how to correct it, or null.</returns>
    protected abstract string? FindOwnMistake(TFile file, IReadOnlyDictionary<string, TFile> files);

    /// <summary>Makes a movement.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="file">The contents of its file, without mistakes.</param>
    /// <param name="copied">The movements that it copies poses from, by name.</param>
    protected abstract TMotion Create(string name, TFile file, IReadOnlyDictionary<string, TMotion> copied);

    /// <summary>Lists the numbers that a movement needs, but that none of its key poses names.</summary>
    protected abstract IEnumerable<string> FindMissingNumbers(TMotion motion);

    private static string? FindMistakeInOrder(IReadOnlyList<IKeyPose> keys)
    {
        if (keys.Count == 0)
        {
            return "It has a list without key poses. Add at least one to 'keys', and leave out every other list that is empty.";
        }

        return keys.Zip(keys.Skip(1))
            .Where(pair => pair.Second.At <= pair.First.At)
            .Select(pair => $"The key pose at {pair.Second.At} comes after the one at {pair.First.At}. Put them in order.")
            .FirstOrDefault();
    }

    private static IEnumerable<string> FindCopiedMotions(TFile file)
    {
        return file.KeyLists.SelectMany(keys => keys).Select(key => key.CopiedMotion).OfType<string>().Distinct();
    }

    private static string? FindUnknownName(TFile file, IReadOnlyCollection<string> knownNames)
    {
        IEnumerable<string?> names = [file.After, .. FindCopiedMotions(file)];
        return names
            .Select(name => MotionTimingCheck.FindUnknownName(name, knownNames))
            .FirstOrDefault(mistake => mistake is not null);
    }

    private string? FindMistake(TFile file, IReadOnlyDictionary<string, TFile> files)
    {
        IReadOnlyCollection<string> names = [.. files.Keys];
        return file.KeyLists.Select(FindMistakeInOrder).FirstOrDefault(mistake => mistake is not null)
            ?? MotionTimingCheck.FindMistake(file, names)
            ?? FindUnknownName(file, names)
            ?? FindOwnMistake(file, files);
    }

    private void Add(
        string name, IReadOnlyDictionary<string, TFile> files, Dictionary<string, TMotion> motions, IReadOnlyList<string> waiting)
    {
        if (motions.ContainsKey(name))
        {
            return;
        }

        if (waiting.Contains(name))
        {
            throw CreateError(name, $"It copies a pose from itself, by way of {string.Join(", ", waiting)}. Write one of the poses out.");
        }

        foreach (string source in FindCopiedMotions(files[name]))
        {
            Add(source, files, motions, [.. waiting, name]);
        }

        TMotion motion = Create(name, files[name], motions);

        if (FindMissingNumbers(motion).ToList() is { Count: > 0 } missing)
        {
            throw CreateError(name, $"No key pose names {string.Join(", ", missing)}. Name them in the first key pose, or copy a pose there.");
        }

        motions.Add(name, motion);
    }

    private ShvlchckException CreateError(string name, string message)
    {
        return new ShvlchckException(errorCode, $"{folder}{name}{FileExtension}: {message}");
    }
}
