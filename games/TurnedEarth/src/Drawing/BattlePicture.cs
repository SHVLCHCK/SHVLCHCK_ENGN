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

/// <summary>Draws the map, the marks on it and everybody in plain colored shapes. What is drawn later covers what was drawn before.</summary>
internal sealed class BattlePicture(LookFile look, SpriteSheet shapes, Font font)
{
    /// <summary>Draws a battle. The camera must be in use already.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="commander">The battle and what is chosen.</param>
    /// <param name="figures">Where everybody is in the picture.</param>
    /// <param name="pointed">The tile that the player points at, or null.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    public void Draw(Frame frame, Commander commander, FigurePlaces figures, GridPlace? pointed, float blend)
    {
        DrawGround(frame, commander.Battle.Setup.Map);
        DrawMarks(frame, commander);

        for (int piece = 0; piece < commander.Battle.PieceCount; piece++)
        {
            if (!commander.Battle.GetPiece(piece).IsOut)
            {
                DrawFigure(frame, commander, piece, figures.GetPlace(piece, blend));
            }
        }

        DrawWay(frame, commander);
        DrawFrames(frame, commander, pointed);
    }

    private static Vector2 GetMiddle(GridArea area)
    {
        return new Vector2(area.Place.Column, area.Place.Row) + new Vector2(area.Size / 2f);
    }

    private void DrawGround(Frame frame, BattleMap map)
    {
        for (int row = 0; row < map.Rows; row++)
        {
            for (int column = 0; column < map.Columns; column++)
            {
                GridPlace tile = new(column, row);
                CoverArea(frame, new GridArea(tile, 1), look.Grounds[map.GetGround(tile).Key]);
            }
        }
    }

    private void DrawMarks(Frame frame, Commander commander)
    {
        Battle battle = commander.Battle;

        if (commander.Chosen != Battle.Nobody)
        {
            // Two places of somebody large share tiles, and a tile that is marked twice would be brighter.
            int size = battle.GetKind(commander.Chosen).Size;
            IEnumerable<GridPlace> tiles = commander.Places
                .Select(place => new GridArea(place, size))
                .SelectMany(area => Enumerable.Range(0, area.TileCount).Select(area.GetTile))
                .Distinct();

            foreach (GridPlace tile in tiles)
            {
                CoverArea(frame, new GridArea(tile, 1), look.Marks.Reach);
            }

            foreach (int target in commander.Targets)
            {
                CoverArea(frame, battle.GetArea(target), look.Marks.Target);
            }
        }

        if (commander.Offer is { Kind: OfferKind.Strike, Blow.PushedTo: GridPlace pushedTo, Target: int pushed })
        {
            CoverArea(frame, new GridArea(pushedTo, battle.GetKind(pushed).Size), look.Marks.Push);
        }
    }

    private void DrawWay(Frame frame, Commander commander)
    {
        foreach (GridPlace place in commander.Way.Skip(1))
        {
            Vector2 middle = GetMiddle(new GridArea(place, commander.Battle.GetKind(commander.Offer.Piece).Size));
            DrawRound(frame, middle, look.Marks.WayDotSize, look.Marks.Way);
        }
    }

    private void DrawFrames(Frame frame, Commander commander, GridPlace? pointed)
    {
        Battle battle = commander.Battle;

        if (commander.Chosen != Battle.Nobody)
        {
            DrawFrame(frame, battle.GetArea(commander.Chosen), look.Marks.Chosen);
        }

        Offer offer = commander.Offer;

        if (offer.Kind == OfferKind.Strike)
        {
            DrawFrame(frame, battle.GetArea(offer.Target), look.Marks.Pointer);
        }
        else if (offer.Kind == OfferKind.Go)
        {
            DrawFrame(frame, new GridArea(offer.Place, battle.GetKind(offer.Piece).Size), look.Marks.Pointer);
        }
        else if (pointed is GridPlace tile)
        {
            int there = battle.FindPieceAt(tile);
            DrawFrame(frame, there != Battle.Nobody ? battle.GetArea(there) : new GridArea(tile, 1), look.Marks.Pointer);
        }
    }

    private void DrawFigure(Frame frame, Commander commander, int piece, Vector2 corner)
    {
        Battle battle = commander.Battle;
        FigureLook figure = look.Figure;
        PieceKind kind = battle.GetKind(piece);
        Vector2 middle = corner + new Vector2(kind.Size / 2f);
        float share = battle.GetPiece(piece).IsFinished ? figure.FinishedShare : 1f;
        DrawRound(frame, middle, kind.Size * figure.FrameSize, Darken(figure.GetFrameColor(battle.GetSide(piece)), share));
        DrawRound(frame, middle, kind.Size * figure.ShapeSize, Darken(look.Pieces[kind.Key], share));

        frame.Draw(new Text(font, battle.Setup.Pieces[piece].Name[..1])
        {
            LineHeight = figure.LetterHeight * kind.Size,
            Position = new Vector3(middle.X, middle.Y + (figure.LetterHeight * kind.Size / 2f), 0f),
            Alignment = TextAlignment.Center,
            Color = figure.LetterColor,
        });

        int threatened = commander.Offer.Kind == OfferKind.Strike && commander.Offer.Target == piece ? commander.Offer.Blow.Hearts : 0;
        DrawHearts(frame, corner, kind, battle.GetPiece(piece).Hearts, threatened);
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
