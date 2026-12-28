// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Panels;

/// <content>Choosing a color.</content>
public sealed partial class ToolScreen
{
    /// <summary>The size of the box in which a color is chosen, in units.</summary>
    private const float ColorBoxWidth = 330f;

    /// <summary>The height of the square with all brightnesses of one hue, in units.</summary>
    private const float ColorSquareHeight = 160f;

    private readonly Dictionary<uint, ColorState> colorStates = [];

    /// <summary>
    /// Shows a color, with its name on the left. A click opens a box with a square, sliders and a field in which the color can be typed,
    /// such as "#ff8a30".
    /// </summary>
    /// <param name="name">Its name.</param>
    /// <param name="color">The color.</param>
    /// <param name="hasAlpha">Whether the player can make it see-through.</param>
    /// <returns>True when the player changed the color in this step.</returns>
    public bool ColorField(string name, ref Color color, bool hasAlpha = false)
    {
        uint id = FindId(name);
        ScreenArea area = PlaceWithName(name);
        Touch touch = AddControl(id, name, ControlKind.Color, area);
        ColorState state = FindColorState(id);

        // It keeps the hue of black and gray, which the color itself cannot.
        if (state.Color != color)
        {
            state.Hue = HueColor.From(color, state.Hue);
            state.Color = color;
        }

        PaintColor(touch.Area, color);
        painter.AddOutline(touch.Area, touch.IsHovered ? Style.Colors.Text : Style.Colors.Line);
        PaintFocus(touch);

        if (WasChosen(touch))
        {
            Open(id, isQuestion: false);
            state.Before = color;
        }

        if (!IsOpen(id))
        {
            return false;
        }

        ShowColorBox(id, area, state, hasAlpha);
        last = touch;
        bool wasChanged = state.Color != color;
        color = state.Color;
        return wasChanged;
    }

    private ColorState FindColorState(uint id)
    {
        if (!colorStates.TryGetValue(id, out ColorState? state))
        {
            state = new ColorState();
            colorStates.Add(id, state);
        }

        return state;
    }

    private void ShowColorBox(uint id, ScreenArea control, ColorState state, bool hasAlpha)
    {
        int lines = hasAlpha ? 6 : 5;
        float width = Math.Min(Look.ToPixels(ColorBoxWidth), screenArea.Width);
        float height = (2 * Look.AreaPadding) + Look.ToPixels(ColorSquareHeight) + (lines * (Look.ControlHeight + Look.Spacing));
        height = Math.Min(height, screenArea.Height);
        bool opensUpward = control.Bottom + height > screenArea.Bottom && control.Top - height >= 0f;
        float top = opensUpward ? control.Top - height : Math.Min(control.Bottom, screenArea.Bottom - height);
        float left = Math.Clamp(control.Right - width, 0f, screenArea.Width - width);

        BeginPopup(id, new ScreenArea(left, top, width, height), "color");
        HueColor hue = state.Hue;
        ChooseInSquare(ref hue);
        ChooseHue(ref hue);
        float strength = MathF.Round(hue.Strength * 100f);
        float brightness = MathF.Round(hue.Brightness * 100f);
        float opacity = MathF.Round(hue.Alpha * 100f);

        if (Slider("Strength", ref strength, 0f, 100f, 1f))
        {
            hue = hue with { Strength = strength / 100f };
        }

        if (Slider("Brightness", ref brightness, 0f, 100f, 1f))
        {
            hue = hue with { Brightness = brightness / 100f };
        }

        if (hasAlpha && Slider("Opacity", ref opacity, 0f, 100f, 1f))
        {
            hue = hue with { Alpha = opacity / 100f };
        }

        if (hue != state.Hue)
        {
            state.Hue = hue;
            state.Color = hue.ToColor();
        }

        TypeColor(state, hasAlpha);
        CompareColors(state);
        EndPopup();
    }

    /// <summary>Shows the square: the color gets stronger to the right and brighter to the top.</summary>
    private void ChooseInSquare(ref HueColor hue)
    {
        uint id = FindId("square");
        ScreenArea area = Current.Place(Current.GetRoom(), Look.ToPixels(ColorSquareHeight));
        Touch touch = AddControl(id, "square", ControlKind.Color, area);

        if (touch.IsHeld)
        {
            hue = hue with
            {
                Strength = Math.Clamp((mouse.X - area.Left) / area.Width, 0f, 1f),
                Brightness = 1f - Math.Clamp((mouse.Y - area.Top) / area.Height, 0f, 1f),
            };
            IsChanging = true;
        }
        else if (touch.HasFocus)
        {
            hue = hue with
            {
                Strength = Math.Clamp(hue.Strength + (TakeSteps(EditingKey.Left, EditingKey.Right) / 100f), 0f, 1f),
                Brightness = Math.Clamp(hue.Brightness + (TakeSteps(EditingKey.Down, EditingKey.Up) / 100f), 0f, 1f),
            };
        }

        painter.AddBox(area, HueColor.ToFullColor(hue.Hue));
        painter.AddFade(area, Color.White, isUpward: false);
        painter.AddFade(area, Color.Black, isUpward: true);
        painter.AddOutline(area, Style.Colors.Line);
        Vector2 place = new(area.Left + (area.Width * hue.Strength), area.Top + (area.Height * (1f - hue.Brightness)));
        painter.AddKnob(place, Color.White);
        PaintInKnob(place, (hue with { Alpha = 1f }).ToColor());
        PaintFocus(touch);
    }

