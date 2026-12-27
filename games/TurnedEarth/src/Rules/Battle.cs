// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Grid;

namespace Shvlchck.Games.TurnedEarth.Rules;

/// <summary>
/// One situation of a battle: who stands where, how many hearts they have, and whose turn it is. It only answers questions.
/// <see cref="BattleRules"/> changes it, with commands.
/// </summary>
/// <remarks>
/// <see cref="CopyFrom"/> takes over another situation without making garbage, so that somebody can try thousands of commands. When
/// something new can change during a battle, it belongs in here, in <see cref="CopyFrom"/> and in <see cref="IsSameAs"/>.
/// </remarks>
internal sealed class Battle
{
    /// <summary>The number of nobody.</summary>
    public const int Nobody = -1;

    private readonly PieceState[] pieces;

    /// <summary>Who stands on each tile. It follows from the pieces, and is here because the rules ask for it all the time.</summary>
    private readonly short[] standing;

    /// <summary>Begins a battle.</summary>
    /// <exception cref="ArgumentException">Thrown when the battle is impossible. The message lists the reasons.</exception>
    public Battle(BattleSetup setup)
    {
        IReadOnlyList<string> mistakes = setup.FindMistakes();

        if (mistakes.Count > 0)
        {
            throw new ArgumentException(string.Join(' ', mistakes), nameof(setup));
        }

        Setup = setup;
        pieces = [.. setup.Pieces.Select(piece => new PieceState(piece.Start, piece.Start, piece.Kind.Hearts, false, false))];
        standing = new short[setup.Map.Columns * setup.Map.Rows];
        Array.Fill(standing, (short)Nobody);

        for (int piece = 0; piece < pieces.Length; piece++)
        {
            Occupy(piece, piece);
        }
    }

    public BattleSetup Setup { get; }

    /// <summary>Whose turn it is.</summary>
    public Side Turn { get; private set; } = Side.Villagers;

    /// <summary>Counts from 1. Both sides together have one turn in each round.</summary>
    public int Round { get; private set; } = 1;

    public int PieceCount => pieces.Length;

    /// <summary>Who has won, or null while both sides have somebody left.</summary>
    public Side? Winner =>
        !HasAnybody(Side.Raiders) ? Side.Villagers
        : !HasAnybody(Side.Villagers) ? Side.Raiders
        : null;

    /// <summary>Gives what changes about somebody.</summary>
    public PieceState GetPiece(int piece)
    {
        return pieces[piece];
    }

    public PieceKind GetKind(int piece)
    {
        return Setup.Pieces[piece].Kind;
    }

    public Side GetSide(int piece)
    {
        return Setup.Pieces[piece].Side;
    }

    /// <summary>Gives the tiles that somebody stands on.</summary>
    public GridArea GetArea(int piece)
    {
        return new GridArea(pieces[piece].Place, GetKind(piece).Size);
    }

    /// <summary>Says who stands on a tile.</summary>
    /// <returns>The number of the piece, or <see cref="Nobody"/>. That is also the answer for a tile outside the map.</returns>
    public int FindPieceAt(GridPlace tile)
    {
        return Setup.Map.Contains(tile) ? standing[Setup.Map.GetIndex(tile)] : Nobody;
    }

