// 261229_code
// 261229_documentation
using System.Globalization;
using Shvlchck.Cli.Export;
using Shvlchck.Core;

namespace Shvlchck.Cli.Sounds;

/// <summary>Makes the WAV files of a game from their descriptions, or one from an effect that is heard.</summary>
internal sealed class SoundsCommand(TextWriter output, TextWriter errors)
{
    private const string WavExtension = ".wav";

    /// <param name="programPath">The program's project file, or the folder it is in.</param>
    public int Run(string programPath)
    {
        try
        {
            IReadOnlyList<MadeSound> sounds = GameSounds.Make(programPath);
            int changedCount = 0;

            foreach (MadeSound sound in sounds.Where(IsNew))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sound.Path)!);
                File.WriteAllBytes(sound.Path, sound.Contents);
                output.WriteLine($"Saved {sound.Path}");
                changedCount++;
            }

            output.WriteLine($"Sounds made: {sounds.Count}. Files that changed: {changedCount}.");
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception
            is SoundDescriptionException or ExportException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"No sounds were made. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    /// <summary>Writes the sound of an effect, which a game would make while it plays.</summary>
    /// <param name="effectPath">The file of the effect.</param>
    /// <param name="wavPath">Where to save.</param>
    /// <param name="seconds">How long a sound that goes on is written, as the user typed it, or null for the usual time.</param>
    public int WriteEffect(string effectPath, string wavPath, string? seconds = null)
    {
        try
        {
            // Someone who swaps the two paths would otherwise lose the effect.
            if (!wavPath.EndsWith(WavExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new SoundDescriptionException($"The file to save is '{wavPath}'. Its name must end in {WavExtension}.");
            }

            float? wanted = seconds is null ? null : ReadSeconds(seconds);
            (byte[] wav, float length) = EffectSound.Make(File.ReadAllBytes(effectPath), effectPath, wanted);
            string fullPath = Path.GetFullPath(wavPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, wav);
            output.WriteLine($"Saved {fullPath}");
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"It has {length:0.0} seconds."));
            return ExitCode.Success;
        }
        catch (Exception exception) when (exception
            is SoundDescriptionException or ShvlchckException or IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"No WAV file was made. {exception.Message}");
            return ExitCode.Failed;
        }
    }

    private static float ReadSeconds(string text)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds)
            ? seconds
            : throw new SoundDescriptionException($"'{text}' is no number of seconds. Write one such as 20 or 7.5.");
    }

    /// <summary>Files that stay the same are not written, so that the list shows what a change did.</summary>
    private static bool IsNew(MadeSound sound)
    {
        return !File.Exists(sound.Path) || !File.ReadAllBytes(sound.Path).AsSpan().SequenceEqual(sound.Contents);
    }
}
