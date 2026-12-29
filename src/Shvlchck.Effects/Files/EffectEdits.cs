// 261229_code
// 261229_documentation
using System.Globalization;
using System.Text;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Effects;

/// <summary>Changes single values in the text of an effect file. Everything else stays as somebody wrote it, letter for letter.</summary>
internal static class EffectEdits
{
    /// <summary>More digits only show how a computer keeps numbers.</summary>
    private const int MostDigits = 5;

    /// <summary>The multipliers of the whole effect, in the order of the file.</summary>
    private static readonly string[] BeforeControls = ["controls", "curves", "styles", "parts", .. EffectText.AllGroups];

    public static string ToText(byte[] contents)
    {
        return Encoding.UTF8.GetString(DataFileChecker.SkipByteOrderMark(contents));
    }

    public static byte[] ToContents(string text)
    {
        return Encoding.UTF8.GetBytes(text);
    }

    public static string SetSchema(string text, string way)
    {
        return JsonTextPatch.Set(text, [DataFileShape.SchemaProperty], JsonTextPatch.Quote(way), before: DataFileShape.VersionProperty);
    }

    public static string SetName(string text, string name)
    {
        return JsonTextPatch.Set(text, ["name"], JsonTextPatch.Quote(name));
    }

    /// <summary>Sets the sentence that says what it is.</summary>
    public static string SetAbout(string text, string about)
    {
        return JsonTextPatch.Set(text, ["about"], JsonTextPatch.Quote(about));
    }

    /// <summary>Sets where a game puts it. Anywhere in the air is what counts without it, so then it is not written.</summary>
    public static string SetSpot(string text, EffectSpot spot)
    {
        if (spot == EffectSpot.Air)
        {
            return JsonTextPatch.Find(text, "spot") is null ? text : JsonTextPatch.Remove(text, "spot");
        }

        return JsonTextPatch.Set(
            text, ["spot"], JsonSerializer.Serialize(spot, EffectsJson.Default.EffectSpot), before: JsonTextPatch.Find(text, "height") is null ? "colors" : "height");
    }

    /// <summary>Sets the weapon with which it is shown. The sword is what counts without it, so then it is not written.</summary>
    public static string SetWeapon(string text, EffectWeapon weapon)
    {
        if (weapon == EffectWeapon.Sword)
        {
            return JsonTextPatch.Find(text, "weapon") is null ? text : JsonTextPatch.Remove(text, "weapon");
        }

        return JsonTextPatch.Set(
            text, ["weapon"], JsonSerializer.Serialize(weapon, EffectsJson.Default.EffectWeapon), before: JsonTextPatch.Find(text, "height") is null ? "colors" : "height");
    }

    /// <summary>Sets how high all of it is, or takes that away.</summary>
    public static string SetHeight(string text, float? height)
    {
        if (height is float value)
        {
            return JsonTextPatch.Set(text, ["height"], Write(value), before: "colors");
        }

        return JsonTextPatch.Find(text, "height") is null ? text : JsonTextPatch.Remove(text, "height");
    }

    /// <summary>Sets the size, speed or strength of the whole effect. 1 is what counts without it, so then it is not written.</summary>
    public static string SetMultiplier(string text, string name, float value)
    {
        if (value == 1f && JsonTextPatch.Find(text, name) is null)
        {
            return text;
        }

        string? next = BeforeControls.FirstOrDefault(property => JsonTextPatch.Find(text, property) is not null);
        return JsonTextPatch.Set(text, [name], Write(value), next);
    }

    public static string SetControl(string text, int index, float value)
    {
        string control = $"[{index}]";
        return value == 1f && JsonTextPatch.Find(text, "controls", control, "value") is null
            ? text
            : JsonTextPatch.Set(text, ["controls", control, "value"], Write(value), before: "changes");
    }

    public static string SetColor(string text, string name, Color color)
    {
        return JsonTextPatch.Set(text, ["colors", name], JsonSerializer.Serialize(color, EffectsJson.Default.Color));
    }

    /// <summary>Sets whether a look of the whole picture also changes texts. Without the value, it does not.</summary>
    public static string SetCoversTexts(string text, bool coversTexts)
    {
        return coversTexts
            ? JsonTextPatch.Set(text, ["screen", "coversTexts"], "true")
            : JsonTextPatch.Find(text, "screen", "coversTexts") is null ? text : JsonTextPatch.Remove(text, "screen", "coversTexts");
    }

