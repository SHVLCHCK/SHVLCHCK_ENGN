// 261228_code
// 261228_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Voices.Making;

namespace Shvlchck.Voices;

/// <summary>
/// Speaks lines, one after another, and tells how far the voice is, so that text and mouths can follow it. Use one for each
/// conversation. People who talk at the same time need one each.
/// </summary>
/// <remarks>
/// Create it once and keep it. Starting a line makes no garbage, unless it is longer than about 500 characters.<br/>
/// The samples are made while the line is heard, so a long line does not make the game wait.<br/>
/// The times follow the speakers. Without a window or without speakers, a line takes exactly as long.
/// </remarks>
public sealed class SpeechPlayer
{
    /// <summary>A line that is cut off fades out while the next one begins, so one is not enough.</summary>
    private const int LineCount = 3;

    private readonly SoundMixer mixer;
    private readonly SpeechLine[] lines = [.. Enumerable.Range(0, LineCount).Select(_ => new SpeechLine())];
    private readonly PlayingSound[] sounds = new PlayingSound[LineCount];
    private VoiceBank bank;
    private int current;
    private int textLength;
    private bool isStopped = true;

    /// <summary>Prepares to speak.</summary>
    /// <param name="mixer">The mixer of the game, from the game's context.</param>
    /// <param name="bank">The voices.</param>
    public SpeechPlayer(SoundMixer mixer, VoiceBank bank)
    {
        ArgumentNullException.ThrowIfNull(mixer);
        ArgumentNullException.ThrowIfNull(bank);
        this.mixer = mixer;
        this.bank = bank;
    }

    /// <summary>Gets or sets the voices. Setting them does not change a line that is spoken now.</summary>
    public VoiceBank Bank
    {
        get => bank;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            bank = value;
        }
    }

    /// <summary>Gets or sets what the player hears, from the next line on. It is <see cref="VoiceMode.WordsAndMurmurs"/> at first.</summary>
    public VoiceMode Mode { get; set; }

    /// <summary>Gets whether somebody is speaking. It is false at once after <see cref="Stop"/>, although the end is still fading.</summary>
    public bool IsSpeaking => FindSeconds() is not null;

    /// <summary>
    /// Gets how much of the line was spoken, in seconds. After its end, and after <see cref="Stop"/>, it is <see cref="LineSeconds"/>.
    /// </summary>
    public float SecondsSpoken => FindSeconds() ?? LineSeconds;

    /// <summary>Gets how long the whole line takes, in seconds.</summary>
    public float LineSeconds => lines[current].Seconds;

    /// <summary>Gets the words of the line with the times when they begin. The next line replaces them.</summary>
    public ReadOnlySpan<SpokenWord> Words => lines[current].Words;

    /// <summary>Gets how many words of the line have begun. After the end, these are all.</summary>
    public int WordsBegun => CountWordsBegun();

    /// <summary>
    /// Gets how many characters of the text to show, so that each word appears when the voice begins to say it. After the end, and
    /// after <see cref="Stop"/>, this is the whole text.
    /// </summary>
    public int CharactersBegun
    {
        get
        {
            int count = CountWordsBegun();
            return count == Words.Length ? textLength : count == 0 ? 0 : Words[count - 1].End;
        }
    }

    /// <summary>
    /// Gets how open the mouth of the speaker is now, from 0 for closed to 1. It is 0 in pauses and when nobody speaks. Murmuring and
    /// <see cref="VoiceMode.Silent"/> move it too.
    /// </summary>
    public float MouthOpenness => FindSeconds() is float seconds ? lines[current].GetMouthOpenness(seconds) : 0f;

    /// <summary>Speaks a line. The line before is cut off, with a short fade.</summary>
    /// <remarks>
    /// Volume, position, echo and what happens to the music are the same as for <see cref="SoundMixer.PlayVoice"/>. In
    /// <see cref="VoiceMode.Silent"/> the volume is not used and not checked.
    /// </remarks>
    /// <param name="voice">The name of the voice, as in the voice editor.</param>
    /// <param name="text">What it says.</param>
    /// <param name="feeling">How it feels, such as from a <see cref="FeelingsFile"/>, or null for the voice as it is.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the voice editor.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <param name="musicDip">How the music gets quieter meanwhile, or null to leave it alone.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no such voice. The message lists all of them.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the volume or the position is outside its limits.</exception>
    public void Say(
        string voice,
        string text,
        Feeling? feeling = null,
        float volume = 1f,
        float pan = 0f,
        SoundEcho? echo = null,
        MusicDip? musicDip = null)
    {
        ArgumentNullException.ThrowIfNull(text);

        // The line before may still be fading slowly, and nobody should speak over themselves.
        mixer.Stop(sounds[current], fadeSeconds: 0f, hurries: true);
        isStopped = true;
        int free = FindFreeLine();
        bank.Prepare(lines[free], voice, text, feeling, Mode);
        sounds[free] = mixer.PlayVoice(lines[free], Mode == VoiceMode.Silent ? 0f : volume, pan, echo, musicDip);
        current = free;
        textLength = text.Length;
        isStopped = false;
    }

    /// <summary>
    /// Lets the voice fade out. The line then counts as spoken. When nobody speaks, this does nothing, also while the end of a line is still
    /// fading.
    /// </summary>
    /// <param name="fadeSeconds">
    /// How long that takes, up to <see cref="SoundMixer.LongestMusicFade"/>. 0 is a hundredth of a second, so that nothing clicks.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is outside its limits, also when nobody speaks.</exception>
    public void Stop(float fadeSeconds = 0f)
    {
        sounds[current].Stop(fadeSeconds);
        isStopped = true;
    }

    /// <summary>Gets how far the line is, or null when nobody speaks.</summary>
    private float? FindSeconds()
    {
        return isStopped ? null : sounds[current].SecondsPlayed;
    }

    private int CountWordsBegun()
    {
        ReadOnlySpan<SpokenWord> words = Words;

        if (FindSeconds() is not float seconds)
        {
            return words.Length;
        }

        int count = 0;

        while (count < words.Length && words[count].Seconds <= seconds)
        {
            count++;
        }

        return count;
    }

    /// <summary>Finds a line that nobody hears any more. When all are still fading, the oldest one ends at once.</summary>
    private int FindFreeLine()
    {
        for (int distance = 1; distance <= LineCount; distance++)
        {
            int index = (current + distance) % LineCount;

            if (!sounds[index].IsPlaying)
            {
                return index;
            }
        }

        int oldest = (current + 1) % LineCount;
        mixer.CutVoice(sounds[oldest]);
        return oldest;
    }
}
