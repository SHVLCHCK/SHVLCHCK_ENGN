// 270101_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Inventory;
using Shvlchck.Menus;

namespace Shvlchck.InventoryViews;

/// <summary>Draws an <see cref="InventoryPage"/>: its grids, what the game says about a thing, and the buttons.</summary>
public sealed class InventoryPainter : IDisposable
{
    private const float EdgeWidth = 2f;
    private const float ChosenWidth = 4f;
    private const float PanelMargin = 12f;
    private const float Inside = 12f;
    private const float PictureShare = 0.84f;
    private const float CarriedShare = 1.1f;

    /// <summary>A word is this far from its square.</summary>
    private const float WordGap = 8f;

    /// <summary>The page has only so much room, so its texts grow only so far.</summary>
    private const float MostTextScale = 1.15f;

    /// <summary>In parts of the box: where the lines about what a thing does begin.</summary>
    private const float LinesFrom = 0.5f;

    /// <summary>A picture is often larger than a square, so it needs smaller copies to stay calm.</summary>
    private const int SmallerCopies = 6;

    private readonly InventoryLookFile look;
    private readonly Font font;
    private readonly Dictionary<string, SpriteSheet> pictures;
    private readonly SpriteSheet white;

    /// <summary>The texts with the names of keys in them. Making them anew in each frame would be a waste.</summary>
    private (string Help, string[] Buttons)? texts;
    private bool wasGamepadInUse;

