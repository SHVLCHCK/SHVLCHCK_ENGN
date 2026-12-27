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
/// <remarks>
/// Whoever comes out of the dark appears at the first place of their way that the watching side sees, and whoever goes into it is
/// gone at the last one. In between, nothing says where they are.
/// </remarks>
internal sealed class FigurePlaces
{
    private readonly Figure[] figures;

    public FigurePlaces(Battle battle)
    {
        figures = [.. Enumerable.Range(0, battle.PieceCount).Select(piece => new Figure(GetCorner(battle.GetPiece(piece).Place)))];
    }

    /// <summary>True while somebody is still on their way.</summary>
    public bool IsAnybodyGoing => figures.Any(figure => figure.IsGoing);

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

    /// <summary>
    /// Gives somebody as the watching side sees them on their way, or null when they are not on a way. It also counts for whoever ends
    /// their way in the dark and is not in the <see cref="SideView"/> any more.
    /// </summary>
    public SeenPiece? FindOnTheWay(int piece)
    {
        return figures[piece].IsGoing ? figures[piece].OnTheWay : null;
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
                FollowWay(done);
                break;

            case CommandKind.Strike:
                if (done.Way.Count > 0)
                {
                    FollowWay(done);
                }
                else if (done.Blow?.StrikerGoesTo is GridPlace strikerGoesTo)
                {
                    figures[done.Command.Piece].AddStop(GetCorner(strikerGoesTo));
                }

                if (done.Blow?.PushedTo is GridPlace pushedTo)
                {
                    figures[done.Command.Target].AddStop(GetCorner(pushedTo));
                }

                break;

            case CommandKind.CarryOut:
                FollowBadger(done);
                break;

            case CommandKind.TakeBack:
                figures[done.Command.Piece].JumpTo(GetCorner(battle.GetPiece(done.Command.Piece).Place));
                break;
        }
    }

    private void FollowBadger(DoneCommand done)
    {
        if (done.Way.Count > 0)
        {
            FollowWay(done);
        }
        else if (done.Deed is BadgerDeed deed)
        {
            // Nobody sees it below the ground.
            figures[done.Command.Piece].JumpTo(GetCorner(deed.EndsAt.Place));
        }

        foreach (DoneHit hit in done.Hits)
        {
            if (hit.Hit.PushedTo is not GridPlace pushedTo)
            {
                continue;
            }

            if (hit.Who is null)
            {
                figures[hit.Hit.Piece].JumpTo(GetCorner(pushedTo));
            }
            else
            {
                figures[hit.Hit.Piece].AddStop(GetCorner(pushedTo));
            }
        }
    }

    private void FollowWay(DoneCommand done)
    {
        Figure figure = figures[done.Command.Piece];
        figure.OnTheWay = done.Actor;

        for (int index = 1; index < done.Way.Count; index++)
        {
            // Nobody sees a step out of the dark or in it, so they are simply at the next place. A step into the dark still takes its
            // time, or else somebody who is seen on only one tile would never be in the picture.
            StopKind kind = done.IsHidden(index - 1) ? StopKind.Jump
                : done.IsHidden(index) ? StopKind.Leave
                : StopKind.Walk;
            figure.AddStop(GetCorner(done.Way[index]), kind);
        }
    }

    /// <summary>How somebody gets to the next place of their way.</summary>
    private enum StopKind
    {
        Walk,

        /// <summary>They are there at once.</summary>
        Jump,

        /// <summary>They stay for as long as a step takes, and are there then.</summary>
        Leave,
    }

    private sealed class Figure(Vector2 place)
    {
        private readonly Queue<(Vector2 Place, StopKind Kind)> way = [];

        /// <summary>How much of a step has passed already for whoever leaves into the dark.</summary>
        private float leftBehind;

        public Vector2 Current { get; private set; } = place;

        public Vector2 Previous { get; set; } = place;

        /// <summary>Who it is, as the watching side sees them while they are on their way.</summary>
        public SeenPiece? OnTheWay { get; set; }

        public bool IsGoing => way.Count > 0;

        /// <summary>Lets it go to a place after everything that it has to do before.</summary>
        public void AddStop(Vector2 stop, StopKind kind = StopKind.Walk)
        {
            way.Enqueue((stop, kind));
        }

        public void JumpTo(Vector2 newPlace)
        {
            way.Clear();
            leftBehind = 0f;
            Current = newPlace;
            Previous = newPlace;
        }

        public void Go(float distance)
        {
            while (way.TryPeek(out (Vector2 Place, StopKind Kind) next))
            {
                float needed = next.Kind switch
                {
                    StopKind.Jump => 0f,
                    StopKind.Leave => 1f - leftBehind,
                    _ => Vector2.Distance(Current, next.Place),
                };

                if (needed > distance)
                {
                    GoPartOfAStep(next.Place, next.Kind, distance / needed, distance);
                    return;
                }

                way.Dequeue();
                leftBehind = 0f;
                Current = next.Place;
                distance -= needed;

                if (next.Kind != StopKind.Walk)
                {
                    // Nothing may slide over the picture from one place to the other.
                    Previous = next.Place;
                }
            }
        }

        private void GoPartOfAStep(Vector2 stop, StopKind kind, float share, float distance)
        {
            if (kind == StopKind.Leave)
            {
                leftBehind += distance;
            }
            else
            {
                Current += (stop - Current) * share;
            }
        }
    }
}
