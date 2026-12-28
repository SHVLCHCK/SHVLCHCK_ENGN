// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The controls of one effect: a few simple ones, and a second page with every number.</summary>
internal sealed class EffectControls
{
    private const float LeastMultiplier = 0.1f;
    private const float UsualMostMultiplier = 3f;

    private static readonly string[] PageNames = ["Simple", "Every number"];

    private int page;
    private string shownText = "";
    private ArtStyleName shownStyle;
    private EffectFile? file;
    private ColorRow[] colors = [];
    private NumberRow[] numbers = [];

    /// <summary>Describes the controls and changes the text when somebody uses one.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="document">The effect.</param>
    /// <param name="style">The style in which it is seen. A number that is changed in another style than its own counts only there.</param>
    public void Show(ToolScreen screen, EffectDocument document, ArtStyleName style)
    {
        Read(document.ShownText, style);
        screen.Tabs("control pages", PageNames, ref page);
        screen.BeginDisabled(document.ShowsSaved);

        if (page == 0)
        {
            ShowMultipliers(screen, document);
            ShowOwnControls(screen, document);
            ShowColors(screen, document);
        }
        else
        {
            ShowNumbers(screen, document, style);
        }

        screen.EndDisabled();
    }

    /// <summary>Makes a name for people out of one of a file, such as "Sideways speed" out of sidewaysSpeed.</summary>
    public static string MakeReadable(string name)
    {
        string spaced = string.Concat(name.Select(letter => char.IsUpper(letter) ? $" {char.ToLowerInvariant(letter)}" : letter.ToString()));
        return char.ToUpperInvariant(spaced[0]) + spaced[1..].Replace('-', ' ');
    }

    private void Read(string text, ArtStyleName style)
    {
        if (ReferenceEquals(text, shownText) && style == shownStyle)
        {
            return;
        }

        shownText = text;
        shownStyle = style;
        file = EffectDocument.Read(text);
        colors = [.. file.Colors.Select(color => new ColorRow(color.Key, MakeReadable(color.Key), color.Value))];
        numbers = [.. EffectNumber.List(text, style).Select(number => new NumberRow(number))];
    }

    private void ShowMultipliers(ToolScreen screen, EffectDocument document)
    {
        screen.Heading("The whole effect");

        if (file!.Parts is not null)
        {
            ShowMultiplier(screen, document, "Size", "size", file.Size ?? 1f, LeastMultiplier, "How large all of it is.");
            ShowMultiplier(screen, document, "Speed", "speed", file.Speed ?? 1f, LeastMultiplier, "How fast all of it runs.");
        }

        if (file.Sky is null || file.Sky.Haze is not null)
        {
            ShowMultiplier(
                screen, document, "Strength", "strength", file.Strength ?? 1f, 0f, "How much of everything there is. 0 is none.");
        }
    }

    private static void ShowMultiplier(
        ToolScreen screen, EffectDocument document, string shownName, string name, float value, float least, string about)
    {
        if (screen.Slider(shownName, ref value, least, MathF.Max(UsualMostMultiplier, value)))
        {
            document.History.Change(shownName, EffectEdits.SetMultiplier(document.History.Current, name, value));
        }

        screen.Hint(about);
    }

    private void ShowOwnControls(ToolScreen screen, EffectDocument document)
    {
        if (file!.Controls is not { Count: > 0 } controls)
        {
            return;
        }

        const float UsualMost = 2f;
        screen.Heading("This effect");

        for (int index = 0; index < controls.Count; index++)
        {
            EffectControl control = controls[index];
            float value = control.Value ?? 1f;
            screen.BeginNames(index);

            if (screen.Slider(control.Name, ref value, 0f, control.Most ?? UsualMost))
            {
                document.History.Change(control.Name, EffectEdits.SetControl(document.History.Current, index, value));
            }

            screen.Hint(control.About);
            screen.EndNames();
        }
    }

    private void ShowColors(ToolScreen screen, EffectDocument document)
    {
        if (colors.Length == 0)
        {
            return;
        }

        screen.Heading("Colors");

        for (int index = 0; index < colors.Length; index++)
        {
            ColorRow row = colors[index];
            Color color = row.Color;

            // A control and a color can have the same name, such as Smoke, so their numbers must differ.
            screen.BeginNames(-1 - index);

            if (screen.ColorField(row.ShownName, ref color))
            {
                document.History.Change(row.ShownName, EffectEdits.SetColor(document.History.Current, row.Name, color));
            }

            screen.EndNames();
        }
    }

    private void ShowNumbers(ToolScreen screen, EffectDocument document, ArtStyleName style)
    {
        if (style != file!.Style)
        {
            screen.Note("You see another style than the one that the effect was made for. What you change here counts only in this style.");
        }

        string id = "";

        for (int index = 0; index < numbers.Length; index++)
        {
            NumberRow row = numbers[index];

            if (row.Number.Id != id)
            {
                id = row.Number.Id;
                screen.Heading(row.PartName);
            }

            screen.BeginNames(index);
            ShowNumber(screen, document, style, row);
            screen.EndNames();
        }
    }

    private void ShowNumber(ToolScreen screen, EffectDocument document, ArtStyleName style, NumberRow row)
    {
        EffectNumber number = row.Number;
        float from = number.Amount.From;
        float to = number.Amount.To;
        bool isChanged = screen.NumberField(row.ShownName, ref from, number.Least, number.Most);
        screen.Hint(row.About);

        if (number.Amount.IsRange)
        {
            isChanged |= screen.NumberField(row.UpToName, ref to, number.Least, number.Most);
            screen.Hint("Each time, a number between the two is chosen by chance.");

            // The first number is never the larger one.
            to = MathF.Max(from, to);
        }
        else
        {
            to = from;
        }

        if (!isChanged)
        {
            return;
        }

        Amount amount = new(from, to, number.Amount.Curve);
        string text = document.History.Current;
        document.History.Change(
            $"{row.PartName}: {row.ShownName}",
            style == file!.Style
                ? EffectEdits.SetAmount(text, number.Group, number.Name, amount)
                : EffectEdits.SetForStyle(text, style, number.Place, amount));
    }

    /// <summary>A color with the texts that are shown, which are made only when the file changes.</summary>
    private sealed record ColorRow(string Name, string ShownName, Color Color);

    /// <summary>A number with the texts that are shown.</summary>
    private sealed record NumberRow(EffectNumber Number)
    {
        public string PartName { get; } = MakeReadable(Number.Id);

        public string ShownName { get; } = MakeReadable(Number.Name);

        /// <summary>The name of a curve would be too long beside the field.</summary>
        public string About { get; } =
            Number.Amount.Curve is string curve ? $"{Number.About} It changes over time, along the curve \"{curve}\"." : Number.About;

        public string UpToName { get; } = $"{MakeReadable(Number.Name)}, up to";
    }
}
