// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// Shows a number of an effect in one line: its name with a small picture, and one field, or two when chance decides. A click on the name
/// opens what else can be done with it, and dragging the name to the side changes the number.
/// </summary>
internal sealed class NumberEditor
{
    /// <summary>The part of the line that the name and the picture take.</summary>
    private const float NamePart = 0.5f;

    private const float PictureWidth = 44f;

    /// <summary>How many units of the screen double a number that is dragged.</summary>
    private const float UnitsToDouble = 120f;

    /// <summary>A mouse button that goes down and up moves the mouse a little, and that is still a click.</summary>
    private const float LeastDrag = 4f;

    private static readonly string[] RangeChoices = ["One number", "By chance between two"];

    /// <summary>A new curve changes nothing yet, so nothing jumps when somebody begins to draw.</summary>
    private static readonly CurvePoint[] StraightCurve = [new CurvePoint { At = 0f, Value = 1f }, new CurvePoint { At = 1f, Value = 1f }];

    private readonly CurveEditor curveEditor = new();

    /// <summary>The number whose other choices are open.</summary>
    private string? openPlace;

    private string? draggedPlace;
    private Amount amountWhenGrabbed;
    private float grabbedAt;
    private bool wasDragged;

    /// <summary>Whether somebody drags a number at the moment. All of it counts as one change.</summary>
    public bool IsDragging => (draggedPlace is not null && wasDragged) || curveEditor.IsDragging;

    /// <summary>Where the picture of the open curve is on the screen, for tests.</summary>
    public ScreenArea CurvePicture => curveEditor.Picture;

    /// <summary>Closes what is open, such as for another part.</summary>
    public void Close()
    {
        openPlace = null;
        draggedPlace = null;
    }

    /// <summary>Opens what can be done with a number, such as for one that was just added.</summary>
    public void Open(string place)
    {
        openPlace = place;
    }

    /// <summary>Describes one number.</summary>
    public void Show(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, NumberRow row)
    {
        float spacing = screen.Style.Sizes.Spacing;
        float width = screen.GetFreeWidth();
        float nameWidth = MathF.Floor(width * NamePart);

        // A click opens it in the next step. Otherwise two numbers could be open in the step in which one takes the place of the other.
        bool isOpen = openPlace == row.Number.Place;
        ShowName(screen, input, document, style, row, nameWidth);
        screen.SameLine();
        ShowFields(screen, document, style, row, MathF.Max(1f, width - nameWidth - spacing));

        if (isOpen)
        {
            ShowChoices(screen, input, document, style, row);
        }
    }

    private static Amount Limit(NumberRow row, Amount amount)
    {
        EffectNumber number = row.Number;
        float from = Math.Clamp(Round(amount.From), number.Least, number.Most);
        float to = Math.Clamp(Round(amount.To), number.Least, number.Most);
        return new Amount(MathF.Min(from, to), MathF.Max(from, to), amount.Curve);

        float Round(float value)
        {
            const int Digits = 3;

            if (number.IsWhole)
            {
                return MathF.Round(value);
            }

            return value == 0f ? 0f : (float)Math.Round(value, Math.Clamp(Digits - 1 - (int)MathF.Floor(MathF.Log10(MathF.Abs(value))), 0, 4));
        }
    }

    private static void Change(EffectDocument document, ArtStyleName style, NumberRow row, Amount amount)
    {
        document.History.Change(row.ChangeName, EffectEdits.SetNumber(document.History.Current, style, row.Number, amount));
    }

    private void ShowName(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, NumberRow row, float width)
    {
        OwnControl control = screen.AddOwnControl(row.ShownName, width, screen.Style.Sizes.ControlHeight);
        string place = row.Number.Place;
        bool isOpen = openPlace == place;

        if (WasClicked(control, input, document, style, row, screen.Scale))
        {
            openPlace = isOpen ? null : place;
        }

        PaintName(screen, row, control, isOpen);
        screen.Hint(row.About);
    }

