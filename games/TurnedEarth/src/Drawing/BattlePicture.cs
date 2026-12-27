// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.Games.TurnedEarth.Drawing;

/// <summary>
/// Draws the map, the marks on it and everybody in plain colored shapes, as the side knows them that the player leads. What is drawn later
/// covers what was drawn before.
/// </summary>
internal sealed class BattlePicture(LookFile look, HudStates texts, SpriteSheet shapes, Font font)
{
    /// <summary>Draws a battle. The camera must be in use already.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="commander">The battle and what is chosen.</param>
    /// <param name="figures">Where everybody is in the picture.</param>
    /// <param name="pointed">The tile that the player points at, or null.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    /// <param name="mound">The middle of a mound that moves away, in tiles, or null.</param>
    public void Draw(Frame frame, Commander commander, FigurePlaces figures, GridPlace? pointed, float blend, Vector2? mound = null)
    {
        SideView view = commander.View;
        DrawGround(frame, view);
        DrawArrivals(frame, view);
        DrawDanger(frame, commander);
        DrawCloud(frame, commander);
        DrawAnnounced(frame, view);
        DrawMarks(frame, commander);

        foreach (SeenPiece piece in view.Pieces)
        {
            if (piece.State.IsHere)
            {
                DrawFigure(frame, commander, piece, figures.GetPlace(piece.Number, blend));
            }
        }

        DrawWhoeverLeaves(frame, commander, figures, blend);

        foreach (SeenPiece piece in view.Pieces)
        {
            if (piece.State.IsHere)
            {
                DrawState(frame, piece, figures.GetPlace(piece.Number, blend));
            }
        }

        DrawWay(frame, commander);
        DrawFrames(frame, commander, pointed);

        if (mound is Vector2 middle)
        {
            DrawRound(frame, middle, look.Earth.MoundSize, look.Earth.HeapFoot);
            DrawRound(frame, middle, look.Earth.MoundSize * look.Earth.MiddleSize, look.Earth.HeapTop);
        }
    }

    private static Vector2 GetMiddle(GridArea area)
    {
        return new Vector2(area.Place.Column, area.Place.Row) + new Vector2(area.Size / 2f);
    }

    private void DrawGround(Frame frame, SideView view)
    {
        for (int row = 0; row < view.Rows; row++)
        {
            for (int column = 0; column < view.Columns; column++)
            {
                DrawTile(frame, new GridPlace(column, row), view.GetTile(new GridPlace(column, row)));
            }
        }
    }

    private void DrawTile(Frame frame, GridPlace place, SeenTile tile)
    {
        EarthLook earth = look.Earth;
        GridArea area = new(place, 1);
        Vector2 middle = GetMiddle(area);

        if (tile.Ground is not GroundKind ground)
        {
            CoverArea(frame, area, earth.HiddenColor);
            return;
        }

        float share = tile.Sight == TileSight.Seen ? 1f : earth.RememberedShare;
        CoverArea(frame, area, Darken(look.Grounds[ground.Key], share));

        if (tile.Hole != HoleKind.None)
        {
            DrawRound(frame, middle, earth.Size, Darken(earth.HoleEdge, share));
            DrawRound(frame, middle, earth.MiddleSize, Darken(tile.Hole == HoleKind.Open ? earth.HoleBottom : earth.HoleClosed, share));
        }

        if (tile.Earth == Earth.Ditch)
        {
            DrawSquare(frame, middle, new Vector2(earth.Size), Darken(earth.DitchEdge, share));
            DrawSquare(frame, middle, new Vector2(earth.MiddleSize), Darken(earth.DitchBottom, share));
        }
        else if (tile.Earth == Earth.Heap)
        {
            DrawRound(frame, middle, earth.Size, Darken(earth.HeapFoot, share));
            DrawRound(frame, middle, earth.MiddleSize, Darken(earth.HeapTop, share));
        }
    }

    /// <summary>Shows in each hole the letters of whoever comes out of it next.</summary>
    private void DrawArrivals(Frame frame, SideView view)
    {
        foreach (SeenArrival arrival in view.Arrivals)
        {
            string letters = look.Pieces[arrival.Kind.Key].Letters;
            DrawText(frame, letters, GetMiddle(new GridArea(arrival.Hole, 1)), look.Figure.LetterHeight, look.Earth.ArrivalColor);
        }
    }

    private void DrawDanger(Frame frame, Commander commander)
    {
        SideView view = commander.View;

        for (int row = 0; row < view.Rows; row++)
        {
            for (int column = 0; column < view.Columns; column++)
            {
                GridPlace tile = new(column, row);

                if (commander.IsInDanger(tile) && view.GetTile(tile).Sight != TileSight.Hidden)
                {
                    CoverArea(frame, new GridArea(tile, 1), look.Marks.Danger);
                }
            }
        }
    }

