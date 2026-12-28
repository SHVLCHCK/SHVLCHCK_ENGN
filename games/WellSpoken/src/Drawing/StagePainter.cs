// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Graphics;

namespace Shvlchck.Games.WellSpoken.Drawing;

/// <summary>Draws the place and everybody who is there. People are pixel art, and jars and places are plain shapes until they are painted.</summary>
/// <remarks>
/// The stage is a flat world whose unit is one pixel of the pictures. Its left edge and its lower edge are at 0, and Y goes up. The lower edge
/// is always at that of the window, so nobody ever ends in the air.
/// </remarks>
internal sealed class StagePainter : IDisposable
{
    // All sizes of the face of a jar are parts of the height of its belly.
    private const float EyeDistance = 0.36f;
    private const float EyeWidth = 0.1f;
    private const float EyeHeight = 0.16f;
    private const float EyesAboveMiddle = 0.08f;
    private const float MouthBelowMiddle = 0.22f;
    private const float MouthWidth = 0.24f;
    private const float ClosedMouthHeight = 0.03f;
    private const float OpenMouthHeight = 0.22f;

    // These are parts of the width of a jar.
    private const float NeckPart = 0.5f;
    private const float JarBellyPart = 0.8f;

    private readonly GameFiles files;
    private readonly PlainShapes shapes;
    private readonly Camera camera;
    private readonly Dictionary<string, FigurePicture> figures = new(StringComparer.Ordinal);

    /// <exception cref="ShvlchckException">Thrown when a picture is missing or damaged.</exception>
    public StagePainter(GameData data, GameFiles files, PlainShapes shapes, GraphicsDevice graphics)
    {
        this.files = files;
        this.shapes = shapes;
        camera = new Camera
        {
            ViewHeight = files.Stage.DesignHeight / files.Stage.UnitsPerPixel,
            MinimumViewWidth = files.Stage.DesignWidth / files.Stage.UnitsPerPixel,
        };

        foreach ((string name, FigureFile figure) in files.Figures)
        {
            figures.Add(name, new FigurePicture(data, figure, files.Cast.People[name].Person!.Figure, graphics));
        }
    }

    public void Dispose()
    {
        foreach (FigurePicture figure in figures.Values)
        {
            figure.Dispose();
        }
    }

    public void Draw(Frame frame, StageShow show, float blend)
    {
        Vector2 view = camera.GetViewSize(frame.ScreenSize);
        camera.Target = new Vector3(files.Stage.DesignWidth / files.Stage.UnitsPerPixel / 2f, view.Y / 2f, 0f);
        frame.UseCamera(camera);

        if (show.Place is string place)
        {
            DrawPlace(frame, files.Places.Places[place]);
        }

        for (int index = 0; index < show.Figures.Count; index++)
        {
            DrawFigure(frame, show.Figures[index], view.X, blend);
        }

        shapes.Fill(frame, Color.Black with { Alpha = Math.Clamp(1f - show.PlaceBrightness.Get(blend), 0f, 1f) });
    }

    private void DrawPlace(Frame frame, StoryPlace place)
    {
        frame.Clear(place.Background);

        for (int index = 0; index < place.Boxes.Count; index++)
        {
            PlainBox box = place.Boxes[index];
            Vector2 size = new(box.Width, box.Height);
            shapes.DrawBoxInWorld(frame, ToWorld(new Vector2(box.X, box.Y) + (size / 2f)), size / files.Stage.UnitsPerPixel, box.Color);
        }
    }

    private void DrawFigure(Frame frame, ShownFigure shown, float viewWidth, float blend)
    {
        CastMember member = files.Cast.People[shown.Name];
        float brightness = shown.Brightness.Get(blend);

        if (member.Jar is PlainJar jar)
        {
            // A jar cannot walk, so it only appears.
            float presence = Math.Clamp(shown.Presence.Get(blend), 0f, 1f);
            DrawJar(frame, shown, jar, Darken(jar.Color, brightness) with { Alpha = presence }, blend);
            return;
        }

        // In a wide window people walk in from farther away, so that nobody appears out of nothing.
        float beside = ((viewWidth * files.Stage.UnitsPerPixel) - files.Stage.DesignWidth + member.Person!.Room) / 2f;
        float middle = shown.FindMiddle(blend, -beside, files.Stage.DesignWidth + beside);
        int pixel = (int)MathF.Round(middle / files.Stage.UnitsPerPixel);
        figures[shown.Name].Draw(frame, shown.Person!, pixel, Darken(Color.White, brightness), blend);
    }

    private void DrawJar(Frame frame, ShownFigure shown, PlainJar jar, Color color, float blend)
    {
        float middle = shown.Spot.Get(blend);
        float top = files.Stage.DesignHeight - jar.Height;
        float neck = jar.Width * NeckPart;
        float bellyHeight = jar.Width * JarBellyPart;
        Vector2 belly = new(middle, top + (neck * 0.5f) + (bellyHeight / 2f));
        Color wax = files.Stage.WaxColor with { Alpha = color.Alpha };
        DrawBox(frame, new Vector2(middle, top + (neck / 2f)), new Vector2(neck), Darken(color, 0.85f));
        DrawEllipse(frame, belly, new Vector2(jar.Width, bellyHeight), color);
        DrawBox(frame, new Vector2(middle, top), new Vector2(neck * 1.2f, neck * 0.35f), wax);
        DrawJarFace(frame, belly, bellyHeight, shown.MouthOpenness, color.Alpha);
    }

    private void DrawJarFace(Frame frame, Vector2 middle, float height, float mouthOpenness, float alpha)
    {
        Color color = files.Stage.FaceColor with { Alpha = alpha };
        Vector2 eye = new Vector2(EyeWidth, EyeHeight) * height;
        Vector2 toEye = new Vector2(EyeDistance / 2f, 0f) * height;
        Vector2 eyes = middle - new Vector2(0f, EyesAboveMiddle * height);
        DrawEllipse(frame, eyes - toEye, eye, color);
        DrawEllipse(frame, eyes + toEye, eye, color);
        Vector2 mouth = new Vector2(MouthWidth, float.Lerp(ClosedMouthHeight, OpenMouthHeight, mouthOpenness)) * height;
        DrawEllipse(frame, middle + new Vector2(0f, MouthBelowMiddle * height), mouth, color);
    }

    private void DrawBox(Frame frame, Vector2 center, Vector2 size, Color color)
    {
        shapes.DrawBoxInWorld(frame, ToWorld(center), size / files.Stage.UnitsPerPixel, color);
    }

    private void DrawEllipse(Frame frame, Vector2 center, Vector2 size, Color color)
    {
        shapes.DrawEllipseInWorld(frame, ToWorld(center), size / files.Stage.UnitsPerPixel, color);
    }

    /// <summary>Turns a place in the design picture, which is counted from the upper left corner, into one in the world.</summary>
    private Vector2 ToWorld(Vector2 place)
    {
        return new Vector2(place.X, files.Stage.DesignHeight - place.Y) / files.Stage.UnitsPerPixel;
    }

    private static Color Darken(Color color, float brightness)
    {
        return new Color(color.Red * brightness, color.Green * brightness, color.Blue * brightness, color.Alpha);
    }
}
