// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.WellSpoken.Drawing;

/// <summary>Draws the place and everybody who is there, as plain shapes with simple faces.</summary>
internal sealed class StagePainter(GameFiles files, PlainShapes shapes)
{
    // All sizes of a face are parts of the width of a head or belly.
    private const float EyeDistance = 0.36f;
    private const float EyeWidth = 0.1f;
    private const float EyeHeight = 0.16f;
    private const float ClosedEyeHeight = 0.03f;
    private const float LookDistance = 0.14f;
    private const float MouthWidth = 0.24f;
    private const float ClosedMouthHeight = 0.03f;
    private const float OpenMouthHeight = 0.22f;
    private const float HeadPart = 0.62f;
    private const float NeckPart = 0.5f;
    private const float JarBellyPart = 0.8f;

    public void Draw(Frame frame, StageShow show, float blend)
    {
        StageFile stage = files.Stage;
        DesignFit fit = DesignFit.Create(stage.DesignWidth, stage.DesignHeight, frame.ScreenSize);

        if (show.Place is string place)
        {
            DrawPlace(frame, fit, files.Places.Places[place]);
        }

        foreach (ShownFigure figure in show.Figures)
        {
            DrawFigure(frame, fit, figure, blend);
        }

        shapes.Fill(frame, Color.Black with { Alpha = Math.Clamp(1f - show.PlaceBrightness.Get(blend), 0f, 1f) });
    }

    private void DrawPlace(Frame frame, in DesignFit fit, StoryPlace place)
    {
        shapes.Fill(frame, place.Background);

        foreach (PlainBox box in place.Boxes)
        {
            shapes.DrawBox(frame, fit, new MenuBox(box.X, box.Y, box.Width, box.Height), box.Color);
        }
    }

    private void DrawFigure(Frame frame, in DesignFit fit, ShownFigure shown, float blend)
    {
        PlainFigure figure = files.Cast.People[shown.Name].Figure;
        float presence = Math.Clamp(shown.Presence.Get(blend), 0f, 1f);
        Color color = Darken(figure.Color, shown.Brightness.Get(blend));

        if (figure.Shape == FigureShape.Jar)
        {
            // A jar cannot walk, so it only appears.
            DrawJar(frame, fit, shown, figure, color with { Alpha = presence }, blend);
            return;
        }

        float spot = shown.Spot.Get(blend);
        float outside = spot < files.Stage.DesignWidth / 2f ? -figure.Width : files.Stage.DesignWidth + figure.Width;
        DrawPerson(frame, fit, shown, figure, color, float.Lerp(outside, spot, presence), blend);
    }

    private void DrawPerson(Frame frame, in DesignFit fit, ShownFigure shown, PlainFigure figure, Color color, float middle, float blend)
    {
        float bottom = files.Stage.DesignHeight;
        float head = figure.Width * HeadPart;
        float shoulders = bottom - figure.Height + (head * 0.95f);
        Color body = Darken(color, 0.8f);
        shapes.DrawEllipse(frame, fit, new Vector2(middle, shoulders + (figure.Width / 2f)), new Vector2(figure.Width), body);
        shapes.DrawBox(frame, fit, new MenuBox(middle - (figure.Width / 2f), shoulders + (figure.Width / 2f), figure.Width, bottom - shoulders), body);
        Vector2 face = new(middle, bottom - figure.Height + (head / 2f));
        shapes.DrawEllipse(frame, fit, face, new Vector2(head), color);
        DrawFace(frame, fit, shown, face, head, color.Alpha, blend);
    }

    private void DrawJar(Frame frame, in DesignFit fit, ShownFigure shown, PlainFigure figure, Color color, float blend)
    {
        float middle = shown.Spot.Get(blend);
        float bottom = files.Stage.DesignHeight;
        float top = bottom - figure.Height;
        float neck = figure.Width * NeckPart;
        float bellyHeight = figure.Width * JarBellyPart;
        Vector2 belly = new(middle, top + (neck * 0.5f) + (bellyHeight / 2f));
        float wax = neck * 0.35f;
        shapes.DrawBox(frame, fit, new MenuBox(middle - (neck / 2f), top, neck, neck), Darken(color, 0.85f));
        shapes.DrawEllipse(frame, fit, belly, new Vector2(figure.Width, bellyHeight), color);
        shapes.DrawBox(
            frame, fit, new MenuBox(middle - (neck * 0.6f), top - (wax / 2f), neck * 1.2f, wax), files.Stage.WaxColor with { Alpha = color.Alpha });
        DrawFace(frame, fit, shown, belly, bellyHeight, color.Alpha, blend);
    }

    private void DrawFace(Frame frame, in DesignFit fit, ShownFigure shown, Vector2 face, float width, float alpha, float blend)
    {
        Color color = files.Stage.FaceColor with { Alpha = alpha };
        Vector2 middle = face + new Vector2(shown.Look.Get(blend) * LookDistance * width, 0f);
        Vector2 eye = new Vector2(EyeWidth, shown.IsBlinking ? ClosedEyeHeight : EyeHeight) * width;
        Vector2 toEye = new Vector2(EyeDistance / 2f, 0f) * width;
        Vector2 eyes = middle - new Vector2(0f, 0.08f * width);
        shapes.DrawEllipse(frame, fit, eyes - toEye, eye, color);
        shapes.DrawEllipse(frame, fit, eyes + toEye, eye, color);
        float mouth = float.Lerp(ClosedMouthHeight, OpenMouthHeight, shown.MouthOpenness);
        shapes.DrawEllipse(frame, fit, middle + new Vector2(0f, 0.22f * width), new Vector2(MouthWidth, mouth) * width, color);
    }

    private static Color Darken(Color color, float brightness)
    {
        return new Color(color.Red * brightness, color.Green * brightness, color.Blue * brightness, color.Alpha);
    }
}
