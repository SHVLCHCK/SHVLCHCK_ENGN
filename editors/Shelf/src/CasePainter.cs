// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <summary>Paints the wooden case and what stands in it. All places are in units from the top left of the page.</summary>
/// <param name="look">The sizes and colors.</param>
/// <param name="wood">The pictures of the wood.</param>
internal sealed class CasePainter(CaseFile look, WoodPictures wood)
{
    private ToolScreen screen = null!;

    /// <summary>Where the top left of the page is on the screen, in pixels. It moves up when the page is scrolled.</summary>
    private Vector2 origin;

    /// <summary>Has to be called in every step, before anything is painted.</summary>
    public void Begin(ToolScreen toolScreen, Vector2 pageOrigin)
    {
        screen = toolScreen;
        origin = pageOrigin;
    }

    /// <summary>Paints the back wall with the shade on it.</summary>
    public void PaintWall(in CaseLayout layout)
    {
        CaseFrame frame = look.Frame;
        float width = layout.InnerRight - layout.InnerLeft;
        PaintTiles(wood.Wall, layout.InnerLeft, frame.Top, width, layout.Bottom - frame.Top, look.Colors.Wall);
        PaintShadeDown(look.Shades.UnderRail, layout.InnerLeft, frame.Top + frame.RailHeight, width, layout.Bottom);

        CaseShade beside = look.Shades.BesideUpright;

        for (int step = 0; step < beside.Length; step++)
        {
            PaintBox(layout.InnerLeft + step, frame.Top, 1f, layout.Bottom - frame.Top, FindShade(beside, step));
        }

        for (int row = 0; row < layout.Boards; row++)
        {
            PaintShadeDown(look.Shades.UnderBoard, layout.InnerLeft, layout.FindBoard(row) + look.Boards.Height, width, layout.Bottom);
        }
    }

    /// <summary>Paints the posts and boards. They cover the lower part of the shadows on the wall.</summary>
    public void PaintFrame(in CaseLayout layout)
    {
        CaseFrame frame = look.Frame;
        float left = frame.Side;
        float right = layout.InnerRight;
        float postTop = frame.Top + frame.RailHeight;
        float postHeight = layout.Bottom + frame.Bottom - postTop;
        PaintTiles(wood.LeftUpright, left, postTop, frame.UprightWidth, postHeight, look.Colors.Wood);
        PaintTiles(wood.RightUpright, right, postTop, frame.UprightWidth, postHeight, look.Colors.Wood);
        PaintTiles(wood.Rail, left, frame.Top, layout.Width - (2f * left), frame.RailHeight, look.Colors.Wood);
        PaintTiles(wood.LeftRailEnd, left, frame.Top, frame.UprightWidth, frame.RailHeight, look.Colors.Wood);
        PaintTiles(wood.RightRailEnd, right, frame.Top, frame.UprightWidth, frame.RailHeight, look.Colors.Wood);

        for (int row = 0; row < layout.Boards; row++)
        {
            PaintBoard(layout, row);
        }
    }

    public void PaintWallShadow(float middle, float board, bool isRaised)
    {
        CasePart shadow = look.Cartridges.WallShadow;
        float shift = isRaised ? look.Cartridges.RaisedShadowShift : 0f;
        PaintPicture(wood.CartridgeShadow, FindArea(middle + shadow.X + shift, board + shadow.Y + shift, shadow.Width, shadow.Height));
    }

    /// <summary>Paints a cartridge with its shadow on the board and the paper with its name.</summary>
    public void PaintCartridge(ShelfCartridge cartridge, float middle, float board, bool isRaised)
    {
        CaseCartridges sizes = look.Cartridges;
        PaintPicture(
            wood.FootShadow,
            FindArea(sizes.FootShadow, middle, board),
            isRaised ? sizes.RaisedFootStrength : 1f);
        float stand = board - (isRaised ? sizes.Raise : 0f);

        if (cartridge.Picture is SpriteSheet sheet)
        {
            PaintPicture(sheet, FindArea(sizes.Picture, middle, stand));
        }
        else
        {
            PaintPlain(cartridge.Cartridge.Name, FindArea(sizes.Plain, middle, stand));
        }

        PaintLabel(cartridge.Cartridge.Name, FindArea(sizes.Label, middle, board));
    }

    /// <summary>Paints the box with the sentence about a cartridge.</summary>
    public void PaintSentence(IReadOnlyList<string> lines, float middle, float board, bool isBelowButton)
    {
        CaseSentence sizes = look.Sentence;
        float left = middle + sizes.X;
        float top = board + (isBelowButton ? sizes.YBelowButton : sizes.Y);
        float height = (2f * sizes.Padding) + (lines.Count * sizes.LineHeight);
        ScreenArea shadow = FindArea(left + sizes.Shadow.X, top + sizes.Shadow.Y, sizes.Width, height);
        screen.PaintBox(shadow, sizes.Shadow.Color, hasRoundCorners: true);
        PaintDarkBox(left, top, sizes.Width, height);

        for (int index = 0; index < lines.Count; index++)
        {
            float lineTop = top + sizes.Padding + (index * sizes.LineHeight);
            PaintCentered(lines[index], FindArea(left, lineTop, sizes.Width, sizes.LineHeight), screen.Style.Colors.Text);
        }
    }