    private static void PaintName(ToolScreen screen, NumberRow row, OwnControl control, bool isOpen)
    {
        PanelColors colors = screen.Style.Colors;
        float scale = screen.Scale;
        ScreenArea area = control.Area;

        if (control.IsHovered || control.IsHeld || isOpen)
        {
            screen.PaintBox(area, control.IsHeld ? colors.Pressed : isOpen && !control.IsHovered ? colors.Button : colors.Hovered, hasRoundCorners: true);
        }

        const float Inset = 4f;
        float pictureWidth = MathF.Min(area.Width, PictureWidth * scale);
        float textHeight = screen.MeasureText(row.ShownName).Y;
        screen.PaintText(row.ShownName, new Vector2(area.Left + (Inset * scale), MathF.Round(area.Center.Y - (textHeight / 2f))));
        row.Picture.Paint(
            screen, new ScreenArea(area.Right - pictureWidth, area.Top, pictureWidth, area.Height).Shrink(Inset * scale));
    }

    /// <summary>Lets the mouse change the number. To the right it grows, and twice as far to the right it is three times as large.</summary>
    /// <returns>Whether it was a click and not the end of a drag.</returns>
    private bool WasClicked(
        OwnControl control, InputState input, EffectDocument document, ArtStyleName style, NumberRow row, float scale)
    {
        bool isMine = draggedPlace == row.Number.Place;

        if (!control.IsHeld || input.MousePosition is not Vector2 mouse)
        {
            bool wasDrag = isMine && wasDragged;
            draggedPlace = isMine ? null : draggedPlace;
            return control.WasClicked && !wasDrag;
        }

        if (!isMine)
        {
            draggedPlace = row.Number.Place;
            amountWhenGrabbed = row.Amount;
            grabbedAt = mouse.X;
            wasDragged = false;
            return false;
        }

        float way = (mouse.X - grabbedAt) / scale;
        wasDragged |= MathF.Abs(way) >= LeastDrag;

        if (wasDragged)
        {
            Change(document, style, row, Limit(row, Grow(amountWhenGrabbed, way / UnitsToDouble)));
        }

        return false;
    }

    /// <summary>Makes a number larger or smaller. It never changes sides, and nothing times something would stay nothing.</summary>
    private static Amount Grow(Amount amount, float way)
    {
        if (amount is { From: 0f, To: 0f })
        {
            return amount with { From = way, To = way };
        }

        float factor = way >= 0f ? 1f + way : 1f / (1f - way);
        return amount with { From = amount.From * factor, To = amount.To * factor };
    }

    private static void ShowFields(ToolScreen screen, EffectDocument document, ArtStyleName style, NumberRow row, float width)
    {
        EffectNumber number = row.Number;
        float spacing = screen.Style.Sizes.Spacing;
        float from = row.Amount.From;
        float to = row.Amount.To;
        float fieldWidth = row.Amount.IsRange ? MathF.Max(1f, MathF.Floor((width - spacing) / 2f)) : width;
        screen.SetNextWidth(fieldWidth);
        bool wasFromChanged = screen.NumberField(row.FromName, ref from, number.Least, number.Most, row.Step);
        screen.Hint(row.Amount.IsRange ? "The smallest that chance gives." : row.About);

        if (!row.Amount.IsRange)
        {
            if (wasFromChanged)
            {
                Change(document, style, row, row.Amount with { From = from, To = from });
            }

            return;
        }

        screen.SameLine();
        screen.SetNextWidth(fieldWidth);
        bool wasToChanged = screen.NumberField(row.ToName, ref to, number.Least, number.Most, row.Step);
        screen.Hint("The largest that chance gives.");

        if (wasFromChanged || wasToChanged)
        {
            Change(document, style, row, Limit(row, wasFromChanged ? MoveLowerEnd(row.Amount, from) : MoveUpperEnd(row.Amount, to)));
        }
    }

    /// <summary>
    /// Sets the smaller number. When it passes the larger one, that goes along, because two equal numbers would no longer be a range and
    /// the second field would be gone while somebody still types.
    /// </summary>
    private static Amount MoveLowerEnd(Amount amount, float from)
    {
        float along = amount.From > 0f ? from * amount.To / amount.From : from + amount.To - amount.From;
        return amount with { From = from, To = from < amount.To ? amount.To : along };
    }

