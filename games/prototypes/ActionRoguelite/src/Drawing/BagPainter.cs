// 261231_code
// 261231_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Bag;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the page with the bag, the storage chest and what she wears.</summary>
/// <param name="look">Where everything is, its colors and its texts.</param>
/// <param name="rules">All things that there are.</param>
/// <param name="font">The font.</param>
/// <param name="shapes">Draws boxes.</param>
/// <param name="shelf">The pictures.</param>
internal sealed class BagPainter(BagLookFile look, CarryingRules rules, Font font, PlainShapes shapes, PictureShelf shelf)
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

    private readonly Dictionary<string, SpriteSheet> pictures = rules.Items.ToDictionary(item => item.Key, item => new SpriteSheet(shelf.Get(item.Value.Picture), 1f));
    private readonly BagHints hints = new(look);

    /// <summary>Texts of the page that shows now. Making them anew in each frame would be a waste.</summary>
    private (BagPage? Page, SquarePlace? Told, int ChangeCount, int Health, bool IsGamepadInUse) shownFor;
    private BagHint? hint;
    private string notes = "";
    private string help = "";
    private string[] buttonTexts = [];

    /// <summary>Draws the page.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="page">The page.</param>
    /// <param name="run">Whoever holds the things.</param>
    /// <param name="pointer">Where the mouse is, in pixels, or null.</param>
    /// <param name="textScale">How large the player wants texts.</param>
    /// <param name="nameKeys">Puts the names of keys and buttons into a text.</param>
    /// <param name="isGamepadInUse">Whether the player uses a gamepad, which has other names for its buttons.</param>
    public void Draw(
        Frame frame, BagPage page, IBagHolder run, Vector2? pointer, float textScale, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        Prepare(page, run, nameKeys, isGamepadInUse);
        BagLayout layout = BagLayout.Choose(look, frame.ScreenSize);
        Page drawing = new(frame, layout, Math.Min(textScale, MostTextScale));
        shapes.Cover(frame, look.Colors.Shade);

        for (int grid = 0; grid < run.Belongings.Grids.Grids.Count; grid++)
        {
            DrawGrid(drawing, page, grid);
        }

        Write(drawing, notes, look.Colors.Text, new Vector2(layout.Look.Notes[0], layout.Look.Notes[1]));
        Write(
            drawing,
            page.Message ?? help,
            page.Message is null ? look.Colors.Text : look.Colors.Text with { Color = look.Colors.Heading.Color },
            new Vector2(layout.Look.Message[0], layout.Look.Message[1]),
            TextAlignment.Center,
            layout.Look.Hint[2]);
        DrawHint(drawing);
        DrawButtons(drawing, page);
        DrawFrames(drawing, page);
        DrawCarried(drawing, page, pointer);
    }

    /// <summary>Writes a word above each thing on the ground for which the bag has no room.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="visit">The room.</param>
    /// <param name="camera">The camera.</param>
    /// <param name="lineHeight">How high the word is, in pixels.</param>
    public void DrawWordsOnGround(Frame frame, RoomVisit visit, Camera camera, float lineHeight)
    {
        foreach (GroundThing thing in visit.Ground.All)
        {
            if (thing.IsRefused && camera.WorldToScreen(RoomShapes.ToWorld(thing.Place, look.TilesOnGround), frame.ScreenSize) is Vector2 place)
            {
                Text text = new(font, look.Texts.NoRoom)
                {
                    LineHeight = lineHeight,
                    Position = new Vector3(place.X, place.Y - (lineHeight * 1.3f), 0f),
                    Alignment = TextAlignment.Center,
                    Color = look.Colors.Heading.Color,
                };
                Vector2 size = text.Measure();
                shapes.DrawBox(frame, new Vector2(place.X, place.Y - (lineHeight * 0.8f)), size + new Vector2(lineHeight * 0.6f, lineHeight * 0.2f), look.Colors.Closed);
                frame.DrawOnScreen(text);
            }
        }
    }

    private void Prepare(BagPage page, IBagHolder run, Func<string, string> nameKeys, bool isGamepadInUse)
    {
        var now = (page, page.Told, run.Belongings.Grids.ChangeCount, run.Health, isGamepadInUse);

        if (shownFor == now)
        {
            return;
        }

        shownFor = now;
        ThingStack stack = page.Told is SquarePlace place ? run.Belongings.Grids[place] : default;
        hint = stack.IsEmpty ? null : hints.Tell(run, stack.Thing, stack.Count, page.Told!.Value.Grid == Belongings.Worn);
        help = nameKeys(look.Texts.Help);
        buttonTexts = [.. look.Buttons.Select(button => nameKeys(button.Text))];
        notes = look.Texts.Notes
            .Replace("{hearts}", Write(run.Health), StringComparison.Ordinal)
            .Replace("{most}", Write(run.MostHealth), StringComparison.Ordinal)
            .Replace("{bricks}", Write(run.Bricks), StringComparison.Ordinal)
            .Replace("{kept}", Write(run.KeptBricks), StringComparison.Ordinal);
    }

    private void DrawGrid(in Page drawing, BagPage page, int grid)
    {
        BagLayout layout = drawing.Layout;
        ReadOnlySpan<ThingStack> squares = page.Belongings.Grids.GetSquares(grid);
        MenuBox around = layout.GetAround(grid, squares.Length);
        BagGridLook place = layout.GetGrid(grid);
        bool isShut = grid == Belongings.Chest && !page.IsChestOpen;

        if (grid != Belongings.Worn)
        {
            DrawPanel(drawing, new MenuBox(around.Left - PanelMargin, around.Top - PanelMargin, around.Width + (PanelMargin * 2f), around.Height + (PanelMargin * 2f)));
        }

        Write(drawing, place.Heading, look.Colors.Heading, new Vector2(around.Left, around.Top - PanelMargin - look.Colors.Heading.LineHeight - 6f));

        for (int square = 0; square < squares.Length; square++)
        {
            SquarePlace here = new(grid, square);
            MenuBox box = layout.GetSquare(here);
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

            if (grid == Belongings.Worn)
            {
                DrawWordOfPlace(drawing, rules.Inventory.Worn[square].Word, box, place.Columns == 1);
            }
        }

        if (isShut)
        {
            DrawBox(drawing, around, look.Colors.Closed, PanelMargin - EdgeWidth);
            Write(
                drawing, look.Texts.ChestIsShut, look.Colors.Heading, around.Center - new Vector2(0f, look.Colors.Heading.LineHeight), TextAlignment.Center, around.Width * 0.8f);
        }
    }

    private void DrawWordOfPlace(in Page drawing, string word, MenuBox box, bool isBeside)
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

    private void DrawHint(in Page drawing)
    {
        IReadOnlyList<float> sides = drawing.Layout.Look.Hint;
        MenuBox box = new(sides[0], sides[1], sides[2], sides[3]);
        BagColors colors = look.Colors;
        DrawPanel(drawing, box);

        if (hint is null)
        {
            Write(drawing, look.Texts.Nothing, colors.Text, new Vector2(box.Left + Inside, box.Top + Inside));
            return;
        }

        float middle = box.Left + (box.Width * LinesFrom);
        Write(drawing, hint.Name, colors.Heading, new Vector2(box.Left + Inside, box.Top + 8f));
        Write(
            drawing, hint.About, colors.Text, new Vector2(box.Left + Inside, box.Top + 12f + (colors.Heading.LineHeight * drawing.TextScale)),
            width: middle - box.Left - (Inside * 2f));

        if (hint.Compared is string compared)
        {
            Write(drawing, compared, colors.Small, new Vector2(middle, box.Top + 10f));
        }

        // A tool has five numbers. In a wide and low box they need a second column.
        float column = (box.Right - middle) * 0.5f;
        float firstLine = box.Top + 14f + (colors.Small.LineHeight * drawing.TextScale);
        float lineHeight = colors.Small.LineHeight * drawing.TextScale * 1.12f;
        int linesInColumn = Math.Max(1, (int)((box.Bottom - firstLine) / lineHeight));

        for (int line = 0; line < hint.Lines.Count; line++)
        {
            HintLine shown = hint.Lines[line];
            Color color = shown.Sign > 0 ? colors.Better : shown.Sign < 0 ? colors.Worse : colors.Text.Color;
            Vector2 place = new(middle + (line / linesInColumn * column), firstLine + (line % linesInColumn * lineHeight));
            Write(drawing, shown.Text, colors.Small with { Color = color }, place);
        }
    }

    private void DrawButtons(in Page drawing, BagPage page)
    {
        for (int button = 0; button < look.Buttons.Count; button++)
        {
            MenuBox box = drawing.Layout.GetButton(button);
            DrawBox(drawing, box, button == page.PointedButton ? look.Colors.Chosen : look.Colors.Edge, EdgeWidth);
            DrawBox(drawing, box, look.Colors.Panel);
            Write(drawing, buttonTexts[button], look.Colors.Small, box.Center - new Vector2(0f, look.Colors.Small.LineHeight / 2f), TextAlignment.Center, grows: false);
        }
    }

    /// <summary>The frames lie on top of the squares, so that they are never half hidden.</summary>
    private void DrawFrames(in Page drawing, BagPage page)
    {
        if (page.Carried is null && page.Chosen is SquarePlace chosen)
        {
            DrawFrame(drawing, drawing.Layout.GetSquare(chosen), look.Colors.Chosen);
        }
        else if (page.Goal is SquarePlace goal)
        {
            DrawFrame(drawing, drawing.Layout.GetSquare(goal), page.IsGoalAccepted ? look.Colors.Accepted : look.Colors.Worse);
        }
    }

    /// <summary>What is carried hangs below the mouse, or a little above the square that the keys mean.</summary>
    private void DrawCarried(in Page drawing, BagPage page, Vector2? pointer)
    {
        if (page.Carried is not SquarePlace carried)
        {
            return;
        }

        Vector2 middle = page.FollowsMouse && pointer is Vector2 mouse
            ? drawing.Layout.Fit.FromScreen(mouse)
            : drawing.Layout.GetSquare(page.Goal ?? carried).Center - new Vector2(0f, WordGap);
        DrawStack(drawing, page.Belongings.Grids[carried], middle, drawing.Layout.Look.SquareSize * CarriedShare);
    }

    private void DrawStack(in Page drawing, in ThingStack stack, Vector2 middle, float size)
    {
        SpriteSheet sheet = pictures[stack.Thing];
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
            Vector2 corner = middle + new Vector2(size / 2f);
            Vector2 behind = new(stack.Count > 9 ? 26f : 16f, small.LineHeight);
            shapes.DrawBox(drawing.Frame, drawing.Layout.Fit.ToScreen(corner - (behind / 2f)), behind * drawing.Layout.Fit.Scale, look.Colors.Square);
            Write(drawing, Write(stack.Count), small, corner - new Vector2(behind.X / 2f, behind.Y), TextAlignment.Center, grows: false);
        }
    }

    private void DrawPanel(in Page drawing, MenuBox box)
    {
        DrawBox(drawing, box, look.Colors.Edge, EdgeWidth);
        DrawBox(drawing, box, look.Colors.Panel);
    }

    private void DrawFrame(in Page drawing, MenuBox box, Color color)
    {
        foreach ((float x, float y, float width, float height) in new[]
        {
            (box.Center.X, box.Top - (ChosenWidth / 2f), box.Width + (ChosenWidth * 2f), ChosenWidth),
            (box.Center.X, box.Bottom + (ChosenWidth / 2f), box.Width + (ChosenWidth * 2f), ChosenWidth),
            (box.Left - (ChosenWidth / 2f), box.Center.Y, ChosenWidth, box.Height),
            (box.Right + (ChosenWidth / 2f), box.Center.Y, ChosenWidth, box.Height),
        })
        {
            shapes.DrawBox(drawing.Frame, drawing.Layout.Fit.ToScreen(new Vector2(x, y)), new Vector2(width, height) * drawing.Layout.Fit.Scale, color);
        }
    }

    private void DrawBox(in Page drawing, MenuBox box, Color color, float around = 0f)
    {
        shapes.DrawBox(
            drawing.Frame, drawing.Layout.Fit.ToScreen(box.Center), new Vector2(box.Width + (around * 2f), box.Height + (around * 2f)) * drawing.Layout.Fit.Scale, color);
    }

    private void Write(
        in Page drawing, string content, TextStyle text, Vector2 place, TextAlignment alignment = TextAlignment.Left, float? width = null, bool grows = true)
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

    private static string Write(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>What all parts of the page need while it is drawn.</summary>
    private readonly record struct Page(Frame Frame, BagLayout Layout, float TextScale);
}
