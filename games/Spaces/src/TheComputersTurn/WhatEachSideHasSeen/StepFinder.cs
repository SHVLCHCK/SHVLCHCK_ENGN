// 270101_code
// 270101_documentation
using Shvlchck.Grids;

namespace Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;

/// <summary>
/// Finds the next step of somebody who knows only the view of their side. It never gets the game itself, so it cannot cheat.
/// </summary>
internal sealed class StepFinder(SideView<BoardTile, BoardPiece> view)
{
    /// <summary>The computer goes to the nearest block that it knows, or else to the nearest place that it has never seen.</summary>
    public GridDirection? Choose()
    {
        return Find(tile => view.GetTile(tile).Tile.Ground == BoardGround.Block) ?? Find(tile => view.GetTile(tile).Sight == TileKnowledge.Hidden);
    }

    /// <summary>Finds the first step to the nearest tile that somebody wants, or null when no known way leads to one.</summary>
    public GridDirection? Find(Predicate<GridPlace> isWanted)
    {
        GridWays ways = new(view.Columns, view.Rows);
        ways.Find(new KnownGround(view), view.FindPiece(view.Side)!.Value.Area, int.MaxValue);
        return ways.FindFirstStep(isWanted);
    }

    /// <summary>The ground as the side knows it. Where it has never been, it hopes to get through.</summary>
    private readonly struct KnownGround(SideView<BoardTile, BoardPiece> view) : IGridGround
    {
        public int GetSteps(GridPlace tile)
        {
            bool isClosed = view.GetTile(tile).Tile.Ground == BoardGround.Wall || view.FindPieceAt(tile) is not null;
            return isClosed ? GridWays.Closed : view.GetTile(tile).Tile.Ground == BoardGround.ClosedDoor ? 2 : 1;
        }

        public bool EndsWay(GridPlace tile)
        {
            return false;
        }
    }
}
