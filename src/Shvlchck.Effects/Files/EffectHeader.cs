// 261228_code
// 261228_documentation
using System.Text.Json;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>What the library says about an effect: everything that is not a color, a part or a number.</summary>
/// <param name="Name">The name that people read.</param>
/// <param name="About">What it is, in one sentence.</param>
/// <param name="Theme">Its shelf.</param>
/// <param name="Group">Its card, which it shares with other versions.</param>
/// <param name="Tags">Words that find it.</param>
/// <param name="Views">Where it works.</param>
internal sealed record EffectHeader(
    string Name, string About, EffectTheme Theme, string Group, IReadOnlyList<string> Tags, IReadOnlyList<EffectWorld> Views)
{
    /// <summary>Takes it out of an effect.</summary>
    public static EffectHeader Of(EffectFile file)
    {
        return new EffectHeader(file.Name, file.About, file.Theme, file.Group, file.Tags, file.Views);
    }

    /// <summary>Writes an effect without any part. It passes the check as soon as it has one.</summary>
    /// <param name="style">The art style that it is made for.</param>
    /// <param name="schema">The way from the file to the schema, for text editors.</param>
    public string CreateEmpty(ArtStyleName style, string schema)
    {
        return $$"""
            {
              "$schema": {{JsonTextPatch.Quote(schema)}},
              "formatVersion": 1,
              "name": {{JsonTextPatch.Quote(Name)}},
              "about": {{JsonTextPatch.Quote(About)}},
              "theme": {{WriteTheme()}},
              "group": {{JsonTextPatch.Quote(Group)}},
              "tags": {{WriteTags()}},
              "views": {{WriteViews()}},
              "style": {{JsonSerializer.Serialize(style, EffectsJson.Default.ArtStyleName)}},
              "colors": {},
              "parts": []
            }

            """.ReplaceLineEndings("\n");
    }

    /// <summary>Puts it into the text of another effect instead of what that says about itself.</summary>
    public string PutInto(string text)
    {
        text = JsonTextPatch.Set(text, ["name"], JsonTextPatch.Quote(Name));
        text = JsonTextPatch.Set(text, ["about"], JsonTextPatch.Quote(About));
        text = JsonTextPatch.Set(text, ["theme"], WriteTheme());
        text = JsonTextPatch.Set(text, ["group"], JsonTextPatch.Quote(Group));
        text = JsonTextPatch.Set(text, ["tags"], WriteTags());
        return JsonTextPatch.Set(text, ["views"], WriteViews());
    }

    private static string WriteList(IEnumerable<string> values)
    {
        return $"[{string.Join(", ", values)}]";
    }

    private string WriteTheme()
    {
        return JsonSerializer.Serialize(Theme, EffectsJson.Default.EffectTheme);
    }

    private string WriteTags()
    {
        return WriteList(Tags.Select(JsonTextPatch.Quote));
    }

    private string WriteViews()
    {
        return WriteList(Views.Select(view => JsonSerializer.Serialize(view, EffectsJson.Default.EffectWorld)));
    }
}