    /// <summary>Covers the tiles of the stink cloud, also in the dark. A cloud at the edge can be larger than the map.</summary>
    private void DrawCloud(Frame frame, Commander commander)
    {
        GridArea cloud = commander.View.Cloud.Area;

        for (int index = 0; index < cloud.TileCount; index++)
        {
            GridArea tile = new(cloud.GetTile(index), 1);

            if (commander.Battle.Setup.Map.Contains(tile.Place) && commander.Battle.IsInCloud(tile))
            {
                CoverArea(frame, tile, look.Marks.Cloud);
            }
        }
    }

    /// <summary>Marks what the badger does next, also in the dark. A mound shows where it bursts up.</summary>
    private void DrawAnnounced(Frame frame, SideView view)
    {
        Announcement announced = view.Announced;

        for (int index = 0; index < announced.TileCount; index++)
        {
            CoverArea(frame, new GridArea(announced.GetTile(index), 1), look.Marks.Announced);
        }

        if (announced.Deed == AnnouncedDeed.Burst)
        {
            EarthLook earth = look.Earth;
            Vector2 middle = GetMiddle(announced.From);
            DrawRound(frame, middle, announced.From.Size * earth.MiddleSize, earth.HeapFoot);
            DrawRound(frame, middle, announced.From.Size * earth.MiddleSize * earth.MiddleSize, earth.HeapTop);
        }
    }

    private void DrawMarks(Frame frame, Commander commander)
    {
        if (commander.IsUsingSpecial)
        {
            DrawMarksOfSpecial(frame, commander);
        }
        else if (commander.View.FindPiece(commander.Chosen) is SeenPiece chosen)
        {
            // Two places of somebody large share tiles, and a tile that is marked twice would be brighter.
            IEnumerable<GridPlace> tiles = commander.Places
                .Select(place => new GridArea(place, chosen.Kind.Size))
                .SelectMany(area => Enumerable.Range(0, area.TileCount).Select(area.GetTile))
                .Distinct();

            foreach (GridPlace tile in tiles)
            {
                CoverArea(frame, new GridArea(tile, 1), look.Marks.Reach);
            }

            foreach (int target in commander.Targets)
            {
                CoverArea(frame, commander.View.FindPiece(target)!.Value.Area, look.Marks.Target);
            }
        }

        if (commander.Offer is { Kind: OfferKind.Strike, Blow.PushedTo: GridPlace pushedTo, Target: int pushed })
        {
            CoverArea(frame, new GridArea(pushedTo, commander.View.FindPiece(pushed)!.Value.Kind.Size), look.Marks.Push);
        }
    }

    private void DrawMarksOfSpecial(Frame frame, Commander commander)
    {
        foreach (GridPlace tile in commander.SpecialTiles)
        {
            CoverArea(frame, commander.View.FindPieceAt(tile)?.Area ?? new GridArea(tile, 1), look.Marks.Special);
        }

        if (commander.TileToDigUp is GridPlace dug)
        {
            CoverArea(frame, new GridArea(dug, 1), look.Marks.DigUp);
        }
    }

    private void DrawWay(Frame frame, Commander commander)
    {
        if (commander.View.FindPiece(commander.Offer.Piece) is not SeenPiece piece)
        {
            return;
        }

        foreach (GridPlace place in commander.Way.Skip(1))
        {
            DrawRound(frame, GetMiddle(new GridArea(place, piece.Kind.Size)), look.Marks.WayDotSize, look.Marks.Way);
        }

        if (commander.Offer.Blow.StrikerGoesTo is GridPlace end)
        {
            DrawCharge(frame, new GridArea(commander.Offer.Place, piece.Kind.Size), new GridArea(end, piece.Kind.Size));
        }
    }

    /// <summary>Marks each place that a charge runs through.</summary>
    private void DrawCharge(Frame frame, GridArea from, GridArea to)
    {
        int steps = from.Place.GetStepsTo(to.Place);

        for (int step = 1; step <= steps; step++)
        {
            Vector2 middle = Vector2.Lerp(GetMiddle(from), GetMiddle(to), step / (float)steps);
            DrawRound(frame, middle, look.Marks.WayDotSize, look.Marks.Push);
        }
    }

    /// <summary>Draws everybody who ends their way in the dark, as long as they are still on the part of it that is seen.</summary>
    private void DrawWhoeverLeaves(Frame frame, Commander commander, FigurePlaces figures, float blend)
    {
        for (int number = 0; number < commander.Battle.PieceCount; number++)
        {
            if (figures.FindOnTheWay(number) is SeenPiece piece && commander.View.FindPiece(number) is null)
            {
                DrawFigure(frame, commander, piece, figures.GetPlace(number, blend));
            }
        }
    }

    private void DrawFrames(Frame frame, Commander commander, GridPlace? pointed)
    {
        SideView view = commander.View;

        if (view.FindPiece(commander.Chosen) is SeenPiece chosen)
        {
            DrawFrame(frame, chosen.Area, look.Marks.Chosen);
        }

        Offer offer = commander.Offer;

        if (offer.Kind == OfferKind.Go)
        {
            DrawFrame(frame, new GridArea(offer.Place, view.FindPiece(offer.Piece)!.Value.Kind.Size), look.Marks.Pointer);
        }
        else if (view.FindPiece(offer.Target) is SeenPiece target)
        {
            DrawFrame(frame, target.Area, look.Marks.Pointer);
        }
        else if (pointed is GridPlace tile)
        {
            DrawFrame(frame, view.FindPieceAt(tile)?.Area ?? new GridArea(tile, 1), look.Marks.Pointer);
        }
    }

