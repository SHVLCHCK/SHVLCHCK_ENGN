// 270101_code
// 270101_documentation
using Shvlchck.Grids;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;

/// <summary>What is on a tile, without who stands there.</summary>
internal enum BoardGround : byte
{
    Floor,
    Wall,
    ClosedDoor,
    OpenDoor,
    Block,
}

/// <summary>What can be seen of a tile. The engine compares tiles, which it cannot do with an enum alone.</summary>
internal readonly record struct BoardTile(BoardGround Ground);

/// <summary>What a side may know about somebody. How many blocks the other side has is a secret, so it is null there.</summary>
internal readonly record struct BoardPiece(int? Blocks);

/// <summary>
/// The rules and the whole truth: two sides walk over a board, open doors and take blocks. Only <see cref="Views"/> is for the picture and
/// for the computer.
/// </summary>
internal sealed class HiddenGame : ISightWorld<BoardTile, BoardPiece>
{
    public const int Player = 0;
    public const int Computer = 1;

    private readonly HiddenGameFile file;
    private readonly TileMap map;
    private readonly GridPlace[] places;
    private readonly int[] blocks = new int[2];

    /// <summary>The doors and blocks. Everything else is a wall or floor, as the map says.</summary>
    private readonly Dictionary<GridPlace, BoardGround> things;

    public HiddenGame(TileMap map, HiddenGameFile file)
    {
        (this.map, this.file, StepsLeft) = (map, file, file.StepsPerTurn);
        TileMark[] starts = [map.FindTile("player", HiddenGameFile.FileName), map.FindTile("computer", HiddenGameFile.FileName)];
        places = [.. starts.Select(tile => new GridPlace(tile.Column, tile.Row))];
        things = map.Marks.Where(mark => mark.Name is "door" or "block").ToDictionary(
            mark => new GridPlace(mark.Column, mark.Row), mark => mark.Name == "door" ? BoardGround.ClosedDoor : BoardGround.Block);
        Views = [new(Player, map.Columns, map.Rows), new(Computer, map.Columns, map.Rows)];
        LookAround();
    }

    /// <summary>What each side knows, by its number.</summary>
    public IReadOnlyList<SideView<BoardTile, BoardPiece>> Views { get; }

    public int Side { get; private set; }

    public int StepsLeft { get; private set; }

    public bool IsOver => !things.ContainsValue(BoardGround.Block);

    /// <summary>Says how many blocks a side has. It is a secret until the end.</summary>
    public int CountBlocks(int side)
    {
        return blocks[side];
    }

    /// <summary>Goes one step, or opens the door there, which takes a step too.</summary>
    /// <returns>False when a wall or the other side is there.</returns>
    public bool TryStep(GridDirection direction)
    {
        GridPlace goal = places[Side].Next(direction);

        if (!Views[Side].Contains(goal) || GetGround(goal) == BoardGround.Wall || places[1 - Side] == goal)
        {
            return false;
        }

        if (GetGround(goal) == BoardGround.ClosedDoor)
        {
            things[goal] = BoardGround.OpenDoor;
        }
        else
        {
            places[Side] = goal;
            blocks[Side] += GetGround(goal) == BoardGround.Block && things.Remove(goal) ? 1 : 0;
        }

        if (--StepsLeft == 0)
        {
            EndTurn();
        }

        LookAround();
        return true;
    }

    public void EndTurn()
    {
        (Side, StepsLeft) = (1 - Side, file.StepsPerTurn);
    }

    /// <summary>Both sides look after every step, because somebody can walk past who is gone again at the end of the turn.</summary>
    private void LookAround()
    {
        foreach (SideView<BoardTile, BoardPiece> view in Views)
        {
            _ = view.Look(this);
        }
    }

    private BoardGround GetGround(GridPlace tile)
    {
        return things.GetValueOrDefault(tile, map.GetShape(tile.Column, tile.Row) == TileShape.Empty ? BoardGround.Floor : BoardGround.Wall);
    }

    // The answers that the engine needs. Only a view asks for them, so nobody else can read the truth from a game by mistake.
    int ISightWorld<BoardTile, BoardPiece>.PieceCount => places.Length;

    bool IGridCover.Contains(GridPlace tile)
    {
        return Views[Player].Contains(tile);
    }

    bool IGridCover.Hides(GridPlace tile)
    {
        return GetGround(tile) is BoardGround.Wall or BoardGround.ClosedDoor;
    }

    BoardTile ISightWorld<BoardTile, BoardPiece>.GetTile(GridPlace tile)
    {
        return new BoardTile(GetGround(tile));
    }

    SightPiece ISightWorld<BoardTile, BoardPiece>.GetPiece(int piece)
    {
        return new SightPiece(piece, new GridArea(places[piece], Size: 1), file.TilesOfSight);
    }

    BoardPiece ISightWorld<BoardTile, BoardPiece>.Describe(int piece, int side)
    {
        return new BoardPiece(piece == side ? blocks[piece] : null);
    }
}
