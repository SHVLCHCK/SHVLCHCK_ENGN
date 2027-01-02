// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Draws buttons and lists that lie on a table.</summary>
/// <param name="writer">What draws the stones and the texts of them.</param>
public sealed class TableButtonPainter(TableWriter writer)
{
    /// <summary>How much of a button the text can have, so that it does not touch the edge.</summary>
    private const float TextShare = 0.84f;

    private const float LineTextShare = 0.95f;
    private const float DarkStrength = 0.42f;

    /// <summary>The note of a line is smaller and darker than its text, because the text matters more.</summary>
    private const float NoteShare = 0.82f;

    private const float NoteStrength = 0.72f;

    /// <summary>Draws some buttons.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="buttons">The buttons.</param>
    /// <param name="pointed">The one at which the player points, or null.</param>
    /// <param name="light">Where the light is, or null for its usual place.</param>
    /// <param name="layer">The layer.</param>
    public void Draw(Frame frame, IReadOnlyList<TableButton> buttons, TableSpot? pointed, Vector3? light, int layer)
    {
        for (int index = 0; index < buttons.Count; index++)
        {
            TableButton button = buttons[index];
            Draw(frame, button, button.Place, button.Spot == pointed, light, layer, strength: 1f);
        }
    }

    /// <summary>Draws the lines of a list that can be seen now. At its edges they fade.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="list">The list.</param>
    /// <param name="pointed">The line at which the player points, or null.</param>
    /// <param name="light">Where the light is, or null for its usual place.</param>
    /// <param name="layer">The layer.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, TableList list, TableSpot? pointed, Vector3? light, int layer, float blend)
    {
        int end = list.Grid.FirstShown + list.Grid.ShownCount;

        for (int index = list.Grid.FirstShown; index < end; index++)
        {
            TableArea place = list.GetLine(index, blend);
            float inside = list.GetInside(place);

            if (inside > 0.02f)
            {
                Draw(frame, list.Lines[index], place, list.GetSpot(index) == pointed, light, layer, inside);
            }
        }
    }

    private void Draw(Frame frame, TableButton button, TableArea place, bool isPointed, Vector3? light, int layer, float strength)
    {
        frame.BeginTogether(Pose.StandUp(place.Middle));

        if (isPointed)
        {
            writer.DrawStone(frame, place.Grow(0.04f), "buttonGlow", "pointed", layer, halo: 0.4f, strength: strength);
        }

        string color = button.IsMain && !button.IsDark ? "mainButton" : button.IsChosen ? "chosenButton" : button.IsLine ? "row" : "button";
        writer.DrawStone(frame, place, button.IsLine ? "row" : "button", color, layer, light: light, strength: strength);

        if (!button.IsLine || button.IsChosen)
        {
            float rimStrength = button.IsDark ? DarkStrength : 1f;
            writer.DrawStone(frame, place, "buttonRim", button.IsChosen ? "chosenRim" : "rim", layer, light: light, strength: rimStrength * strength);
        }

        DrawContent(frame, button, place, light, layer, button.IsDark ? DarkStrength * strength : strength);
        frame.EndTogether();
    }

    private void DrawContent(Frame frame, TableButton button, TableArea place, Vector3? light, int layer, float strength)
    {
        float share = button.IsLine ? LineTextShare : TextShare;
        float left = place.X - (place.Width * share / 2f);
        float right = place.X + (place.Width * share / 2f);

        if (button.Sign is not null || button.Badge is not null)
        {
            float size = place.Height * 0.76f;
            bool isAlone = button.Text.Length == 0;
            float middle = isAlone ? place.X : place.X - (place.Width / 2f) + (place.Height * 0.58f);
            DrawSign(frame, button, place with { X = middle, Width = size, Height = size }, light, layer, strength);
            left = MathF.Max(left, middle + (size * 0.86f));
        }

        float lineHeight = button.IsLine ? MathF.Min(place.Height * 0.74f, 0.205f) : MathF.Min(place.Height * 0.56f, 0.3f);

        if (button.Note is string note)
        {
            float size = button.IsLine ? lineHeight * NoteShare : lineHeight;
            float width = MathF.Min(place.Width * 0.45f, (note.Length + 1) * size * 0.5f);
            TableArea atRight = place with { X = right - (width / 2f), Width = width };
            writer.Write(frame, note, atRight, size, "text", layer, TextAlignment.Right, button.IsLine ? strength * NoteStrength : strength);
            right -= width + 0.05f;
        }

        if (button.Text.Length > 0)
        {
            TableArea between = place with { X = (left + right) / 2f, Width = MathF.Max(right - left, 0.05f), Height = place.Height * 0.9f };
            writer.Write(frame, button.Text, between, lineHeight, "text", layer, button.IsLine ? TextAlignment.Left : TextAlignment.Center, strength);
        }
    }

    private void DrawSign(Frame frame, TableButton button, TableArea place, Vector3? light, int layer, float strength)
    {
        if (button.Badge is string badge)
        {
            writer.DrawStone(frame, place with { Width = place.Width * 1.2f, Height = place.Height * 1.2f }, "badge", button.SignColor, layer, "outline", light: light, strength: strength);
            writer.Write(frame, badge, place, place.Height * 0.95f, "text", layer, strength: strength);
        }
        else
        {
            writer.DrawStone(frame, place, "sign", button.SignColor, layer, light: light, sign: button.Sign, strength: strength);
        }
    }
}
