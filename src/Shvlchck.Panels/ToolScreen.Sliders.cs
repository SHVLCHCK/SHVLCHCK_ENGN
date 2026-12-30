// 261228_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Sliders and fields for numbers.</content>
public sealed partial class ToolScreen
{
    /// <summary>Numbers have at most this many digits after the point.</summary>
    private const int MostDecimals = 6;

    /// <summary>How long a change with the arrow keys can go on, in seconds. Pressing one again in time belongs to the same change.</summary>
    private const float KeyChangeSeconds = 0.5f;

    private readonly Dictionary<uint, SliderState> sliders = [];

    /// <summary>Shows a slider with its name on the left, and with its number on the right, which can also be typed.</summary>
    /// <remarks>
    /// The arrow keys go one step, and ten with Shift. Home and End go to the ends. While the player drags, <see cref="IsChanging"/> is
    /// true.
    /// </remarks>
    /// <param name="name">Its name.</param>
    /// <param name="value">The number.</param>
    /// <param name="least">The number on the left end.</param>
    /// <param name="most">The number on the right end.</param>
    /// <param name="step">
    /// The distance between two numbers that dragging gives, or 0 for about a hundred of them. A typed number can be in between.
    /// </param>
    /// <returns>True when the player changed the number in this step.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when a number is not an ordinary one, or the ends are the wrong way round.
    /// </exception>
    public bool Slider(string name, ref float value, float least, float most, float step = 0f)
    {
        CheckRange(value, least, most, step);
        step = step > 0f ? step : FindStep(most - least);
        uint id = FindId(name);
        ScreenArea area = PlaceWithName(name);
        float numberWidth = Math.Min(Look.NumberWidth, MathF.Round(area.Width / 2f));
        ScreenArea track = area with { Width = Math.Max(0f, area.Width - numberWidth - Look.Spacing) };
        SliderState state = FindSlider(id, name);
        float before = value;

        Touch touch = AddControl(id, name, ControlKind.Slider, track);
        DragSlider(touch, state, ref value, least, most, step);
        PaintSlider(touch, (Math.Clamp(value, least, most) - least) / (most - least));
        PaintFocus(touch);

        ScreenArea number = area with { Left = area.Right - numberWidth, Width = numberWidth };
        EditNumber(ControlName.Combine(id, 1), state.NumberName, number, ref value, least, most, step);

        // Hints and own questions about the last control mean the slider.
        last = touch;
        return value != before;
    }

    /// <summary>Shows a slider for whole numbers. See <see cref="Slider(string, ref float, float, float, float)"/>.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">The number.</param>
    /// <param name="least">The number on the left end.</param>
    /// <param name="most">The number on the right end.</param>
    /// <returns>True when the player changed the number in this step.</returns>
    public bool Slider(string name, ref int value, int least, int most)
    {
        float number = value;
        Slider(name, ref number, least, most, step: 1f);
        int rounded = (int)MathF.Round(number);
        bool wasChanged = rounded != value;
        value = rounded;
        return wasChanged;
    }

    /// <summary>Shows a field for a number, with its name on the left. The number counts after Enter, or when the player leaves the field.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="value">The number.</param>
    /// <param name="least">The smallest number. A smaller one becomes this one.</param>
    /// <param name="most">The largest number.</param>
    /// <param name="step">How far the up and down keys go, or 0 for a hundredth of the way from the smallest to the largest.</param>
    /// <returns>True when the player changed the number in this step.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when a number is not an ordinary one, or the ends are the wrong way round.
    /// </exception>
    public bool NumberField(string name, ref float value, float least, float most, float step = 0f)
    {
        CheckRange(value, least, most, step);
        step = step > 0f ? step : FindStep(most - least);
        uint id = FindId(name);
        return EditNumber(id, name, PlaceWithName(name), ref value, least, most, step);
    }

    private static void CheckRange(float value, float least, float most, float step)
    {
        NumberCheck.ThrowIfNotFinite(value, nameof(value));
        NumberCheck.ThrowIfNotFinite(least, nameof(least));
        NumberCheck.ThrowIfNotFinite(most, nameof(most));
        NumberCheck.ThrowIfBelowZero(step, nameof(step));

        if (least >= most)
        {
            throw new ArgumentException(
                FormattableString.Invariant($"The slider goes from {least} to {most}, but the first number must be smaller."), nameof(least));
        }
    }

    /// <summary>Finds a round number that is about a hundredth of the way, such as 0.01, 0.02 or 0.05.</summary>
    private static float FindStep(float range)
    {
        double hundredth = range / 100.0;
        double power = Math.Pow(10.0, Math.Floor(Math.Log10(hundredth)));
        double digit = hundredth / power;
        double round = digit < 1.5 ? 1.0 : digit < 3.5 ? 2.0 : digit < 7.5 ? 5.0 : 10.0;
        return (float)(round * power);
    }

