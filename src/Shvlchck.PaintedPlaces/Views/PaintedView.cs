// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>
/// One painting that lives and fills a window of any shape, such as behind a title or a menu: it has depth when the view moves, its clouds and waters
/// move, its lights breathe, things can stand between its parts, and sparks fly through its air. Dispose it to free its pictures.
/// </summary>
/// <remarks>
/// <code>
/// view = PaintedView.Load(start.Data, "title-view.json", start.Graphics, start.StepsPerSecond);   // In Load.
/// view.Step(PaintedView.FindLook(input.MousePosition, input.ScreenSize));                         // In Update.
/// view.Draw(frame);                                                                               // In Draw, before the menu.
/// </code>
/// The format of the file is <c>schemas/painted-view.schema.json</c>. Another painting needs only another file. A step and a picture make no garbage.
/// </remarks>
public sealed class PaintedView : IDisposable
{
    private const int SmallerCopies = 3;
    private const float UsualHaloReach = 0.04f;
    private const float UsualCalmAir = 1f / 3f;

    /// <summary>Sparks have flown for this long already when one sees the painting for the first time.</summary>
    private const float SecondsBeforehand = 8f;
    private const float BeforehandStep = 0.1f;

    private readonly PaintedViewFile file;
    private readonly int stepsPerSecond;
    private readonly float aspect;
    private readonly ViewAim aim;
    private readonly Camera camera = new();
    private readonly WorldEffects effects;
    private readonly Texture painting;
    private readonly Texture guide;
    private readonly Dictionary<string, SpriteSheet> sheets;
    private readonly ShownViewThing[] things;
    private readonly ShownViewAir[] air;
    private readonly BlendedValue lookAside;
    private readonly BlendedValue lookUp;
    private long steps;

    private PaintedView(PaintedViewFile file, IReadOnlyDictionary<string, Image> images, GraphicsDevice graphics, int stepsPerSecond)
    {
        this.file = file;
        this.stepsPerSecond = stepsPerSecond;
        painting = graphics.CreateTexture(images[file.Painting], TextureFilter.Smooth, SmallerCopies);
        guide = graphics.CreateTexture(images[file.Guide], TextureFilter.Smooth);
        aspect = painting.Width / (float)painting.Height;
        aim = new ViewAim(aspect, file.Focus, file.Motion);
        effects = new WorldEffects
        {
            HaloStrength = file.HaloStrength ?? 0f,
            HaloReach = file.HaloReach ?? UsualHaloReach,
            DarkCorners = file.DarkCorners ?? 0f,
        };
        sheets = ListFiles(file).Distinct(StringComparer.Ordinal).ToDictionary(
            name => name,
            name => new SpriteSheet(graphics.CreateTexture(images[name], TextureFilter.Smooth, SmallerCopies), pixelsPerUnit: 1f),
            StringComparer.Ordinal);
        SpriteSheet white = new(graphics.White, pixelsPerUnit: 1f);

        // Things of the same depth keep their order, so the later one is in front.
        things = [.. (file.Things ?? []).Select((thing, index) => new ShownViewThing(thing, sheets[thing.File], index)).OrderBy(thing => thing.Thing.Depth)];
        air = [.. (file.Air ?? []).Select((air, index) => new ShownViewAir(air, air.File is null ? white : sheets[air.File], aspect, seed: index + 1))];
        lookAside = new BlendedValue(file.Motion.SecondsOfFollow, stepsPerSecond);
        lookUp = new BlendedValue(file.Motion.SecondsOfFollow, stepsPerSecond);
        Restart();
    }

    /// <summary>
    /// Gets or sets whether the player wants calm pictures. Then only the lights breathe, slowly and without flashes, a few sparks fly, and everything else
    /// stands still and whole. What opens, such as an eye, still does.
    /// </summary>
    public bool IsCalm { get; set; }

    /// <summary>How long it has been shown.</summary>
    internal double Seconds => steps / (double)stepsPerSecond;

    internal IReadOnlyList<ShownViewAir> Air => air;

