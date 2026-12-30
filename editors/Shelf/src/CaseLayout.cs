// 261230_code
// 261230_documentation
namespace Shvlchck.Editors.Shelf;

/// <summary>Where the boards and cartridges are for a size of the window. Everything is in units from the top left of the page.</summary>
internal readonly record struct CaseLayout
{
    private readonly CaseFile look;

    /// <param name="look">The sizes of the case.</param>
    /// <param name="width">The width of the page.</param>
    /// <param name="height">The height of the window, which the case fills at least.</param>
    /// <param name="cartridges">How many cartridges there are.</param>
    public CaseLayout(CaseFile look, float width, float height, int cartridges)
    {
        this.look = look;
        Width = width;
        float roomForMore = InnerRight - look.Cartridges.RoomRight - look.Cartridges.First;
        Columns = Math.Max(1, (int)MathF.Floor(roomForMore / look.Cartridges.Distance) + 1);
        Rows = Math.Max(1, (cartridges + Columns - 1) / Columns);
        float belowBoardTop = look.Boards.Height + look.Boards.SpaceBelow;
        float roomForBoards = height - look.Frame.Bottom - belowBoardTop - look.Boards.First;
        int fitting = (int)MathF.Floor(roomForBoards / look.Boards.Distance) + 1;

        // One board more than the rows, so that the messages below the last cartridges have a place.
        Boards = Math.Max(Math.Max(look.Boards.Least, Rows + 1), fitting);
        Bottom = Math.Max(height - look.Frame.Bottom, FindBoard(Boards - 1) + belowBoardTop);
    }

    public float Width { get; }

    /// <summary>How many cartridges stand on one board.</summary>
    public int Columns { get; }

    /// <summary>How many boards have cartridges.</summary>
    public int Rows { get; }

    public int Boards { get; }

    /// <summary>Where the back wall ends.</summary>
    public float Bottom { get; }

    /// <summary>The left side of the back wall, beside the post.</summary>
    public float InnerLeft => look.Frame.Side + look.Frame.UprightWidth;

    /// <summary>The right side of the back wall.</summary>
    public float InnerRight => Width - InnerLeft;

    /// <summary>The top of a board.</summary>
    public float FindBoard(int row)
    {
        return look.Boards.First + (row * look.Boards.Distance);
    }

    /// <summary>The middle of a cartridge.</summary>
    public float FindMiddle(int cartridge)
    {
        return look.Cartridges.First + (cartridge % Columns * look.Cartridges.Distance);
    }

    /// <summary>The top of the board that a cartridge stands on.</summary>
    public float FindBoardOf(int cartridge)
    {
        return FindBoard(cartridge / Columns);
    }
}
