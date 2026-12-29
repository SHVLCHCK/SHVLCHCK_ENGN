// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Effects;
using Shvlchck.SoundMaking;

namespace Shvlchck.Cli.Sounds;

/// <summary>Writes a sound that a game would make while it plays into a WAV file, from the file of an effect.</summary>
internal static class EffectSound
{
    /// <summary>Which of the many versions of the sound is written. The same one each time, so that a file changes only with its recipe.</summary>
    private const uint Seed = 1;

    /// <summary>A sound that goes on is written for this long when nobody says another time.</summary>
    public const float UsualSeconds = 20f;

    public const float LongestSeconds = 600f;

    /// <param name="contents">The bytes of the effect's file.</param>
    /// <param name="displayName">The name to use in the messages.</param>
    /// <param name="seconds">How long a sound that goes on is written, or null for the usual time. One that plays once has its own.</param>
    /// <returns>The contents of the WAV file, in stereo, and how many seconds it has.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file has mistakes.</exception>
    /// <exception cref="SoundDescriptionException">Thrown when the effect has no sound, or a time that cannot be used.</exception>
    public static (byte[] Wav, float Seconds) Make(byte[] contents, string displayName, float? seconds)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.Check(contents, displayName, otherFiles: null);

        if (problems.Count > 0)
        {
            throw new ShvlchckException(DataErrorCodes.MistakeInFile, problems);
        }

        EffectFile file = EffectText.Adjust(contents, EffectText.ReadAsWritten(contents).Style);
        SoundValues values = file.Sound
            ?? throw new SoundDescriptionException(
                file.Room is not null || file.Filter is not null
                    ? $"{displayName} says how other sounds are heard, and makes none itself. Listen to it in SFXEDTR, or name an effect that has a 'sound'."
                    : $"{displayName} has no 'sound', so there is nothing to write. Name an effect that has one.");
        bool goesOn = SoundRules.GoesOn(values.Kind);

        if (seconds is not null && !goesOn)
        {
            throw new SoundDescriptionException($"{displayName} plays once and has its own length. Leave out the seconds.");
        }

        if (seconds is not null and not (> 0f and <= LongestSeconds))
        {
            throw new SoundDescriptionException($"The seconds must be more than 0 and at most {LongestSeconds}.");
        }

        SoundSettings settings = SoundSettings.Create(file);
        SoundGenerator generator = Generators.Create(values.Kind);
        SoundPath? path = SoundPath.Create(file);
        generator.Begin(displayName, path?.Moves == true ? settings with { Width = 0f } : settings, Seed, distance: path?.StartsAt);
        float length = goesOn ? seconds ?? UsualSeconds : generator.Length + (path?.SecondsUntilHere ?? 0f);
        float[] heard = new float[(int)(length * SoundMixer.SamplesPerSecond) * SoundMixer.ChannelCount];

        if (path is null)
        {
            generator.Read(heard);
        }
        else
        {
            path.Play(generator, heard);
        }

        short[] samples = EndSoftly(heard);
        return (WavWriter.Write(samples, SoundMixer.ChannelCount, SoundMixer.SamplesPerSecond), length);
    }

    /// <summary>Ends within a hundredth of a second, so that a sound that goes on does not click at the end of its file.</summary>
    private static short[] EndSoftly(float[] samples)
    {
        const int EndPairs = SoundMixer.SamplesPerSecond / 100;
        int pairs = samples.Length / SoundMixer.ChannelCount;

        for (int index = 0; index < samples.Length; index++)
        {
            samples[index] *= MathF.Min(1f, (pairs - (index / SoundMixer.ChannelCount)) / (float)EndPairs);
        }

        return Array.ConvertAll(samples, sample => (short)MathF.Round(sample * short.MaxValue));
    }
}