    private void DrawFigure(Frame frame, Commander commander, SeenPiece piece, Vector2 corner)
    {
        FigureLook figure = look.Figure;
        PieceKind kind = piece.Kind;
        Vector2 middle = corner + new Vector2(kind.Size / 2f);
        float share = piece.State.IsFinished ? figure.FinishedShare : 1f;
        DrawRound(frame, middle, kind.Size * figure.FrameSize, Darken(figure.GetFrameColor(piece.Side), share));
        DrawRound(frame, middle, kind.Size * figure.ShapeSize, Darken(look.Pieces[kind.Key].Color, share));
        DrawText(frame, look.Pieces[kind.Key].Letters, middle, figure.LetterHeight * kind.Size, figure.LetterColor);

        int threatened = commander.Offer.Kind == OfferKind.Strike && commander.Offer.Target == piece.Number ? commander.Offer.Blow.Hearts : 0;
        DrawHearts(frame, corner, kind, piece.State.Hearts, threatened);
    }

    /// <summary>Writes a word over somebody who is dazed, held or slowed.</summary>
    private void DrawState(Frame frame, SeenPiece piece, Vector2 corner)
    {
        if (StateText.FindShortState(piece.State, texts) is not string state)
        {
            return;
        }

        FigureLook figure = look.Figure;
        Vector2 middle = corner + new Vector2(piece.Kind.Size / 2f, piece.Kind.Size - (figure.StateHeight / 2f));
        float width = new Text(font, state) { LineHeight = figure.StateHeight }.Measure().X;
        DrawSquare(frame, middle, new Vector2(width + (figure.StateHeight / 2f), figure.StateHeight), figure.StateBackColor);
        DrawText(frame, state, middle, figure.StateHeight, figure.StateColor);
    }

    private void DrawText(Frame frame, string content, Vector2 middle, float height, Color color)
    {
        frame.Draw(new Text(font, content)
        {
            LineHeight = height,
            Position = new Vector3(middle.X, middle.Y + (height / 2f), 0f),
            Alignment = TextAlignment.Center,
            Color = color,
        });
    }

    private void DrawHearts(Frame frame, Vector2 corner, PieceKind kind, int left, int threatened)
    {
        FigureLook figure = look.Figure;

        // Many hearts move together, so that they never stand on the next tile.
        float distance = MathF.Min(figure.HeartSize * 1.3f, (kind.Size - figure.HeartSize) / kind.Hearts);
        float firstX = corner.X + (kind.Size / 2f) - (distance * (kind.Hearts - 1) / 2f);

        for (int heart = 0; heart < kind.Hearts; heart++)
        {
            Color color = heart >= left ? figure.LostHeartColor
                : heart >= left - threatened ? figure.ThreatenedHeartColor
                : figure.HeartColor;
            Vector2 place = new(firstX + (heart * distance), corner.Y + (figure.HeartSize * 0.9f));
            DrawSquare(frame, place, new Vector2(figure.HeartSize), color);
        }
    }

    private static Color Darken(Color color, float share)
    {
        return new Color(color.Red * share, color.Green * share, color.Blue * share, color.Alpha);
    }

    private void CoverArea(Frame frame, GridArea area, Color color)
    {
        DrawSquare(frame, GetMiddle(area), new Vector2(area.Size - look.LineBetweenTiles), color);
    }

    private void DrawFrame(Frame frame, GridArea area, Color color)
    {
        Vector2 middle = GetMiddle(area);
        float thickness = look.Marks.FrameThickness;
        float outward = (area.Size - thickness) / 2f;
        DrawSquare(frame, middle + new Vector2(0f, outward), new Vector2(area.Size, thickness), color);
        DrawSquare(frame, middle - new Vector2(0f, outward), new Vector2(area.Size, thickness), color);
        DrawSquare(frame, middle + new Vector2(outward, 0f), new Vector2(thickness, area.Size - (2f * thickness)), color);
        DrawSquare(frame, middle - new Vector2(outward, 0f), new Vector2(thickness, area.Size - (2f * thickness)), color);
    }

    private void DrawRound(Frame frame, Vector2 middle, float size, Color color)
    {
        frame.Draw(new Sprite(shapes)
        {
            Region = look.RoundPart.Pixels,
            Position = new Vector3(middle, 0f),
            Size = new Vector2(size),
            Tint = color,
        });
    }

    private void DrawSquare(Frame frame, Vector2 middle, Vector2 size, Color color)
    {
        frame.Draw(new Sprite(shapes)
        {
            Region = look.SquarePart.Pixels,
            Position = new Vector3(middle, 0f),
            Size = size,
            Tint = color,
        });
    }
}