    private static Amount MoveUpperEnd(Amount amount, float to)
    {
        float along = amount.From > 0f && to > 0f ? to * amount.From / amount.To : to + amount.From - amount.To;
        return amount with { From = to > amount.From ? amount.From : along, To = to };
    }

    private void ShowChoices(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, NumberRow row)
    {
        screen.Note(row.About);

        if (row.Number.CanBeRange)
        {
            ShowRange(screen, document, style, row);
        }

        if (row.Number.CanUseCurve)
        {
            ShowCurve(screen, input, document, style, row);
        }

        ShowControl(screen, document, row);
        bool isKept = document.Kept.Contains(row.Number.Place);

        if (screen.CheckBox("Keep it in variations", ref isKept))
        {
            document.Keep(row.Number.Place, isKept);
        }

        screen.Hint("The page \"Variations\" then never changes this number.");

        if (row.CanRemove && screen.Button("Remove this value"))
        {
            document.History.Change(
                $"Remove {row.ChangeName}", PartEdits.RemoveValue(document.History.Current, row.Number.Id, row.Number.Name));
            openPlace = null;
        }

        screen.Separator();
    }

    private static void ShowRange(ToolScreen screen, EffectDocument document, ArtStyleName style, NumberRow row)
    {
        const float Less = 0.7f;
        const float More = 1.3f;
        int choice = row.Amount.IsRange ? 1 : 0;

        if (!screen.Choice("It is", RangeChoices, ref choice))
        {
            return;
        }

        Amount amount = row.Amount;
        float middle = (amount.From + amount.To) / 2f;
        Amount changed = choice == 0
            ? amount with { From = middle, To = middle }
            : middle == 0f
                ? amount with { From = 0f, To = row.Step }
                : amount with { From = middle * Less, To = middle * More };
        Change(document, style, row, Limit(row, changed));
    }

    private void ShowCurve(ToolScreen screen, InputState input, EffectDocument document, ArtStyleName style, NumberRow row)
    {
        int curve = row.Curve;

        if (screen.Choice("Over time", row.CurveChoices, ref curve))
        {
            if (curve > row.Curves.Length)
            {
                Draw(document, style, row, StraightCurve);
            }
            else
            {
                Change(document, style, row, row.Amount with { Curve = curve == 0 ? null : row.Curves[curve - 1] });
            }
        }

        screen.Hint("How the number changes from the beginning on the left to the end on the right. The number is multiplied by the height of the curve.");

        if (row.Points is not null && curveEditor.Show(screen, input, row.Number.Place, row.Points) is CurvePoint[] drawn)
        {
            Draw(document, style, row, drawn);
        }
    }

    private static void Draw(EffectDocument document, ArtStyleName style, NumberRow row, IReadOnlyList<CurvePoint> points)
    {
        document.History.Change($"Curve of {row.ChangeName}", CurveEdits.Draw(document.History.Current, style, row.Number, points));
    }

    private static void ShowControl(ToolScreen screen, EffectDocument document, NumberRow row)
    {
        // Something times nothing stays nothing, so no control could change it.
        if (row.Amount is { From: 0f, To: 0f })
        {
            return;
        }

        int control = row.Control;
        string text = document.History.Current;
        string place = row.Number.Place;

        if (screen.Choice("Control", row.ControlChoices, ref control))
        {
            int count = EffectDocument.Read(text).Controls?.Count ?? 0;

            // The new one comes first, because taking the last number out of the old one removes that.
            string changed = control == 0
                ? text
                : control <= count
                    ? PartEdits.SetChange(text, control - 1, place, isChanged: true)
                    : PartEdits.AddControl(text, row.ShownName, ControlSetup.CreateSentence(place), place);
            document.History.Change(
                $"Control of {row.ChangeName}",
                row.Control == 0 ? changed : PartEdits.SetChange(changed, row.Control - 1, place, isChanged: false));
        }

        screen.Hint("Which simple control on the first page changes this number. There can be four of them.");
    }
}
