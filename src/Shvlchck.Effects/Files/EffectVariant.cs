// 270102_code
// 270102_documentation
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>
/// What is different in an effect for one of many, such as for the element of a spell: other colors, other numbers and other names. So one file is
/// enough for all of them. Give it to <see cref="Effect.Load"/>.
/// </summary>
/// <remarks>
/// Places are written as in the styles of an effect: the id of a part, a dot and the name of the value, such as <c>sparks.gravity</c>.
/// <code>
/// EffectVariant ice = new() { Colors = new Dictionary&lt;string, Color&gt; { ["light"] = paleBlue }, Choices = new Dictionary&lt;string, string&gt; { ["ring.pattern"] = "frost" } };
/// Effect iceHit = Effect.Load(start.Data, "effects/hit.json", variant: ice);
/// </code>
/// </remarks>
public sealed record EffectVariant
{
    /// <summary>Gets other colors, by the names that the effect has for them, or null.</summary>
    [DataValue("Other colors, by the names that the effect has for them, such as light.")]
    public IReadOnlyDictionary<string, Color>? Colors { get; init; }

    /// <summary>Gets other numbers, by their places in the effect, or null.</summary>
    [DataValue("Other numbers. First the place of the value, which is the id of a part, a dot and its name, such as sparks.gravity.", Minimum = -10000, Maximum = 10000, CanUseCurve = true)]
    public IReadOnlyDictionary<string, Amount>? Numbers { get; init; }

    /// <summary>Gets other names, such as of patterns and pictures, by their places in the effect, or null.</summary>
    [DataValue("Other names, such as of a pattern, a picture or a color. First the place of the value, such as ring.pattern.")]
    public IReadOnlyDictionary<string, string>? Choices { get; init; }

    /// <summary>Gets what is switched on and off, by its place in the effect, or null.</summary>
    [DataValue("What is switched on or off. First the place of the value, such as sparks.isOff for a part that should not be seen.")]
    public IReadOnlyDictionary<string, bool>? Switches { get; init; }

    /// <summary>Gives the contents of a file with these values in place of its own.</summary>
    /// <param name="contents">A file without mistakes.</param>
    /// <param name="displayName">The name of the file, for messages.</param>
    /// <param name="index">The other files of the game.</param>
    /// <exception cref="ShvlchckException">Thrown when the effect has no such place, or a value is not allowed there.</exception>
    internal byte[] Use(byte[] contents, string displayName, DataFileIndex? index)
    {
        JsonObject file = EffectText.Parse(contents);
        List<string> mistakes = [.. UseColors(file)];
        Replace(file, Numbers, CreateNumber, mistakes);
        Replace(file, Choices, value => JsonValue.Create(value), mistakes);
        Replace(file, Switches, value => JsonValue.Create(value), mistakes);
        byte[] changed = Encoding.UTF8.GetBytes(file.ToJsonString());

        if (mistakes.Count == 0)
        {
            // The lines of the changed contents say nothing to anybody, so the messages come without them.
            mistakes.AddRange(EffectChecker.Check(changed, displayName, index).Select(problem => problem.Message));
        }

        return mistakes.Count == 0
            ? changed
            : throw new ShvlchckException(
                DataErrorCodes.MistakeInFile,
                [.. mistakes.Select(mistake => new DataProblem(displayName, null, $"A variant of this effect has a mistake. {mistake}"))]);
    }

    private IEnumerable<string> UseColors(JsonObject file)
    {
        JsonObject colors = file["colors"]!.AsObject();

        foreach ((string name, Color color) in Colors ?? new Dictionary<string, Color>())
        {
            if (!colors.ContainsKey(name))
            {
                yield return $"The effect has no color \"{name}\". It has {string.Join(", ", colors.Select(known => $"\"{known.Key}\""))}.";
                continue;
            }

            colors[name] = JsonSerializer.SerializeToNode(color, EffectsJson.Default.Color);
        }
    }

    private static void Replace<T>(JsonObject file, IReadOnlyDictionary<string, T>? values, Func<T, JsonNode> create, List<string> mistakes)
    {
        foreach ((string place, T value) in values ?? new Dictionary<string, T>())
        {
            if (EffectText.FindPlace(file, place) is EffectPlace found)
            {
                found.Group[found.Name] = create(value);
            }
            else
            {
                mistakes.Add($"The effect has no value \"{place}\". It needs the id of a part, a dot and the name of a value, such as \"smoke.size\".");
            }
        }
    }

    private static JsonNode CreateNumber(Amount amount)
    {
        return amount switch
        {
            { Curve: string curve, IsRange: true } => new JsonArray(curve, amount.From, amount.To),
            { Curve: string curve } => new JsonArray(curve, amount.From),
            { IsRange: true } => new JsonArray(amount.From, amount.To),
            _ => JsonValue.Create(amount.From),
        };
    }
}
