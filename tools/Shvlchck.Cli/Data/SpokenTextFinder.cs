// 261227_code
// 261227_documentation
using System.Text.Json;
using Shvlchck.Core.Data;

namespace Shvlchck.Cli.Data;

/// <summary>Finds the lines that voices speak in a data file, and the names of voices.</summary>
/// <remarks>A line belongs to the voice that is named in the same group, or in the closest group around it.</remarks>
internal sealed class SpokenTextFinder
{
    private readonly List<VoiceName> voiceNames = [];
    private readonly List<SpokenText> texts = [];

    private SpokenTextFinder()
    {
    }

    /// <param name="file">The contents of a file without mistakes.</param>
    /// <param name="shape">What the file looks like.</param>
    public static (IReadOnlyList<VoiceName> VoiceNames, IReadOnlyList<SpokenText> Texts) Find(JsonElement file, DataFileShape shape)
    {
        SpokenTextFinder finder = new();
        finder.ReadGroup(file, shape.Contents, path: "", voice: null);
        return (finder.voiceNames, finder.texts);
    }

    private void ReadValue(JsonElement value, DataShape shape, string path, string? voice)
    {
        switch (shape)
        {
            case GroupShape group:
                ReadGroup(value, group, path, voice);
                break;

            case ListShape list:
                int index = 0;

                foreach (JsonElement item in value.EnumerateArray())
                {
                    ReadValue(item, list.Item, $"{path}[{index}]", voice);
                    index++;
                }

                break;

            case NamedValuesShape namedValues:
                foreach (JsonProperty property in value.EnumerateObject())
                {
                    ReadValue(property.Value, namedValues.Value, Join(path, property.Name), voice);
                }

                break;

            case TextShape { IsSpoken: true }:
                texts.Add(new SpokenText(path, voice, value.GetString()!));
                break;
        }
    }

    private void ReadGroup(JsonElement value, GroupShape group, string path, string? voice)
    {
        // The name of the voice can stand after its lines.
        foreach (DataProperty property in group.Properties.Where(property => property.Shape is TextShape { IsVoiceName: true }))
        {
            if (value.TryGetProperty(property.Name, out JsonElement name))
            {
                voice = name.GetString()!;
                voiceNames.Add(new VoiceName(Join(path, property.Name), voice));
            }
        }

        foreach (DataProperty property in group.Properties)
        {
            if (value.TryGetProperty(property.Name, out JsonElement child))
            {
                ReadValue(child, property.Shape, Join(path, property.Name), voice);
            }
        }
    }

    private static string Join(string path, string name)
    {
        return path.Length == 0 ? name : $"{path}.{name}";
    }
}

/// <summary>A place in a file that names a voice.</summary>
internal sealed record VoiceName(string Path, string Voice);

/// <summary>A line that a voice speaks.</summary>
/// <param name="Path">Where it is in the file.</param>
/// <param name="Voice">The name of the voice, or null when the file does not say it.</param>
/// <param name="Text">The line.</param>
internal sealed record SpokenText(string Path, string? Voice, string Text);
