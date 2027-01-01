// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Voices.Files;
using Shvlchck.Voices.Making;
using Shvlchck.Voices.Speaking;

namespace Shvlchck.Voices;

/// <summary>
/// The voices of a game, from the file that the voice editor exports. They sound exactly as they do there. A
/// <see cref="SpeechPlayer"/> speaks with them.
/// </summary>
/// <remarks>
/// To add voices to a game, copy the editor's <c>voices.json</c> into the data folder, such as <c>voices/voices.json</c>. Nothing in
/// the file needs to be changed.<br/>
/// Uppercase and lowercase letters in the name of a voice mean the same.
/// </remarks>
public sealed class VoiceBank
{
    private readonly VoicesFile file;
    private readonly Dictionary<string, LoadedVoice> voices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Pronunciations pronunciations = new();

    private VoiceBank(string name, VoicesFile file)
    {
        Name = name;
        this.file = file;
        VoiceNames = [.. file.Voices.Select(voice => voice.Name)];

        foreach (VoicesFileVoice voice in file.Voices)
        {
            voices.Add(voice.Name, new LoadedVoice(voice.Name, VoicesFileReader.CreateProfile(voice)));
        }

        AddWords(file.Pronunciations ?? new Dictionary<string, string>());
    }

    /// <summary>Gets the name of the voices' file, as it was given to <see cref="Load"/>.</summary>
    public string Name { get; }

    /// <summary>Gets the names of all voices, in the order of the file.</summary>
    public IReadOnlyList<string> VoiceNames { get; }

    internal int SamplesPerSecond => file.SampleRate;

    internal Pronunciations Pronunciations => pronunciations;

    /// <summary>Reads the file of the voice editor and the game's own pronunciations.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file of the editor. It is called <c>voices.json</c>, in any folder of the data.</param>
    /// <param name="pronunciationNames">
    /// Files with more words, such as <c>voices/words.json</c>. When a word is in several files, the last one counts, and each counts
    /// more than the file of the editor. See <see cref="PronunciationsFile"/>.
    /// </param>
    /// <returns>The voices.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when a file is missing, was saved by another version of the editor, has mistakes or has another name than
    /// <c>voices.json</c>. The message lists all mistakes.
    /// </exception>
    public static VoiceBank Load(GameData data, string fileName, params ReadOnlySpan<string> pronunciationNames)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(fileName);

        if (!IsVoicesFile(fileName))
        {
            // The check command finds the mistakes in voices only by this name.
            throw new ShvlchckException(
                VoiceErrorCodes.WrongFileName,
                $"'{fileName}' is not the name of a file with voices. The file must be called {VoicesFileReader.FileName}, as the voice "
                    + $"editor exports it, such as voices/{VoicesFileReader.FileName}. Rename the file, and then correct its name where "
                    + "the game uses it.");
        }

        VoiceBank bank = data.ReadChecked(() => Read(data.ReadBytes(fileName), fileName, data.Describe(fileName)));

        foreach (string pronunciationName in pronunciationNames)
        {
            bank.AddWords(ReadWords(data, pronunciationName));
        }

        return bank;
    }

    /// <summary>Tells whether a voice says real words. Otherwise it murmurs.</summary>
    /// <param name="voice">The name of the voice.</param>
    /// <returns>Whether it says words.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no such voice. The message lists all of them.</exception>
    public bool SaysWords(string voice)
    {
        return Find(voice).Profile.SpeaksWords;
    }

    /// <summary>Finds the words of a line whose sounds are only guessed from their spelling, so that they can sound wrong.</summary>
    /// <remarks>Write such words into the game's own pronunciations. A test of the game can look at all of its lines.</remarks>
    /// <param name="voice">The name of the voice that says the line. For one that murmurs, there are never any.</param>
    /// <param name="text">The line.</param>
    /// <returns>The words, each once, as they are written in the line. Numbers in digits are among them, because they are silent.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no such voice. The message lists all of them.</exception>
    public IReadOnlyList<string> FindGuessedWords(string voice, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return SaysWords(voice) ? GuessedWords.Find(text, pronunciations) : [];
    }

    /// <summary>Calculates how long a line takes, without playing it.</summary>
    /// <param name="voice">The name of the voice.</param>
    /// <param name="text">The line.</param>
    /// <param name="feeling">The feeling, or null for none.</param>
    /// <param name="mode">What the player hears. Murmuring takes another time than words, and silence takes that of the voice.</param>
    /// <returns>The time in seconds.</returns>
    /// <exception cref="ShvlchckException">Thrown when there is no such voice. The message lists all of them.</exception>
    public float MeasureSeconds(string voice, string text, Feeling? feeling = null, VoiceMode mode = VoiceMode.WordsAndMurmurs)
    {
        ArgumentNullException.ThrowIfNull(text);
        SpeechLine line = new();
        Prepare(line, voice, text, feeling, mode);
        return line.Seconds;
    }

    internal static bool IsVoicesFile(string name)
    {
        return Path.GetFileName(name) == VoicesFileReader.FileName;
    }

    /// <summary>Reads the contents of the editor's file.</summary>
    internal static VoiceBank Read(byte[] contents, string name, string displayName)
    {
        return new VoiceBank(name, VoicesFileReader.Read(contents, displayName));
    }

    internal void AddWords(IReadOnlyDictionary<string, string> words)
    {
        pronunciations.Add(words);
    }

    /// <summary>Returns why there is no such voice, or null when there is one.</summary>
    internal string? FindMistake(string voice)
    {
        if (voices.ContainsKey(voice))
        {
            return null;
        }

        string advice = CloseName.Find(voice, VoiceNames) is string closeName
            ? $"Did you mean '{closeName}'?"
            : "Use one of its voices, or add this one in the voice editor.";
        string names = string.Join(", ", VoiceNames.Select(name => $"'{name}'"));
        return $"{Name} has no voice named '{voice}'. {advice} It has these: {names}.";
    }

    /// <summary>Begins a line with a voice.</summary>
    internal void Prepare(SpeechLine line, string voice, string text, Feeling? feeling, VoiceMode mode)
    {
        LoadedVoice found = Find(voice);
        VoiceProfile profile = found.Profile;
        float level = file.Volume * profile.Volume;

        if (mode == VoiceMode.OnlyMurmurs)
        {
            profile = profile with { SpeaksWords = false };
        }

        if (feeling is not null)
        {
            profile = profile.With(feeling);
            level = Math.Clamp(level * (feeling.Volume ?? 1), 0, 1);
        }

        line.Prepare(found.Name, text, profile, pronunciations, file.SampleRate, level);
    }

    private static IReadOnlyDictionary<string, string> ReadWords(GameData data, string name)
    {
        return data.ReadChecked(() =>
        {
            IReadOnlyDictionary<string, string> words = data.Read(name, PronunciationsFile.Format).Pronunciations;
            VoicesFileReader.ThrowIfAny([.. VoicesFileReader.FindMistakesInWords(words, data.ReadBytes(name), data.Describe(name))]);
            return words;
        });
    }

    private LoadedVoice Find(string voice)
    {
        ArgumentNullException.ThrowIfNull(voice);
        return voices.TryGetValue(voice, out LoadedVoice? found)
            ? found
            : throw new ShvlchckException(VoiceErrorCodes.UnknownVoice, FindMistake(voice)!);
    }

    /// <summary>A voice of the file.</summary>
    private sealed record LoadedVoice(string Name, VoiceProfile Profile);
}