    /// <summary>Reads a painting with everything that belongs to it, and copies its pictures to the graphics card.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>title-view.json</c>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <returns>The painting.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the file or a picture is missing or has a mistake. The message lists the mistakes with their lines and columns, and says
    /// how to correct them.
    /// </exception>
    public static PaintedView Load(GameData data, string fileName, GraphicsDevice graphics, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        return data.ReadChecked(() =>
        {
            PaintedViewFile file = data.Read(fileName, PaintedViewFile.Format);
            Dictionary<string, Image> images = ListFiles(file).Append(file.Painting).Append(file.Guide).Distinct(StringComparer.Ordinal)
                .ToDictionary(name => name, name => Image.Load(data, name), StringComparer.Ordinal);
            ThrowIfWrong(data, fileName, file, images);
            return new PaintedView(file, images, graphics, stepsPerSecond);
        });
    }

    /// <summary>Turns the place of the mouse into the place where the view looks.</summary>
    /// <param name="mouse">Where the mouse is, such as <see cref="InputState.MousePosition"/>, or null when there is none.</param>
    /// <param name="screen">The size of the window.</param>
    /// <returns>From -1 for the left edge to 1 for the right one, and from -1 for the lower edge to 1 for the upper one. Without a mouse, 0, 0.</returns>
    public static Vector2 FindLook(Vector2? mouse, ScreenSize screen)
    {
        return mouse is not Vector2 place || screen.Width <= 0 || screen.Height <= 0
            ? default
            : Vector2.Clamp(new Vector2((place.X / screen.Width * 2f) - 1f, 1f - (place.Y / screen.Height * 2f)), -Vector2.One, Vector2.One);
    }

    /// <summary>Goes on by one step. Call it also while a menu is open.</summary>
    /// <param name="look">Where the view looks, such as from <see cref="FindLook"/>. Left out, it looks at the middle.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not from -1 to 1.</exception>
    public void Step(Vector2 look = default)
    {
        NumberCheck.ThrowIfOutside(look.X, -1f, 1f, nameof(look));
        NumberCheck.ThrowIfOutside(look.Y, -1f, 1f, nameof(look));
        steps++;
        lookAside.StepTo(look.X);
        lookUp.StepTo(look.Y);
        StepAir(1f / stepsPerSecond);
    }

    /// <summary>Begins the round anew, such as when the title comes back after a game.</summary>
    public void Restart()
    {
        steps = 0;
        lookAside.JumpTo(0f);
        lookUp.JumpTo(0f);

        foreach (ShownViewAir stream in air)
        {
            stream.Cloud.Clear();
        }

        for (float before = 0f; before < SecondsBeforehand; before += BeforehandStep)
        {
            StepAir(BeforehandStep);
        }
    }

    /// <summary>Draws the painting over the whole window. Then draw the menu on the screen.</summary>
    /// <remarks>It clears the picture and sets its camera and its effects of light, so draw it first.</remarks>
    /// <param name="frame">The frame, which has begun.</param>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double seconds = Seconds + ((frame.Blend - 1.0) / stepsPerSecond);
        Vector2 moved = FindMoved(seconds, frame.Blend);
        aim.Turn(camera, frame.ScreenSize, moved);
        frame.Clear(Color.Black);
        frame.UseCamera(camera);
        frame.UseEffects(effects);
        DeepPicture picture = new(painting, guide, new Vector2(aspect, 1f))
        {
            Look = file.Look,
            Shift = Vector2.Clamp(-moved * file.Motion.Depth, new Vector2(-DeepPicture.MostShift), new Vector2(DeepPicture.MostShift)),
            Seconds = (float)Math.Max(seconds, 0.0),
            IsCalm = IsCalm,
            Halo = file.HaloStrength is > 0f ? 1f : 0f,
        };
        int layer = DrawParts(frame, picture, seconds);