    /// <summary>Goes to the nearest step. Working with decimal numbers keeps 0.3 from becoming 0.30000001.</summary>
    private static float RoundToStep(float value, float least, float most, float step)
    {
        double steps = Math.Round((value - (double)least) / step);
        double rounded = Math.Round(least + (steps * step), MostDecimals);
        return Math.Clamp((float)rounded, least, most);
    }

    private SliderState FindSlider(uint id, string name)
    {
        if (!sliders.TryGetValue(id, out SliderState? state))
        {
            state = new SliderState(name + " number");
            sliders.Add(id, state);
        }

        return state;
    }

    private void DragSlider(in Touch touch, SliderState state, ref float value, float least, float most, float step)
    {
        float knob = Look.Shapes.Sizes.KnobSize;
        float room = touch.Area.Width - knob;

        if (touch.IsHeld && room > 0f)
        {
            float part = Math.Clamp((mouse.X - touch.Area.Left - (knob / 2f)) / room, 0f, 1f);
            value = RoundToStep(least + (part * (most - least)), least, most, step);
            IsChanging = true;
            return;
        }

        if (!touch.HasFocus)
        {
            return;
        }

        float steps = TakeSteps(EditingKey.Left, EditingKey.Right);
        float wanted = steps == 0f ? value : RoundToStep(value + (steps * step), least, most, step);
        wanted = keys.Take(EditingKey.Home, out _) ? least : wanted;
        wanted = keys.Take(EditingKey.End, out _) ? most : wanted;

        if (wanted != value)
        {
            value = wanted;
            state.LastKeyStep = time.StepNumber;
        }

        IsChanging |= time.StepNumber - state.LastKeyStep < KeyChangeSeconds * StepsPerSecond;
    }

    private void PaintSlider(in Touch touch, float part)
    {
        PanelColors colors = Style.Colors;
        ScreenArea area = touch.Area;
        float knob = Look.Shapes.Sizes.KnobSize;
        float height = Math.Max(2f, MathF.Round(area.Height / 6f));
        ScreenArea line = new(
            area.Left + MathF.Floor(knob / 2f), MathF.Round(area.Center.Y - (height / 2f)), Math.Max(0f, area.Width - knob), height);
        float full = MathF.Round(line.Width * part);
        painter.AddBox(line, touch.IsHovered ? colors.Pressed : colors.Hovered);
        painter.AddBox(line with { Width = full }, colors.On);
        painter.AddKnob(new Vector2(line.Left + full, area.Center.Y), touch.IsHovered || touch.IsHeld ? colors.Text : colors.On);
    }

    /// <summary>Shows a field for a number. What is typed is a draft until Enter, or until the keyboard leaves the field.</summary>
    private bool EditNumber(uint id, string name, ScreenArea area, ref float value, float least, float most, float step)
    {
        FieldState state = FindField(id);
        float before = value;

        // An untouched field makes its text only when the number changed.
        if (state.DraftOf != value && !state.HasEdited)
        {
            state.Draft = value.ToString("0.######", CultureInfo.InvariantCulture);
            state.DraftOf = value;
        }

        if (focusId == id && layer == topLayer && disabledDepth == 0)
        {
            float steps = TakeSteps(EditingKey.Down, EditingKey.Up);

            if (steps != 0f)
            {
                value = RoundToStep(value + (steps * step), least, most, step);
                state.HasEdited = false;
                state.Draft = value.ToString("0.######", CultureInfo.InvariantCulture);
                state.DraftOf = value;
            }
        }

        bool wasTyping = state.HasKeyboard && state.HasEdited;
        string draft = state.Draft;
        EditText(id, name, area, ref draft, new FieldLook("", 20, 0f), isChange: false);
        state.Draft = draft;

        if ((wasTyping && !state.HasKeyboard) || state.WasEntered)
        {
            value = ReadNumber(draft) is float typed ? Math.Clamp(typed, least, most) : value;
            state.Draft = value.ToString("0.######", CultureInfo.InvariantCulture);
            state.DraftOf = value;
        }

        return value != before;
    }

    /// <summary>Reads a number with a point or a comma. Anything else gives null, and the old number stays.</summary>
    private static float? ReadNumber(string text)
    {
        bool isNumber = float.TryParse(
            text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float number);
        return isNumber && float.IsFinite(number) ? number : null;
    }

    /// <summary>What a slider remembers from one step to the next.</summary>
    private sealed class SliderState(string numberName)
    {
        /// <summary>The name of the field with its number, which is made only once.</summary>
        public string NumberName { get; } = numberName;

        /// <summary>The last step in which a key changed it.</summary>
        public long LastKeyStep { get; set; } = long.MinValue / 2;
    }
}