    /// <summary>Makes a second situation that is the same now, and that can change without changing this one.</summary>
    public Battle Copy()
    {
        Battle copy = new(Setup);
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>Becomes the same as another situation of the same battle. It makes no garbage.</summary>
    public void CopyFrom(Battle other)
    {
        if (!ReferenceEquals(Setup, other.Setup))
        {
            throw new ArgumentException("Only situations of the same battle can be copied into each other.", nameof(other));
        }

        other.pieces.AsSpan().CopyTo(pieces);
        other.standing.AsSpan().CopyTo(standing);
        Turn = other.Turn;
        Round = other.Round;
    }

    /// <summary>Says whether two situations are the same in everything that can change.</summary>
    public bool IsSameAs(Battle other)
    {
        return ReferenceEquals(Setup, other.Setup)
            && Turn == other.Turn
            && Round == other.Round
            && pieces.AsSpan().SequenceEqual(other.pieces)
            && standing.AsSpan().SequenceEqual(other.standing);
    }

    /// <summary>
    /// Makes the situation with other numbers, such as after a data file was changed. Whoever has lost hearts has lost as many of the
    /// new ones, but nobody goes out this way.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when <see cref="BattleSetup.CanTakeOver"/> is false.</exception>
    public Battle ContinueWith(BattleSetup newSetup)
    {
        if (!newSetup.CanTakeOver(Setup))
        {
            throw new ArgumentException("Other people or another map need a new battle.", nameof(newSetup));
        }

        Battle next = new(newSetup) { Turn = Turn, Round = Round };
        standing.AsSpan().CopyTo(next.standing);

        for (int piece = 0; piece < pieces.Length; piece++)
        {
            int lostHearts = GetKind(piece).Hearts - pieces[piece].Hearts;
            int hearts = pieces[piece].IsOut ? 0 : Math.Max(next.GetKind(piece).Hearts - lostHearts, 1);
            next.pieces[piece] = pieces[piece] with { Hearts = hearts };
        }

        return next;
    }

    /// <summary>Only for <see cref="BattleRules"/>: puts somebody somewhere, and remembers that they went there.</summary>
    internal void Go(int piece, GridPlace place)
    {
        GridPlace placeBefore = pieces[piece].Place;
        MoveTo(piece, place);
        pieces[piece] = pieces[piece] with { PlaceBefore = placeBefore, HasGone = true };
    }

    /// <summary>Only for <see cref="BattleRules"/>: puts somebody back to where they were before they went.</summary>
    internal void TakeBack(int piece)
    {
        MoveTo(piece, pieces[piece].PlaceBefore);
        pieces[piece] = pieces[piece] with { HasGone = false };
    }

    /// <summary>Only for <see cref="BattleRules"/>: puts somebody somewhere who did not go there.</summary>
    internal void MoveTo(int piece, GridPlace place)
    {
        Occupy(piece, Nobody);
        pieces[piece] = pieces[piece] with { Place = place, PlaceBefore = place };
        Occupy(piece, piece);
    }

    /// <summary>Only for <see cref="BattleRules"/>: takes hearts away. Whoever has none left is out and off the map.</summary>
    internal void TakeHearts(int piece, int hearts)
    {
        pieces[piece] = pieces[piece] with { Hearts = Math.Max(pieces[piece].Hearts - hearts, 0) };

        if (pieces[piece].IsOut)
        {
            Occupy(piece, Nobody);
        }
    }

    /// <summary>Only for <see cref="BattleRules"/>: lets somebody do nothing more in this turn.</summary>
    internal void Finish(int piece)
    {
        pieces[piece] = pieces[piece] with { IsFinished = true };
    }

    /// <summary>Only for <see cref="BattleRules"/>: lets the other side begin its turn.</summary>
    internal void PassTurn()
    {
        Turn = Turn.GetOther();
        Round += Turn == Side.Villagers ? 1 : 0;

        for (int piece = 0; piece < pieces.Length; piece++)
        {
            pieces[piece] = pieces[piece] with { PlaceBefore = pieces[piece].Place, HasGone = false, IsFinished = false };
        }
    }

    private void Occupy(int piece, int number)
    {
        GridArea area = GetArea(piece);

        for (int index = 0; index < area.TileCount; index++)
        {
            standing[Setup.Map.GetIndex(area.GetTile(index))] = (short)number;
        }
    }

    private bool HasAnybody(Side side)
    {
        for (int piece = 0; piece < pieces.Length; piece++)
        {
            if (!pieces[piece].IsOut && GetSide(piece) == side)
            {
                return true;
            }
        }

        return false;
    }
}