    /// <summary>Paints a dark box with a line around it, on which texts can be read in front of the wood.</summary>
    public void PaintDarkBox(float left, float top, float width, float height)
    {
        ScreenArea area = FindArea(left, top, width, height);
        PanelColors colors = screen.Style.Colors;
        screen.PaintBox(area, colors.Line, hasRoundCorners: true);
        screen.PaintBox(area.Shrink(MathF.Max(1f, MathF.Round(screen.Scale))), colors.Popup, hasRoundCorners: true);
    }

    /// <summary>Finds the pixels of a place. Neighbors share their edge, so that no gap is between them.</summary>
    public ScreenArea FindArea(float left, float top, float width, float height)
    {
        float scale = screen.Scale;
        return ScreenArea.FromSides(
            MathF.Round(origin.X + (left * scale)),
            MathF.Round(origin.Y + (top * scale)),
            MathF.Round(origin.X + ((left + width) * scale)),
            MathF.Round(origin.Y + ((top + height) * scale)));
    }

    private ScreenArea FindArea(CasePart part, float middle, float board)
    {
        return FindArea(middle + part.X, board + part.Y, part.Width, part.Height);
    }

    private void PaintBoard(in CaseLayout layout, int row)
    {
        CaseBoards sizes = look.Boards;
        CaseFrame frame = look.Frame;
        float top = layout.FindBoard(row);
        float right = layout.InnerRight;
        SpriteSheet? board = wood.Boards[row % wood.Boards.Count];
        PaintTiles(board, layout.InnerLeft, top, right - layout.InnerLeft, sizes.Height, look.Colors.Wood);
        PaintBoardEnd(wood.LeftBoardEnd, frame.Side, top);
        PaintBoardEnd(wood.RightBoardEnd, right, top);
        PaintBox(layout.InnerLeft, top, sizes.EndLineWidth, sizes.Height, look.Colors.BoardEndLine);
        PaintBox(right - sizes.EndLineWidth, top, sizes.EndLineWidth, sizes.Height, look.Colors.BoardEndLine);
    }

    private void PaintBoardEnd(SpriteSheet? picture, float left, float boardTop)
    {
        CaseBoards sizes = look.Boards;
        float width = look.Frame.UprightWidth;
        PaintTiles(picture, left, boardTop + sizes.TopDepth, width, sizes.Height - sizes.TopDepth, look.Colors.Wood);
        PaintBox(left, boardTop + sizes.Height, width, sizes.EndShadeHeight, look.Colors.BoardEndShade);
    }

    private void PaintLabel(string name, ScreenArea area)
    {
        CaseShadow shadow = look.Cartridges.LabelShadow;
        float scale = screen.Scale;
        ScreenArea below = area with
        {
            Left = MathF.Round(area.Left + (shadow.X * scale)),
            Top = MathF.Round(area.Top + (shadow.Y * scale)),
        };
        screen.PaintBox(below, shadow.Color, hasRoundCorners: true);
        screen.PaintBox(area, look.Colors.Label, hasRoundCorners: true);
        PaintCentered(name, area, look.Colors.LabelText);
    }

    /// <summary>A cartridge without a picture, with its name on it.</summary>
    private void PaintPlain(string name, ScreenArea area)
    {
        screen.PaintBox(area, look.Colors.PlainCartridge, hasRoundCorners: true);
        PaintCentered(name, area, screen.Style.Colors.Text);
    }

    private void PaintCentered(string text, ScreenArea area, Color color)
    {
        Vector2 size = screen.MeasureText(text);
        screen.PaintText(text, area.Center - (size / 2f), color);
    }

    private void PaintShadeDown(CaseShade shade, float left, float top, float width, float bottom)
    {
        for (int step = 0; step < shade.Length && top + step < bottom; step++)
        {
            PaintBox(left, top + step, width, 1f, FindShade(shade, step));
        }
    }

    private Color FindShade(CaseShade shade, int step)
    {
        float strength = MathF.Pow(1f - (step / (float)shade.Length), look.Shades.Curve);
        return shade.Color with { Alpha = shade.Color.Alpha * strength };
    }

    private void PaintBox(float left, float top, float width, float height, Color color)
    {
        screen.PaintBox(FindArea(left, top, width, height), color);
    }

    /// <summary>Repeats a picture to the right and down until it fills a place. The last copies are cut.</summary>
    private void PaintTiles(SpriteSheet? picture, float left, float top, float width, float height, Color plain)
    {
        if (picture is null)
        {
            PaintBox(left, top, width, height, plain);
            return;
        }

        int tileWidth = picture.Texture.Width;
        int tileHeight = picture.Texture.Height;

        for (float y = 0f; y < height; y += tileHeight)
        {
            for (float x = 0f; x < width; x += tileWidth)
            {
                float shownWidth = Math.Min(tileWidth, width - x);
                float shownHeight = Math.Min(tileHeight, height - y);
                PixelRegion region = new(0, 0, (int)MathF.Ceiling(shownWidth), (int)MathF.Ceiling(shownHeight));
                PaintPicture(picture, FindArea(left + x, top + y, shownWidth, shownHeight), strength: 1f, region);
            }
        }
    }

    private void PaintPicture(SpriteSheet? picture, ScreenArea area, float strength = 1f, PixelRegion? region = null)
    {
        if (picture is null || area.IsEmpty)
        {
            return;
        }

        screen.PaintSprite(new Sprite(picture)
        {
            Region = region,
            Position = new Vector3(area.Center, 0f),
            Size = new Vector2(area.Width, area.Height),
            Tint = Color.White with { Alpha = strength },
        });
    }
}
