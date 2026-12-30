// 261229_code
// 261229_documentation
using System.Text.Json;
using Shvlchck.Core.Data;
using Shvlchck.Voices;
using Shvlchck.Voices.Files;

namespace Shvlchck.Cli.Data;

/// <summary>
/// Collects the voices, the words and the spoken lines of a game, and then compares them: every voice must exist, and a voice that
/// says words should know them.
/// </summary>
internal sealed class VoiceChecker
{
    /// <summary>The curved apostrophe, which some text programs write by themselves.</summary>
    private const char CurvedApostrophe = '\u2019';

    private readonly List<VoiceBank> banks = [];
    private readonly List<IReadOnlyDictionary<string, string>> words = [];
    private readonly List<FileWithVoices> files = [];
    private bool hasBrokenVoices;

    /// <summary>Whether the game has a file with voices, also when it has mistakes.</summary>
    public bool HasVoices => banks.Count > 0 || hasBrokenVoices;

    /// <summary>Reads a file of the voice editor, the way the game does it.</summary>
    /// <exception cref="Core.ShvlchckException">Thrown when it has mistakes.</exception>
    public void AddVoices(byte[] contents, string name, string displayName)
    {
        bool wereOthersBroken = hasBrokenVoices;
        hasBrokenVoices = true;
        banks.Add(VoiceBank.Read(contents, name, displayName));
        hasBrokenVoices = wereOthersBroken;
    }

    /// <summary>Takes words and lines from another data file that has no mistakes so far.</summary>
    /// <returns>More mistakes.</returns>
    public IReadOnlyList<DataProblem> AddFile(byte[] contents, string displayName, DataFileShape shape)
    {
        if (shape.Name == PronunciationsFile.Format.Shape.Name)
        {
            return AddWords(contents, displayName);
        }

        using JsonDocument document = JsonDocument.Parse(DataFileChecker.SkipByteOrderMark(contents).ToArray());
        (IReadOnlyList<VoiceName> voiceNames, IReadOnlyList<SpokenText> texts) = SpokenTextFinder.Find(document.RootElement, shape);

        if (voiceNames.Count > 0)
        {
            files.Add(new FileWithVoices(displayName, contents, voiceNames, texts));
        }

        return [];
    }

    /// <summary>Compares everything, after all files were added.</summary>
    public (IReadOnlyList<DataProblem> Problems, IReadOnlyList<DataProblem> Warnings) Compare()
    {
        if (hasBrokenVoices)
        {
            return ([], []);
        }

        foreach (VoiceBank bank in banks)
        {
            words.ForEach(bank.AddWords);
        }

        return ([.. files.SelectMany(FindUnknownVoices)], [.. files.SelectMany(FindWarnings)]);
    }

    private IReadOnlyList<DataProblem> AddWords(byte[] contents, string displayName)
    {
        IReadOnlyDictionary<string, string> pronunciations = PronunciationsFile.Format
            .Read(contents, displayName, otherFiles: null, DataErrorCodes.MistakeInFile)
            .Pronunciations;
        IReadOnlyList<DataProblem> problems = [.. VoicesFileReader.FindMistakesInWords(pronunciations, contents, displayName)];

        if (problems.Count == 0)
        {
            words.Add(pronunciations);
        }

        return problems;
    }

    private IEnumerable<DataProblem> FindUnknownVoices(FileWithVoices file)
    {
        if (banks.Count == 0)
        {
            return FindVoicesWithoutFile(file);
        }

        return file.VoiceNames
            .Where(name => FindBank(name.Voice) is null)
            .Select(name => file.CreateProblem(name.Path, $"'{name.Path}': {banks[0].FindMistake(name.Voice)}"));
    }

    /// <summary>A story can name who speaks in a game that has no voices at all, but not a voice of its own.</summary>
    private static IReadOnlyList<DataProblem> FindVoicesWithoutFile(FileWithVoices file)
    {
        if (file.VoiceNames.FirstOrDefault(name => !name.IsOfSpeaker) is not VoiceName first)
        {
            return [];
        }

        return
        [
            file.CreateProblem(
                first.Path,
                $"'{first.Path}' names a voice, but the game has no {VoicesFileReader.FileName}. Export one from the voice editor "
                    + $"into the data folder, such as voices/{VoicesFileReader.FileName}."),
        ];
    }

    private IEnumerable<DataProblem> FindWarnings(FileWithVoices file)
    {
        SpokenText[] texts = [.. file.Texts.Where(SaysWords)];

        if (texts.FirstOrDefault(text => text.Text.Contains(CurvedApostrophe)) is SpokenText curved)
        {
            yield return file.CreateProblem(
                curved.Path,
                $"'{curved.Path}' has the curved apostrophe {CurvedApostrophe}, which splits a word in two for a voice. Write ' instead, "
                    + "here and in the other lines.");
        }

        string[] guessed =
        [
            .. texts
                .SelectMany(text => FindBank(text.Voice!)!.FindGuessedWords(text.Voice!, text.Text))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];

        if (guessed.Length > 0)
        {
            string advice = guessed.Any(word => char.IsDigit(word[0])) ? " Digits are silent, so write numbers as words." : "";
            yield return new DataProblem(
                file.DisplayName,
                null,
                $"Only the rules of spelling say how these words sound, so they can sound wrong: {string.Join(", ", guessed)}. Add them "
                    + $"with their sounds to a file with the schema {PronunciationsFile.Format.SchemaFileName}.{advice}");
        }
    }

    private bool SaysWords(SpokenText text)
    {
        return text.Voice is string voice && FindBank(voice)?.SaysWords(voice) == true;
    }

    private VoiceBank? FindBank(string voice)
    {
        return banks.FirstOrDefault(bank => bank.FindMistake(voice) is null);
    }

    /// <summary>A file that names voices.</summary>
    private sealed record FileWithVoices(
        string DisplayName, byte[] Contents, IReadOnlyList<VoiceName> VoiceNames, IReadOnlyList<SpokenText> Texts)
    {
        public DataProblem CreateProblem(string path, string message)
        {
            return new DataProblem(DisplayName, ValueFinder.FindLine(Contents, path), message);
        }
    }
}
