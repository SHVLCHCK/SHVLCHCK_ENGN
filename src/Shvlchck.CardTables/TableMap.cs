// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cards;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Knows where everything lies on the table, and what is below the mouse.</summary>
internal sealed class TableMap
{
    private readonly CardTableFile file;
    private readonly MatchView view;
    private readonly CardCamera cardCamera;
    private readonly CardSpread[] spreads;
    private readonly int[] searchedPlaces;

    /// <summary>Arranges the cards of a match. The view has to be of the match as the picture shows it.</summary>
    public TableMap(CardTableFile file, MatchView view, int stepsPerSecond)
    {
        this.file = file;
        this.view = view;
        Camera = file.CreateCamera();
        MostShards = view.Catalog.Rules.Shards?.Most ?? 0;
        cardCamera = CardCamera.CreateInSpace(Camera);
        spreads = CreateSpreads();
        Movement = new CardMovement(view.Cards, spreads, file.CardSize, file.Motion, stepsPerSecond);

        MatchPlaces places = view.Places;
        searchedPlaces =
        [
            places.GetHand(CardMatchTable.OwnSide),
            .. ListRows(view, CardMatchTable.OwnSide),
            .. ListRows(view, CardMatchTable.OtherSide),
        ];
    }

    /// <summary>So many shards have room without coming closer together.</summary>
    public int MostShards { get; }

    /// <summary>The camera above the lying table, to find what is below the mouse.</summary>
    public Camera Camera { get; }

    public CardMovement Movement { get; }

    /// <summary>The rows of one side on the table, without its hand and its piles.</summary>
    public static IEnumerable<int> ListRows(MatchView view, int side)
    {
        return TableRows.List(view.Catalog.Rules).Select(kind => view.Places.GetRow(side, kind));
    }

    public Vector3? FindOnTable(Vector2 mouse, ScreenSize screen)
    {
        return cardCamera.FindOnTable(mouse, screen);
    }

    public Vector2 FindOnScreen(Vector3 place, ScreenSize screen)
    {
        return cardCamera.FindOnScreen(place, screen) ?? default;
    }

    /// <summary>Finds the card below the mouse, on the table or in the own hand. Cards of which only the back can be seen do not count.</summary>
    public int? FindCard(Vector2 mouse, ScreenSize screen, int? except = null)
    {
        foreach (int place in searchedPlaces)
        {
            ReadOnlySpan<int?> lying = view.Cards.GetCards(place);

            if (Movement.FindCard(mouse, screen, cardCamera, place) is int index && index < lying.Length && lying[index] is int card && card != except)
            {
                return card;
            }
        }

        return null;
    }

    /// <summary>Gives where a card is now, or null when it is not in the picture.</summary>
    public Vector3? FindCard(int card)
    {
        for (int index = 0; index < Movement.FromBelow.Count; index++)
        {
            if (Movement.FromBelow[index].Card == card)
            {
                return Movement.FromBelow[index].Pose.Position;
            }
        }

        return null;
    }

    /// <summary>Finds the middle of a deck, a hand or a graveyard.</summary>
    public Vector3 FindPile(int place)
    {
        CardSpread spread = spreads[place];
        return new Vector3(spread.X, 0f, spread.Z);
    }

    /// <summary>Finds the middle between the cards of both sides that fight.</summary>
    public Vector3 FindMiddle()
    {
        return TableRows.ListFighting(view.Catalog.Rules).FirstOrDefault() is string kind
            ? new Vector3(0f, 0f, (file.Own.Rows[kind].Z + file.Other.Rows[kind].Z) / 2f)
            : Vector3.Zero;
    }

    /// <summary>Gives the place of one of the shards that a side has. With many of them, they lie closer together.</summary>
    public TableArea FindShard(TableArea all, int index, int count)
    {
        float size = all.Height;
        float step = (all.Width - size) / MostShards * Math.Min(1f, MostShards / (float)Math.Max(count, 1));
        return all with { X = all.X - (all.Width / 2f) + (size / 2f) + (index * step), Width = size * 0.8f, Height = size };
    }

    public void CarryWithMouse(int card, Vector2 mouse, ScreenSize screen)
    {
        Movement.CarryWithMouse(card, mouse, screen, cardCamera);
    }

    private CardSpread[] CreateSpreads()
    {
        MatchPlaces places = view.Places;
        CardSpread[] spreads = new CardSpread[places.All.Count];
        spreads[places.Outside] = file.Own.Graveyard;

        foreach ((int side, TableSide own) in new[] { (CardMatchTable.OwnSide, file.Own), (CardMatchTable.OtherSide, file.Other) })
        {
            spreads[places.GetHand(side)] = own.Hand;
            spreads[places.GetDeck(side)] = own.Deck;
            spreads[places.GetGraveyard(side)] = own.Graveyard;
            spreads[places.GetShards(side)] = own.Shards ?? own.Graveyard;

            foreach ((string kind, CardSpread row) in own.Rows)
            {
                spreads[places.GetRow(side, kind)] = row;
            }
        }

        return spreads;
    }
}