    /// <summary>Sets the sound of a change of the picture, or takes it away.</summary>
    public static string SetSoundOfChange(string text, string? sound)
    {
        if (sound is not null)
        {
            return JsonTextPatch.Set(text, ["change", "sound"], JsonTextPatch.Quote(sound));
        }

        return JsonTextPatch.Find(text, "change", "sound") is null ? text : JsonTextPatch.Remove(text, "change", "sound");
    }

    /// <summary>Sets what a sound is made on, or takes it away for the usual one.</summary>
    public static string SetGroundOfSound(string text, SoundGround? ground)
    {
        if (ground is SoundGround chosen)
        {
            return JsonTextPatch.Set(text, ["sound", "ground"], JsonTextPatch.Quote(JsonNamingPolicy.CamelCase.ConvertName(chosen.ToString())));
        }

        return JsonTextPatch.Find(text, "sound", "ground") is null ? text : JsonTextPatch.Remove(text, "sound", "ground");
    }

    /// <summary>Sets an amount or a plain number of a part or of another family.</summary>
    /// <param name="text">The file.</param>
    /// <param name="group">The way to the part or other group, such as <c>parts</c> and <c>[2]</c>.</param>
    /// <param name="name">The name of the value.</param>
    /// <param name="amount">The new value.</param>
    public static string SetAmount(string text, IReadOnlyList<string> group, string name, Amount amount)
    {
        return JsonTextPatch.Set(text, [.. group, name], Write(amount));
    }

    /// <summary>Sets a number as somebody sees it in an art style. In another style than that of the effect, it then counts only there.</summary>
    public static string SetNumber(string text, ArtStyleName style, EffectNumber number, Amount amount)
    {
        return style == EffectText.ReadAsWritten(ToContents(text)).Style
            ? SetAmount(text, number.Group, number.Name, amount)
            : SetForStyle(text, style, number.Place, amount);
    }

    /// <summary>Sets many numbers at once, which is much faster than one after the other.</summary>
    public static string SetAmounts(string text, IEnumerable<(EffectNumber Number, Amount Amount)> amounts)
    {
        return JsonTextPatch.SetAll(text, amounts.ToDictionary(
            change => $"{string.Join('/', change.Number.Group)}/{change.Number.Name}", change => Write(change.Amount)));
    }

    /// <summary>Sets a value that counts only in one art style.</summary>
    /// <param name="text">The file.</param>
    /// <param name="style">The style.</param>
    /// <param name="place">The id of the part, a dot and the name of the value.</param>
    /// <param name="amount">The value.</param>
    public static string SetForStyle(string text, ArtStyleName style, string place, Amount amount)
    {
        string styleName = JsonNamingPolicy.CamelCase.ConvertName(style.ToString());

        if (JsonTextPatch.Find(text, "styles") is null)
        {
            string? next = BeforeControls[3..].FirstOrDefault(property => JsonTextPatch.Find(text, property) is not null);
            text = JsonTextPatch.Set(text, ["styles"], "{}", next);
        }

        if (JsonTextPatch.Find(text, "styles", styleName) is null)
        {
            text = JsonTextPatch.Set(text, ["styles", styleName], "{}");
        }

        return JsonTextPatch.Set(text, ["styles", styleName, place], Write(amount));
    }

    /// <summary>Makes the name of a file from the name that people read, such as heavy-hit.json. It is empty when no letter fits.</summary>
    public static string CreateFileName(string name)
    {
        StringBuilder result = new();

        // Letters with accents become two characters, of which the first is the plain letter.
        foreach (char letter in name.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                result.Append(letter);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark && result.Length > 0 && result[^1] != '-')
            {
                result.Append('-');
            }
        }

        string tidied = result.ToString().Trim('-');
        return tidied.Length == 0 ? "" : $"{tidied}.json";
    }

    /// <summary>Writes an amount as short as possible.</summary>
    public static string Write(Amount amount)
    {
        return (amount.Curve, amount.IsRange, amount.From) switch
        {
            (null, false, _) => Write(amount.From),
            (null, true, _) => $"[{Write(amount.From)}, {Write(amount.To)}]",
            (string curve, false, 1f) => JsonTextPatch.Quote(curve),
            (string curve, false, _) => $"[{JsonTextPatch.Quote(curve)}, {Write(amount.From)}]",
            (string curve, true, _) => $"[{JsonTextPatch.Quote(curve)}, {Write(amount.From)}, {Write(amount.To)}]",
        };
    }

    public static string Write(float value)
    {
        return Math.Round((double)value, MostDigits).ToString(CultureInfo.InvariantCulture);
    }
}