        foreach (ShownViewAir stream in air)
        {
            stream.Draw(frame, picture.FindPlace(new Vector2(0.5f), stream.Air.Depth), layer, frame.Blend);
        }
    }

    /// <summary>Finds where a place of the painting is in the window now, such as to draw a name next to it.</summary>
    /// <param name="place">The place in the painting, from (0, 0) for its upper left corner to (1, 1) for its lower right one.</param>
    /// <param name="screen">The size of the window.</param>
    /// <returns>The place in the window, in pixels. It can be outside. It does not move with the view.</returns>
    public Vector2 FindOnScreen(Vector2 place, ScreenSize screen)
    {
        aim.Turn(camera, screen, moved: default);
        return camera.WorldToScreen(new Vector3((place.X - 0.5f) * aspect, 0.5f - place.Y, 0f), screen) ?? default;
    }

    /// <summary>Frees the pictures on the graphics card.</summary>
    public void Dispose()
    {
        painting.Dispose();
        guide.Dispose();

        foreach (SpriteSheet sheet in sheets.Values)
        {
            sheet.Texture.Dispose();
        }
    }

    /// <summary>Gives how far the view has gone from its middle.</summary>
    internal Vector2 FindMoved(double seconds, float blend)
    {
        return IsCalm ? default : aim.FindWay(seconds) + (new Vector2(lookAside.Get(blend), lookUp.Get(blend)) * file.Motion.Follow);
    }

    private static IEnumerable<string> ListFiles(PaintedViewFile file)
    {
        return (file.Things ?? []).Select(thing => thing.File).Concat((file.Air ?? []).Where(air => air.File is not null).Select(air => air.File!));
    }

    private static void ThrowIfWrong(GameData data, string fileName, PaintedViewFile file, Dictionary<string, Image> images)
    {
        Dictionary<string, (int Width, int Height)> sizes = images.ToDictionary(image => image.Key, image => (image.Value.Width, image.Value.Height), StringComparer.Ordinal);
        (string Path, string Message)[] mistakes = [.. new PaintedViewCheck(file, sizes).FindMistakes()];

        if (mistakes.Length > 0)
        {
            byte[] bytes = data.ReadBytes(fileName);
            throw new ShvlchckException(
                PaintedPlacesErrorCodes.WrongView,
                string.Join(Environment.NewLine, mistakes.Select(mistake => $"{fileName}, {JsonPlaceFinder.FindValue(bytes, mistake.Path)}: {mistake.Message}")));
        }
    }

    /// <summary>Draws the painting in parts, and each thing between what is behind it and what is in front of it.</summary>
    /// <returns>The layer for what comes after all of them.</returns>
    private int DrawParts(Frame frame, in DeepPicture picture, double seconds)
    {
        float second = (float)(seconds < 0.0 ? 0.0 : seconds % (file.SecondsOfRound ?? ViewRound.UsualSeconds));
        int layer = 0;
        int index = 0;
        float from = 0f;

        while (index < things.Length && things[index].Thing.Depth < 1f)
        {
            float depth = things[index].Thing.Depth;
            frame.Draw(picture with { From = from, To = depth, Layer = layer });
            layer++;

            for (; index < things.Length && things[index].Thing.Depth == depth; index++)
            {
                DrawThing(frame, things[index], picture, layer, seconds, second);
                layer++;
            }

            from = depth;
        }

        frame.Draw(picture with { From = from, Layer = layer });
        layer++;

        for (; index < things.Length; index++)
        {
            DrawThing(frame, things[index], picture, layer, seconds, second);
            layer++;
        }

        return layer;
    }

    private void DrawThing(Frame frame, ShownViewThing thing, in DeepPicture picture, int layer, double seconds, float second)
    {
        Vector3 middle = picture.FindPlace(new Vector2(thing.Thing.X, thing.Thing.Y), thing.Thing.Depth);
        thing.Draw(frame, middle, layer, seconds, second, IsCalm);
    }

    private void StepAir(float seconds)
    {
        float share = IsCalm ? file.CalmAir ?? UsualCalmAir : 1f;

        foreach (ShownViewAir stream in air)
        {
            stream.Step(seconds, share);
        }
    }
}
