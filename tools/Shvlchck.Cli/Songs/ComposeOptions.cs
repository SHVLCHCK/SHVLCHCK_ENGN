// 261230_code
// 261230_documentation
using System.Globalization;
using Shvlchck.Composing;

namespace Shvlchck.Cli.Songs;

/// <summary>What the compose command was asked for.</summary>
internal sealed class ComposeOptions
{
    private const string SeedOption = "--seed";
    private const string GenreOption = "--genre";
    private const string StyleOption = "--style";
    private const string TemplateOption = "--template";
    private const string ReplaceOption = "--replace";

    // The Soundtrack Editor starts with the same song.
    private const ulong UsualSeed = 1;
    private const string UsualGenre = "Adventure";
    private const string UsualStyle = "Chiptune";

    private readonly Dictionary<string, string> values = [];

    private ComposeOptions()
    {
    }

    /// <summary>Gets whether a file that is there may be replaced.</summary>
    public bool CanReplace { get; private set; }

    /// <exception cref="SongFileException">Thrown when an option does not exist, lacks its value or does not fit to another one.</exception>
    public static ComposeOptions Parse(IReadOnlyList<string> arguments)
    {
        ComposeOptions options = new();
        Queue<string> remaining = new(arguments);

        while (remaining.TryDequeue(out string? option))
        {
            options.Add(option, remaining);
        }

        if (options.values.ContainsKey(TemplateOption) && options.values.Count > 1)
        {
            throw new SongFileException(
                $"A template already has a seed, a genre and a style. Leave out {TemplateOption}, or everything except it.");
        }

        return options;
    }

    public SoundtrackProject Compose()
    {
        return values.TryGetValue(TemplateOption, out string? template)
            ? SoundtrackProject.Compose(SongTemplate.Find(template))
            : SoundtrackProject.Compose(
                GetSeed(), values.GetValueOrDefault(GenreOption, UsualGenre), values.GetValueOrDefault(StyleOption, UsualStyle));
    }

    private void Add(string option, Queue<string> remaining)
    {
        switch (option)
        {
            case ReplaceOption:
                CanReplace = true;
                break;

            case SeedOption or GenreOption or StyleOption or TemplateOption:
                if (!remaining.TryDequeue(out string? value))
                {
                    throw new SongFileException($"{option} needs a value after it.");
                }

                if (!values.TryAdd(option, value))
                {
                    throw new SongFileException($"{option} is there twice. Leave out one of them.");
                }

                break;

            default:
                throw new SongFileException(
                    $"'{option}' is not an option of the compose command. A name with a space needs quotation marks, such as \"Soft pads\".");
        }
    }

    private ulong GetSeed()
    {
        if (!values.TryGetValue(SeedOption, out string? text))
        {
            return UsualSeed;
        }

        return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed)
            ? seed
            : throw new SongFileException($"{SeedOption} is '{text}'. It must be a whole number from 0 to {ulong.MaxValue}.");
    }
}