    /// <summary>Prepares drawing.</summary>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="look">Where everything is, its colors and its texts.</param>
    /// <param name="font">The font.</param>
    /// <param name="pictures">A picture for every thing, by its name, such as from <see cref="LoadPictures"/>. They stay the game's own.</param>
    public InventoryPainter(GraphicsDevice graphics, InventoryLookFile look, Font font, IReadOnlyDictionary<string, Texture> pictures)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(pictures);
        this.look = look;
        this.font = font;
        this.pictures = pictures.ToDictionary(picture => picture.Key, picture => new SpriteSheet(picture.Value, 1f), StringComparer.Ordinal);
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), 1f);
    }

    /// <summary>Loads the pictures that an inventory file names.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="inventory">The file with the things.</param>
    /// <returns>A picture for every thing, by its name. Dispose them when no page needs them any more.</returns>
    /// <exception cref="ShvlchckException">Thrown when a thing has no picture, or its file is missing or not a picture.</exception>
    public static IReadOnlyDictionary<string, Texture> LoadPictures(GameData data, GraphicsDevice graphics, InventoryFile inventory)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(inventory);

        if (inventory.Things.FirstOrDefault(thing => thing.Value.Picture is null).Key is string missing)
        {
            throw new ShvlchckException(
                InventoryViewsErrorCodes.MissingPicture, $"The thing '{missing}' has no picture, so a page cannot show it. Add 'picture' to it.");
        }

        return inventory.Things.ToDictionary(
            thing => thing.Key, thing => graphics.CreateTexture(Image.Load(data, thing.Value.Picture!), smallerCopies: SmallerCopies), StringComparer.Ordinal);
    }

    /// <summary>Lets go of what the painter made. The pictures of the things stay.</summary>
    public void Dispose()
    {
        white.Texture.Dispose();
    }

    /// <summary>Draws the page over everything that was drawn before.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="page">The page.</param>
    /// <param name="hint">What the game says about the thing in <see cref="InventoryPage.Told"/>, or null. Make it anew only when that changes.</param>
    /// <param name="notes">What the game writes beside the grids, such as how many coins somebody has, or null.</param>
    /// <param name="pointer">Where the mouse is, in pixels, or null.</param>
    /// <param name="textScale">How large the player wants texts, such as <see cref="PlayerSettings.TextScale"/>.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text, or null when the texts name none.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(
        Frame frame,
        InventoryPage page,
        InventoryHint? hint,
        string? notes = null,
        Vector2? pointer = null,
        float textScale = 1f,
        Func<string, string>? nameKeys = null,
        bool isGamepadInUse = false)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(page);
        PrepareTexts(nameKeys, isGamepadInUse);
        InventoryLayout layout = InventoryLayout.Choose(look, frame.ScreenSize);
        Drawing drawing = new(frame, layout, Math.Min(textScale, MostTextScale));
        Vector2 screen = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        DrawPixels(frame, screen / 2f, screen, look.Colors.Shade);

        foreach (int grid in page.ShownGrids)
        {
            DrawGrid(drawing, page, grid);
        }

        if (notes is not null && layout.Look.Notes is IReadOnlyList<float> place)
        {
            Write(drawing, notes, look.Colors.Text, new Vector2(place[0], place[1]));
        }

        Write(
            drawing,
            page.Message ?? texts!.Value.Help,
            page.Message is null ? look.Colors.Text : look.Colors.Text with { Color = look.Colors.Heading.Color },
            new Vector2(layout.Look.Message[0], layout.Look.Message[1]),
            TextAlignment.Center,
            layout.Look.Hint[2]);
        DrawHint(drawing, page.Told is null ? null : hint);
        DrawButtons(drawing, page);
        DrawFrames(drawing, page);
        DrawCarried(drawing, page, pointer);
    }

    private void PrepareTexts(Func<string, string>? nameKeys, bool isGamepadInUse)
    {
        if (texts is null || wasGamepadInUse != isGamepadInUse)
        {
            wasGamepadInUse = isGamepadInUse;
            Func<string, string> name = nameKeys ?? (text => text);
            texts = (name(look.Help), [.. look.Buttons.Select(button => name(button.Text))]);
        }
    }

    private void DrawGrid(in Drawing drawing, InventoryPage page, int grid)
    {
        InventoryLayout layout = drawing.Layout;
        ThingGridRule rule = page.Grids.Grids[grid];
        ReadOnlySpan<ThingStack> squares = page.Grids.GetSquares(grid);
        MenuBox around = layout.GetAround(rule);
        InventoryGridLook place = layout.Look.Grids[rule.Name];
        bool isShut = !page.IsOpen(grid);
        bool hasWords = rule.Squares.Any(square => square.Word is not null);

        // The words of the places need the room in which a panel would lie.
        if (!hasWords)
        {
            DrawPanel(drawing, new MenuBox(around.Left - PanelMargin, around.Top - PanelMargin, around.Width + (PanelMargin * 2f), around.Height + (PanelMargin * 2f)));
        }

        Write(drawing, place.Heading, look.Colors.Heading, new Vector2(around.Left, around.Top - PanelMargin - look.Colors.Heading.LineHeight - 6f));

        for (int square = 0; square < squares.Length; square++)
        {
            SquarePlace here = new(grid, square);
            MenuBox box = InventoryLayout.GetSquare(layout.Look, rule.Name, square);
            DrawBox(drawing, box, look.Colors.Edge, EdgeWidth);
            DrawBox(drawing, box, look.Colors.Square);

            if (!squares[square].IsEmpty && here != page.Carried)
            {
                DrawStack(drawing, squares[square], box.Center, box.Width);
            }

            // While something is carried, only the squares that accept it stay bright. What lies below it is dark too, so that the two do not mix.
            if (page.Carried is SquarePlace carried && !isShut && (!page.CanDrop(carried, here) || (here == page.Goal && !page.FollowsMouse)))
            {
                DrawBox(drawing, box, look.Colors.Closed);
            }

            if (rule.Squares[square].Word is string word)
            {
                DrawWordOfPlace(drawing, word, box, place.Columns == 1);
            }
        }

        if (isShut)
        {
            DrawClosed(drawing, rule.Name, around);
        }
    }

    private void DrawClosed(in Drawing drawing, string grid, MenuBox around)
    {
        DrawBox(drawing, around, look.Colors.Closed, PanelMargin - EdgeWidth);

        if (look.Closed?.TryGetValue(grid, out string? why) == true)
        {
            TextStyle heading = look.Colors.Heading;
            Write(drawing, why, heading, around.Center - new Vector2(0f, heading.LineHeight), TextAlignment.Center, around.Width * 0.8f);
        }
    }

    private void DrawWordOfPlace(in Drawing drawing, string word, MenuBox box, bool isBeside)
    {
        TextStyle small = look.Colors.Small;

        if (isBeside)
        {
            Write(drawing, word, small, new Vector2(box.Left - WordGap, box.Center.Y - (small.LineHeight / 2f)), TextAlignment.Right);
        }
        else
        {
            Write(drawing, word, small, new Vector2(box.Center.X, box.Top - small.LineHeight - 6f), TextAlignment.Center);
        }
    }

    private void DrawHint(in Drawing drawing, InventoryHint? hint)
    {
        IReadOnlyList<float> sides = drawing.Layout.Look.Hint;
        MenuBox box = new(sides[0], sides[1], sides[2], sides[3]);
        InventoryColors colors = look.Colors;
        DrawPanel(drawing, box);

        if (hint is null)
        {
            Write(drawing, look.Nothing, colors.Text, new Vector2(box.Left + Inside, box.Top + Inside));
            return;
        }

        float middle = box.Left + (box.Width * LinesFrom);
        Write(drawing, hint.Name, colors.Heading, new Vector2(box.Left + Inside, box.Top + 8f));
        Write(
            drawing, hint.About ?? "", colors.Text, new Vector2(box.Left + Inside, box.Top + 12f + (colors.Heading.LineHeight * drawing.TextScale)),
            width: middle - box.Left - (Inside * 2f));

        if (hint.Compared is string compared)
        {
            Write(drawing, compared, colors.Small, new Vector2(middle, box.Top + 10f));
        }

        DrawHintLines(drawing, hint.Lines ?? [], box, middle);
    }

    /// <summary>In a wide and low box, many lines need a second column.</summary>
    private void DrawHintLines(in Drawing drawing, IReadOnlyList<InventoryHintLine> lines, MenuBox box, float left)
    {
        InventoryColors colors = look.Colors;
        float column = (box.Right - left) * 0.5f;
        float firstLine = box.Top + 14f + (colors.Small.LineHeight * drawing.TextScale);
        float lineHeight = colors.Small.LineHeight * drawing.TextScale * 1.12f;
        int linesInColumn = Math.Max(1, (int)((box.Bottom - firstLine) / lineHeight));

        for (int line = 0; line < lines.Count; line++)
        {
            InventoryHintLine shown = lines[line];
            Color color = shown.Sign > 0 ? colors.Better : shown.Sign < 0 ? colors.Worse : colors.Text.Color;
            Vector2 place = new(left + (line / linesInColumn * column), firstLine + (line % linesInColumn * lineHeight));
            Write(drawing, shown.Text, colors.Small with { Color = color }, place);
        }
    }

    private void DrawButtons(in Drawing drawing, InventoryPage page)
    {
        TextStyle small = look.Colors.Small;

        for (int button = 0; button < look.Buttons.Count; button++)
        {
            MenuBox box = InventoryLayout.GetButton(drawing.Layout.Look, button);
            DrawBox(drawing, box, button == page.PointedButton ? look.Colors.Chosen : look.Colors.Edge, EdgeWidth);
            DrawBox(drawing, box, look.Colors.Panel);
            Write(drawing, texts!.Value.Buttons[button], small, box.Center - new Vector2(0f, small.LineHeight / 2f), TextAlignment.Center, grows: false);
        }
    }

    /// <summary>The frames lie on top of the squares, so that they are never half hidden.</summary>
    private void DrawFrames(in Drawing drawing, InventoryPage page)
    {
        if (page.Carried is null && page.Chosen is SquarePlace chosen)
        {
            DrawFrame(drawing, GetSquare(drawing, page, chosen), look.Colors.Chosen);
        }
        else if (page.Goal is SquarePlace goal)
        {
            DrawFrame(drawing, GetSquare(drawing, page, goal), page.IsGoalAccepted ? look.Colors.Accepted : look.Colors.Worse);
        }
    }

    /// <summary>What is carried hangs below the mouse, or a little above the square that the keys mean.</summary>
    private void DrawCarried(in Drawing drawing, InventoryPage page, Vector2? pointer)
    {
        if (page.Carried is not SquarePlace carried)
        {
            return;
        }

        Vector2 middle = page.FollowsMouse && pointer is Vector2 mouse
            ? drawing.Layout.Fit.FromScreen(mouse)
            : GetSquare(drawing, page, page.Goal ?? carried).Center - new Vector2(0f, WordGap);
        DrawStack(drawing, page.Grids[carried], middle, drawing.Layout.Look.SquareSize * CarriedShare);
    }

    private static MenuBox GetSquare(in Drawing drawing, InventoryPage page, SquarePlace place)
    {
        return InventoryLayout.GetSquare(drawing.Layout.Look, page.Grids.Grids[place.Grid].Name, place.Square);
    }

    private void DrawStack(in Drawing drawing, in ThingStack stack, Vector2 middle, float size)
    {
        SpriteSheet sheet = pictures.TryGetValue(stack.Thing, out SpriteSheet? found)
            ? found
            : throw new ShvlchckException(InventoryViewsErrorCodes.MissingPicture, $"There is no picture for the thing '{stack.Thing}'. Give the painter one.");
        Vector2 picture = new(sheet.Texture.Width, sheet.Texture.Height);
        drawing.Frame.DrawOnScreen(new Sprite(sheet)
        {
            Position = new Vector3(drawing.Layout.Fit.ToScreen(middle), 0f),
            Size = picture * (size * PictureShare / MathF.Max(picture.X, picture.Y) * drawing.Layout.Fit.Scale),
        });

        if (stack.Count > 1)
        {
            // The number stands in a corner of its own, so that it can be read on every picture.
            TextStyle small = look.Colors.Small with { Color = Color.White };
            string count = stack.Count.ToString(CultureInfo.InvariantCulture);
            Vector2 corner = middle + new Vector2(size / 2f);
            Vector2 behind = new(6f + (count.Length * 10f), small.LineHeight);
            DrawPixels(drawing.Frame, drawing.Layout.Fit.ToScreen(corner - (behind / 2f)), behind * drawing.Layout.Fit.Scale, look.Colors.Square);
            Write(drawing, count, small, corner - new Vector2(behind.X / 2f, behind.Y), TextAlignment.Center, grows: false);
        }
    }

    private void DrawPanel(in Drawing drawing, MenuBox box)
    {
        DrawBox(drawing, box, look.Colors.Edge, EdgeWidth);
        DrawBox(drawing, box, look.Colors.Panel);
    }

    private void DrawFrame(in Drawing drawing, MenuBox box, Color color)
    {
        DrawBox(drawing, new MenuBox(box.Left - ChosenWidth, box.Top - ChosenWidth, box.Width + (ChosenWidth * 2f), ChosenWidth), color);
        DrawBox(drawing, new MenuBox(box.Left - ChosenWidth, box.Bottom, box.Width + (ChosenWidth * 2f), ChosenWidth), color);
        DrawBox(drawing, new MenuBox(box.Left - ChosenWidth, box.Top, ChosenWidth, box.Height), color);
        DrawBox(drawing, new MenuBox(box.Right, box.Top, ChosenWidth, box.Height), color);
    }

    private void DrawBox(in Drawing drawing, MenuBox box, Color color, float around = 0f)
    {
        Vector2 size = new(box.Width + (around * 2f), box.Height + (around * 2f));
        DrawPixels(drawing.Frame, drawing.Layout.Fit.ToScreen(box.Center), size * drawing.Layout.Fit.Scale, color);
    }

    private void DrawPixels(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.DrawOnScreen(new Sprite(white) { Position = new Vector3(middle, 0f), Size = size, Tint = color });
    }

    private void Write(
        in Drawing drawing, string content, TextStyle text, Vector2 place, TextAlignment alignment = TextAlignment.Left, float? width = null, bool grows = true)
    {
        if (content.Length == 0)
        {
            return;
        }

        DesignFit fit = drawing.Layout.Fit;
        drawing.Frame.DrawOnScreen(new Text(font, content)
        {
            LineHeight = text.LineHeight * (grows ? drawing.TextScale : 1f) * fit.Scale,
            Position = new Vector3(fit.ToScreen(place), 0f),
            Alignment = alignment,
            Color = text.Color,
            WrapWidth = width * fit.Scale,
        });
    }

    /// <summary>What all parts of the page need while it is drawn.</summary>
    private readonly record struct Drawing(Frame Frame, InventoryLayout Layout, float TextScale);
}
