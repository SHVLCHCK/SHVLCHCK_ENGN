// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Menus;

/// <summary>Draws menus on top of everything else. What is drawn later covers what was drawn before.</summary>
public sealed class MenuPainter
{
    /// <summary>How wide the bar is that shows how far a list is scrolled, as a part of the space between texts.</summary>
    private const float ScrollBarShare = 0.25f;

    private readonly MenuStyle style;
    private readonly PlainTexts plainTexts;
    private readonly PlainBoxes boxes;
    private readonly ControlsMenuPainter controlsPainter;
    private readonly SettingsMenuPainter settingsPainter;
    private readonly ManualMenuPainter manualPainter;
    private readonly ResultsMenuPainter resultsPainter;
    private readonly QuestsMenuPainter questsPainter;
    private readonly Font font;
    private readonly MenuLookPainter? look;

    /// <summary>Prepares for drawing. Call this while the game loads.</summary>
    /// <param name="style">The sizes and colors.</param>
    /// <param name="font">The font, which <see cref="Font.Load"/> reads with the name in <see cref="MenuStyle.Font"/>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ArgumentException">Thrown when the style has a <see cref="MenuStyle.Look"/>, which needs files of its own.</exception>
    public MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics)
        : this(style, font, graphics, CheckHasNoLook(style))
    {
    }

    private MenuPainter(MenuStyle style, Font font, GraphicsDevice graphics, MenuLookPainter? look)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(graphics);
        this.look = look;
        this.style = style;
        this.font = font;
        plainTexts = new PlainTexts(font, look?.Look.Outline);
        boxes = new PlainBoxes(graphics);
        controlsPainter = new ControlsMenuPainter(this, font);
        settingsPainter = new SettingsMenuPainter(this, font);
        resultsPainter = new ResultsMenuPainter(this);
        questsPainter = new QuestsMenuPainter(this);
        manualPainter = new ManualMenuPainter(this, boxes);
    }

    /// <summary>Reads the font of a style, and the letters and signs of its <see cref="MenuStyle.Look"/>. Call this while the game loads.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="style">The sizes and colors.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>What draws the menus. With a look, its letters are sharp at every size.</returns>
    /// <exception cref="ShvlchckException">Thrown when one of the files is missing or has a mistake.</exception>
    public static MenuPainter Load(GameData data, MenuStyle style, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(graphics);

        if (style.Look is not MenuLook look)
        {
            return new MenuPainter(style, Font.Load(data, style.Font, graphics), graphics);
        }

        RaisedLetters? letters = look.Heading is null ? null : RaisedLetters.Load(data, look.Heading.Letters, graphics);
        SignSheet? signs = look.Mark is null ? null : SignSheet.Load(data, look.Mark.File, graphics);

        if (signs is not null && !signs.Has(look.Mark!.Sign))
        {
            throw new ShvlchckException(
                MenuErrorCodes.MistakeInMenu, $"The mark of the menus is '{look.Mark.Sign}', but {look.Mark.File} has only these signs: {string.Join(", ", signs.Names)}.");
        }

        return new MenuPainter(style, Font.LoadSharp(data, style.Font, graphics), graphics, new MenuLookPainter(look, letters, signs));
    }

    /// <summary>Covers the game with the shade, and draws a menu on it. The sizes of its texts are those of the style that the menu has.</summary>
    /// <typeparam name="TAction">The game's enum with everything that a line can do.</typeparam>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The menu.</param>
    /// <param name="note">
    /// The text below the heading, when the game puts something into it, such as a score. Without it, the one of the screen.
    /// </param>
    public void Draw<TAction>(Frame frame, Menu<TAction> menu, string? note = null)
        where TAction : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        MenuScreen<TAction> screen = menu.Screen;
        MenuStyle shown = menu.Style;
        MenuBox first = menu.GetRow(0);
        bool isAtLeft = screen.Left is not null;
        float x = isAtLeft ? first.Left : shown.DesignWidth / 2f;
        TextAlignment alignment = isAtLeft ? TextAlignment.Left : TextAlignment.Center;
        DrawShade(frame, screen.Shade);
        float bottom = first.Top + (screen.Items.Count * first.Height);
        DrawPanel(frame, shown, first with { Top = screen.HeadingTop, Height = bottom - screen.HeadingTop }, screen.Panel);
        WriteHeading(frame, screen.Heading, shown.Heading with { LineHeight = screen.HeadingLineHeight ?? shown.Heading.LineHeight }, x, screen.HeadingTop, alignment);

        if ((note ?? screen.Note) is string shownNote)
        {
            Write(frame, shownNote, shown.Note, x, screen.NoteTop, alignment);
        }

        for (int index = 0; index < screen.Items.Count; index++)
        {
            DrawItem(frame, menu, index);
        }
    }

    /// <summary>Covers the game with the shade, and draws the page for keys and buttons on it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page. A text that is too long for its place is written smaller.</param>
    public void Draw(Frame frame, ControlsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        controlsPainter.Draw(frame, menu);
    }

    /// <summary>Covers the game with the shade, and draws the page for settings on it, or the one for keys that is open inside it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page. A text that is too long for its place is written smaller.</param>
    public void Draw(Frame frame, SettingsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);

        if (menu.KeysPage is ControlsMenu keysPage)
        {
            Draw(frame, keysPage);
            return;
        }

        DrawShade(frame);
        settingsPainter.Draw(frame, menu);
    }

    /// <summary>Covers the game with the shade, and draws the page with the manual on it.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, ManualMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        manualPainter.Draw(frame, menu);
    }

    /// <summary>Draws the page with results and darkens what is behind it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, ResultsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        resultsPainter.Draw(frame, menu);
    }

    /// <summary>Darkens the frame and draws the page with what is open and what is done.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="menu">The page.</param>
    public void Draw(Frame frame, QuestsMenu menu)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(menu);
        DrawShade(frame);
        questsPainter.Draw(frame, menu);
    }

    /// <summary>Tells the player that something could not be read or saved. Draws nothing when all is well.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="problem">What went wrong, from <see cref="SafePlayerFiles.Problem"/>.</param>
    /// <param name="texts">What to say, and where.</param>
    public void DrawProblem(Frame frame, PlayerFileProblem problem, PlayerFileTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);

        if (problem != PlayerFileProblem.None)
        {
            string text = problem == PlayerFileProblem.Unreadable ? texts.Unreadable : texts.NotSaved;
            Write(frame, text, texts.Style, style.DesignWidth / 2f, texts.Top);
        }
    }

    /// <summary>Writes a text of your own on a menu, such as a list of high scores.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="content">The text.</param>
    /// <param name="textStyle">Its size and color.</param>
    /// <param name="x">Where it is from the left, in the unit of <see cref="MenuStyle.DesignWidth"/>.</param>
    /// <param name="top">Where its top is, in the same unit.</param>
    /// <param name="alignment">Whether <paramref name="x"/> is its middle, its left end or its right end.</param>
    public void Write(
        Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(textStyle);
        plainTexts.Draw(frame, GetFit(frame), content, textStyle, textStyle.Color, new Vector2(x, top), alignment);
    }

    /// <summary>Writes a few words with the raised letters of the headings, such as a second name of the game.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="content">The text.</param>
    /// <param name="words">How it looks.</param>
    /// <param name="lineHeight">The height of its line, in the unit of <see cref="MenuStyle.DesignWidth"/>.</param>
    /// <param name="x">Where it is from the left, in the same unit.</param>
    /// <param name="top">Where the top of its line is.</param>
    /// <param name="alignment">Whether <paramref name="x"/> is its middle, its left end or its right end.</param>
    /// <exception cref="InvalidOperationException">Thrown when the look of the menus has no raised letters for the text.</exception>
    public void WriteRaised(
        Frame frame, string content, RaisedWords words, float lineHeight, float x, float top, TextAlignment alignment = TextAlignment.Center)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(words);

        if (look?.CanWrite(content) != true)
        {
            throw new InvalidOperationException($"The menus have no raised letters for '{content}'. Add them to the file that 'look.heading.letters' of the style names.");
        }

        DesignFit fit = GetFit(frame);
        look.Write(frame, fit, content, words, lineHeight, new Vector2(x, top), alignment, FindSpace(x, alignment));
    }

    /// <summary>Writes the heading of a menu or a page, with raised letters when the look has them.</summary>
    internal void WriteHeading(Frame frame, string content, TextStyle textStyle, float x, float top, TextAlignment alignment = TextAlignment.Center)
    {
        if (look?.Look.Heading is MenuHeading heading && look.CanWrite(content))
        {
            WriteRaised(frame, content, heading.Words, textStyle.LineHeight, x, top, alignment);
        }
        else
        {
            Write(frame, content, textStyle, x, top, alignment);
        }
    }

    /// <summary>Draws the panel of the look behind a page. Without a look, there is none.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="shown">The style of the page.</param>
    /// <param name="content">What is on the panel.</param>
    /// <param name="parts">What it is made of, or null for the panel of the look.</param>
    internal void DrawPanel(Frame frame, MenuStyle shown, in MenuBox content, IReadOnlyList<RaisedPart>? parts = null)
    {
        if (look is not null && (parts ?? look.Look.Panel) is IReadOnlyList<RaisedPart> panel)
        {
            look.DrawPanel(frame, GetFit(frame), shown, content, panel);
        }
    }

    /// <summary>Draws what is behind a line or a button that is not chosen. Without a look, that is nothing.</summary>
    internal void DrawRow(Frame frame, in MenuBox row)
    {
        if (look?.Look.Row is IReadOnlyList<RaisedPart> parts)
        {
            look.DrawParts(frame, GetFit(frame), row, parts);
        }
    }

    /// <summary>Draws what is behind the line or the button that is chosen.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="row">Where it is.</param>
    /// <param name="color">Its color when there is no look.</param>
    /// <param name="marked">The space at its left end in which the mark has room, or null for no mark.</param>
    internal void DrawSelectedRow(Frame frame, in MenuBox row, Color color, float? marked = null)
    {
        if (look?.Look.SelectedRow is IReadOnlyList<RaisedPart> parts)
        {
            look.DrawParts(frame, GetFit(frame), row, parts);
        }
        else
        {
            DrawBox(frame, row, color);
        }

        if (marked is float margin)
        {
            look?.DrawMark(frame, GetFit(frame), row, margin);
        }
    }

    private static MenuLookPainter? CheckHasNoLook(MenuStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.Look is null
            ? null
            : throw new ArgumentException("This style has a look with files of its own. Create the painter with MenuPainter.Load(data, style, graphics).", nameof(style));
    }

    private DesignFit GetFit(Frame frame)
    {
        return DesignFit.Create(style.DesignWidth, style.DesignHeight, frame.ScreenSize);
    }

    /// <summary>Gives how wide a text can be that begins, ends or has its middle at a place.</summary>
    private float FindSpace(float x, TextAlignment alignment)
    {
        float toRight = style.DesignWidth - style.RowMargin - x;
        float toLeft = x - style.RowMargin;
        return MathF.Max(1f, alignment switch
        {
            TextAlignment.Left => toRight,
            TextAlignment.Right => toLeft,
            _ => 2f * MathF.Min(toLeft, toRight),
        });
    }

    private void DrawShade(Frame frame, Color? color = null)
    {
        Vector2 wholeScreen = new(frame.ScreenSize.Width, frame.ScreenSize.Height);
        boxes.DrawPixels(frame, wholeScreen / 2f, wholeScreen, color ?? style.Shade);
    }

    private void DrawItem<TAction>(Frame frame, Menu<TAction> menu, int index)
        where TAction : struct, Enum
    {
        MenuItem<TAction> item = menu.Screen.Items[index];
        MenuBox row = menu.GetRow(index);
        MenuStyle shown = menu.Style;
        bool isSelected = index == menu.SelectedIndex;
        TextStyle textStyle = isSelected ? shown.Item with { Color = shown.SelectedColor } : shown.Item;

        if (isSelected)
        {
            DrawSelectedRow(frame, row, shown.SelectedRowColor, shown.RowMargin);
        }
        else
        {
            DrawRow(frame, row);
        }

        float top = row.Center.Y - (shown.Item.LineHeight / 2f);

        if (GetValue(item, shown, menu.Settings?.Current) is not string value)
        {
            bool isAtLeft = menu.Screen.Left is not null;
            Write(frame, item.Text, textStyle, isAtLeft ? row.Left + shown.RowMargin : row.Center.X, top, isAtLeft ? TextAlignment.Left : TextAlignment.Center);
            return;
        }

        Write(frame, item.Text, textStyle, row.Left + shown.RowMargin, top, TextAlignment.Left);
        Write(frame, value, textStyle, row.Right - shown.RowMargin, top, TextAlignment.Right);

        if (menu.Settings is SettingsKeeper settings && Menu<TAction>.HasSlider(item.Setting))
        {
            DrawSlider(frame, shown.Slider, menu.GetSlider(index), GetSliderValue(item.Setting, settings.Current) / 100f);
        }
    }

    /// <summary>Gives the text at the right end of a line, or null when the line has only one text.</summary>
    private static string? GetValue<TAction>(MenuItem<TAction> item, MenuStyle look, PlayerSettings? settings)
        where TAction : struct, Enum
    {
        if (settings is null || item.Setting is null)
        {
            return item.Value;
        }

        return item.Setting == MenuSetting.FullScreen
            ? settings.IsFullScreen ? look.On : look.Off
            : GetSliderValue(item.Setting, settings).ToString();
    }

    private static int GetSliderValue(MenuSetting? setting, PlayerSettings settings)
    {
        return setting switch
        {
            MenuSetting.MusicVolume => settings.MusicVolume,
            MenuSetting.VoicesVolume => settings.ShownVoicesVolume,
            MenuSetting.VibrationStrength => settings.ShownVibrationStrength,
            _ => settings.EffectsVolume,
        };
    }

    /// <summary>Writes a text into the middle of a box from top to bottom, and smaller when it is too long.</summary>
    internal void WriteInto(Frame frame, string content, TextStyle look, MenuBox box, float margin, TextAlignment alignment)
    {
        float space = MathF.Max(1f, box.Width - (1.5f * margin));
        float width = font.MeasureWidth(content, look.LineHeight);
        float lineHeight = width > space ? look.LineHeight * space / width : look.LineHeight;
        float x = alignment switch
        {
            TextAlignment.Left => box.Left + margin,
            TextAlignment.Right => box.Right - margin,
            _ => box.Center.X,
        };
        Write(frame, content, look with { LineHeight = lineHeight }, x, box.Center.Y - (lineHeight / 2f), alignment);
    }

    /// <summary>Draws a bar that shows a number, as full as the number says.</summary>
    internal void DrawSlider(Frame frame, SliderStyle bar, MenuBox slider, float fullPart)
    {
        DrawPartsOrBox(frame, slider, look?.Look.SliderEmpty, bar.EmptyColor);

        if (fullPart > 0f)
        {
            DrawPartsOrBox(frame, slider with { Width = slider.Width * fullPart }, look?.Look.SliderFull, bar.FullColor);
        }
    }

    private void DrawPartsOrBox(Frame frame, in MenuBox box, IReadOnlyList<RaisedPart>? parts, Color color)
    {
        if (parts is null)
        {
            DrawBox(frame, box, color);
        }
        else
        {
            look!.DrawParts(frame, GetFit(frame), box, parts);
        }
    }

    /// <summary>Shows beside a list how far it is scrolled. A list that shows completely has no bar.</summary>
    /// <param name="frame">The picture to draw on.</param>
    /// <param name="look">The sizes and colors.</param>
    /// <param name="lines">Which lines show.</param>
    /// <param name="firstRow">Where the first of them is.</param>
    internal void DrawScrollBar(Frame frame, MenuStyle look, ScrollingList lines, MenuBox firstRow)
    {
        if (!lines.HasMoreAbove && !lines.HasMoreBelow)
        {
            return;
        }

        float height = lines.ShownCount * firstRow.Height;
        float width = look.RowMargin * ScrollBarShare;
        MenuBox bar = new(firstRow.Right + width, firstRow.Top, width, height);
        DrawBox(frame, bar, look.Slider.EmptyColor);
        DrawBox(
            frame,
            bar with { Top = bar.Top + (height * lines.FirstVisible / lines.Count), Height = height * lines.ShownCount / lines.Count },
            look.Slider.FullColor);
    }

    internal void DrawBox(Frame frame, MenuBox box, Color color)
    {
        boxes.Draw(frame, GetFit(frame), box, color);
    }
}
