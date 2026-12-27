// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Drawing;

/// <summary>
/// Where everybody is in the picture. In the rules somebody is at the end of a way at once, and here they go along it. The next
/// command never waits for it: whoever is still on the way is then at its end.
/// </summary>
internal sealed class FigurePlaces
{
    private readonly Figure[] figures;

    public FigurePlaces(Battle battle)
    {
        figures = [.. Enumerable.Range(0, battle.PieceCount).Select(piece => new Figure(GetCorner(battle.GetPiece(piece).Place)))];
    }

    /// <summary>Plays one step.</summary>
    /// <param name="battle">The situation after the commands.</param>
    /// <param name="done">The commands of this step.</param>
    /// <param name="distance">How far somebody goes in this step, in tiles.</param>
    public void Step(Battle battle, IReadOnlyList<DoneCommand> done, float distance)
    {
        foreach (Figure figure in figures)
        {
            figure.Previous = figure.Current;
        }

        if (done.Count > 0)
        {
            FinishAll();

            foreach (DoneCommand command in done)
            {
                Follow(battle, command);
            }
        }

        foreach (Figure figure in figures)
        {
            figure.Go(distance);
        }
    }

    /// <summary>Gives the lower left corner of the tiles that somebody covers in the picture.</summary>
    public Vector2 GetPlace(int piece, float blend)
    {
        return Vector2.Lerp(figures[piece].Previous, figures[piece].Current, blend);
    }

    private static Vector2 GetCorner(GridPlace place)
    {
        return new Vector2(place.Column, place.Row);
    }

    private void FinishAll()
    {
        foreach (Figure figure in figures)
        {
            figure.Go(float.PositiveInfinity);
        }
    }

    private void Follow(Battle battle, DoneCommand done)
    {
        switch (done.Command.Kind)
        {
            case CommandKind.Go:
                foreach (GridPlace place in done.Way.Skip(1))
                {
                    figures[done.Command.Piece].Way.Enqueue(GetCorner(place));
                }

                break;

            case CommandKind.Strike:
                if (done.Blow?.StrikerGoesTo is GridPlace strikerGoesTo)
                {
                    figures[done.Command.Piece].Way.Enqueue(GetCorner(strikerGoesTo));
                }

                if (done.Blow?.PushedTo is GridPlace pushedTo)
                {
                    figures[done.Command.Target].Way.Enqueue(GetCorner(pushedTo));
                }

                break;

            case CommandKind.TakeBack:
                figures[done.Command.Piece].JumpTo(GetCorner(battle.GetPiece(done.Command.Piece).Place));
                break;
        }
    }

    private sealed class Figure(Vector2 place)
    {
        public Queue<Vector2> Way { get; } = [];

        public Vector2 Current { get; private set; } = place;

        public Vector2 Previous { get; set; } = place;

        public void JumpTo(Vector2 newPlace)
        {
            Way.Clear();
            Current = newPlace;
            Previous = newPlace;
        }

        public void Go(float distance)
        {
            while (Way.TryPeek(out Vector2 next))
            {
                float needed = Vector2.Distance(Current, next);

                if (needed > distance)
                {
                    Current += (next - Current) / needed * distance;
                    return;
                }

                Current = Way.Dequeue();
                distance -= needed;
            }
        }
    }
}
