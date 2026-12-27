// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Drawing;

/// <summary>Says in words what is special about somebody or about a tile, as far as a side knows.</summary>
internal static class StateText
{
    /// <summary>Lists what is wrong with somebody, one line for each.</summary>
    public static IEnumerable<string> ListStates(PieceState state, HudStates texts)
    {
        if (state.IsDazed)
        {
            yield return texts.Dazed;
        }

        if (state.IsHeld)
        {
            yield return texts.Held;
        }

        if (state.StepsTaken > 0)
        {
            yield return OfferText.Fill(texts.Slowed, ("steps", state.StepsTaken));
        }

        if (state.CameUnseen)
        {
            yield return texts.CameUnseen;
        }
    }

    /// <summary>Gives the one word that stands over somebody, or null. When there are several, it is the worst one.</summary>
    public static string? FindShortState(PieceState state, HudStates texts)
    {
        return state.IsDazed ? texts.DazedShort
            : state.IsHeld ? texts.HeldShort
            : state.CameUnseen ? texts.CameUnseenShort
            : state.StepsTaken > 0 ? texts.SlowedShort
            : null;
    }

    /// <summary>Describes the special of somebody, and whether it can be used now.</summary>
    public static string DescribeSpecial(SeenPiece piece, int round, HudStates texts)
    {
        return piece.Kind.Special is not Special special ? texts.NoSpecial
            : special.Kind == SpecialKind.Feed ? OfferText.Fill(texts.SpecialWithUses, ("special", special.Name), ("uses", piece.State.UsesLeft))
            : piece.State.ReadyInRound > round
                ? OfferText.Fill(texts.SpecialLater, ("special", special.Name), ("round", piece.State.ReadyInRound))
            : special.Name;
    }

    /// <summary>Lists everything about a tile but its ground, one line for each.</summary>
    public static IEnumerable<string> ListAboutTile(Commander commander, GridPlace place, HudStates texts)
    {
        SideView view = commander.View;
        SeenTile tile = view.GetTile(place);

        if (tile.Earth == Earth.Ditch)
        {
            yield return texts.InDitch;
        }

        if (tile.Earth == Earth.Heap)
        {
            yield return OfferText.Fill(texts.OnHeap, ("steps", Math.Max(view.Numbers.HeapSteps, tile.Ground?.Steps ?? 0)));
        }

        if (tile.Hole != HoleKind.None)
        {
            yield return tile.Hole == HoleKind.Open ? texts.OpenHole : texts.ClosedHole;
        }

        if (view.FindArrivalAt(place) is SeenArrival arrival)
        {
            yield return OfferText.Fill(texts.ComesNext, ("name", arrival.Name));
        }

        if (tile.Sight == TileSight.Remembered)
        {
            yield return texts.Remembered;
        }

        if (tile.Sight != TileSight.Hidden && commander.IsInDanger(place))
        {
            yield return texts.InDanger;
        }
    }
}