    private void ChooseHue(ref HueColor hue)
    {
        uint id = FindId("hue");
        ScreenArea area = Current.Place(Current.GetRoom(), Look.ControlHeight);
        Touch touch = AddControl(id, "hue", ControlKind.Slider, area);

        if (touch.IsHeld)
        {
            hue = hue with { Hue = Math.Clamp((mouse.X - area.Left) / area.Width, 0f, 1f) };
            IsChanging = true;
        }
        else if (touch.HasFocus)
        {
            hue = hue with { Hue = Math.Clamp(hue.Hue + (TakeSteps(EditingKey.Left, EditingKey.Right) / 360f), 0f, 1f) };
        }

        // Between two of the six full colors, one fades into the other.
        for (int part = 0; part < 6; part++)
        {
            float left = area.Left + MathF.Round(area.Width * part / 6f);
            float right = area.Left + MathF.Round(area.Width * (part + 1) / 6f);
            ScreenArea strip = ScreenArea.FromSides(left, area.Top + (area.Height / 4), right, area.Bottom - (area.Height / 4));
            painter.AddBox(strip, HueColor.ToFullColor((part + 1) / 6f));
            painter.AddFade(strip, HueColor.ToFullColor(part / 6f), isUpward: false);
        }

        Vector2 place = new(area.Left + (area.Width * hue.Hue), area.Center.Y);
        painter.AddKnob(place, Color.White);
        PaintInKnob(place, HueColor.ToFullColor(hue.Hue));
        PaintFocus(touch);
    }

    /// <summary>Lets the player type the color. It counts after Enter, or when the keyboard leaves the field.</summary>
    private void TypeColor(ColorState state, bool hasAlpha)
    {
        uint id = FindId("Value");
        FieldState field = FindField(id);

        if (state.TextOf != state.Color && !field.HasEdited)
        {
            state.Text = HueColor.Write(state.Color, hasAlpha);
            state.TextOf = state.Color;
        }

        bool wasTyping = field.HasKeyboard && field.HasEdited;
        string text = state.Text;
        EditText(id, "Value", PlaceWithName("Value"), ref text, new FieldLook("#ff8a30", 9, 0f), isChange: false);
        state.Text = text;

        if ((!wasTyping || field.HasKeyboard) && !field.WasEntered)
        {
            return;
        }

        if (HueColor.Read(text) is Color typed)
        {
            state.Color = hasAlpha ? typed : typed with { Alpha = state.Color.Alpha };
            state.Hue = HueColor.From(state.Color, state.Hue);
        }

        // Also after nonsense, so that the field shows the color again.
        state.TextOf = null;
    }

    /// <summary>Shows the color from before beside the new one. A click on it brings it back.</summary>
    private void CompareColors(ColorState state)
    {
        uint id = FindId("before");
        ScreenArea area = Current.Place(Current.GetRoom(), Look.ControlHeight);
        ScreenArea before = area with { Width = MathF.Floor(area.Width / 2f) };
        Touch touch = AddControl(id, "before", ControlKind.Button, before);
        PaintColor(before, state.Before);
        PaintColor(area with { Left = before.Right, Width = area.Width - before.Width }, state.Color);
        painter.AddOutline(area, touch.IsHovered ? Style.Colors.Text : Style.Colors.Line);
        PaintFocus(touch);

        if (WasChosen(touch))
        {
            state.Hue = HueColor.From(state.Before, state.Hue);
            state.Color = state.Before;
        }
    }

    /// <summary>Paints a color over light and dark squares, so that one can see how see-through it is.</summary>
    private void PaintColor(ScreenArea area, Color color)
    {
        if (color.Alpha < 1f)
        {
            float side = MathF.Max(1f, MathF.Round(area.Height / 3f));
            painter.AddRoundBox(area, Color.White);
            ScreenArea clip = painter.Clip;
            painter.Clip = clip.Intersect(area.Shrink(1f));

            for (int row = 0; row * side < area.Height; row++)
            {
                for (int column = row % 2; column * side < area.Width; column += 2)
                {
                    ScreenArea square = new(area.Left + (column * side), area.Top + (row * side), side, side);
                    painter.AddBox(square, new Color(0.6f, 0.6f, 0.6f));
                }
            }

            painter.Clip = clip;
        }

        painter.AddRoundBox(area, color);
    }

    /// <summary>Shows a color in the middle of a knob.</summary>
    private void PaintInKnob(Vector2 place, Color color)
    {
        float size = MathF.Round(Look.Shapes.Sizes.KnobSize / 2f);
        painter.AddBox(
            new ScreenArea(MathF.Round(place.X - (size / 2f)), MathF.Round(place.Y - (size / 2f)), size, size), color);
    }

    /// <summary>What a color field remembers from one step to the next.</summary>
    private sealed class ColorState
    {
        /// <summary>The color with the hue that the player chose, which black and gray do not have themselves.</summary>
        public HueColor Hue { get; set; }

        /// <summary>The same color as the program has it.</summary>
        public Color Color { get; set; }

        /// <summary>The color from before the box was opened.</summary>
        public Color Before { get; set; }

        /// <summary>What is in the field.</summary>
        public string Text { get; set; } = "";

        /// <summary>The color that <see cref="Text"/> was made from.</summary>
        public Color? TextOf { get; set; }
    }
}
