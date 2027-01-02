// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Core;

namespace Shvlchck.CardTables;

/// <summary>
/// Turns what the player presses and drags into choices of the match. It has no rules of its own: it asks the <see cref="MatchView"/> for everything that
/// is possible.
/// </summary>
internal sealed class MatchControl : TablePage
{
    /// <summary>How wide the small menu is without abilities, compared with its full width.</summary>
    private const float ShortMenuShare = 0.66f;

    private readonly MatchView view;
    private readonly CardTableFile file;
    private readonly TableMap map;
    private readonly MatchWords words;
    private readonly CardWords cardWords;
    private readonly TableSpot[] fixedSpots;
    private readonly List<int> attackers = [];
    private readonly List<MatchBlock> blocks = [];
    private readonly List<MatchTarget> targets = [];
    private readonly List<int> numbers = [];
    private readonly HashSet<int> usable = [];

    /// <summary>The choice that still needs a target.</summary>
    private MatchChoice? waiting;

    /// <summary>The own creature for which the player chooses an attacker.</summary>
    private int? blocker;

    /// <summary>The card beside which the small menu is open.</summary>
    private int? menuCard;

    private int? graveyardSide;
    private int graveyardPage;
    private MatchRefusal refusal;

    public MatchControl(MatchView view, CardTableFile file, TableMap map, MatchWords words, CardWords cardWords)
        : base(map.Camera)
    {
        this.view = view;
        this.file = file;
        this.map = map;
        this.words = words;
        this.cardWords = cardWords;
        fixedSpots = ListFixedSpots(file);
        Refresh();
    }

    /// <summary>The creatures that the player chose for the attack.</summary>
    public IReadOnlyList<int> Attackers => attackers;

    /// <summary>Who blocks whom, as far as the player chose it.</summary>
    public IReadOnlyList<MatchBlock> Blocks => blocks;

    /// <summary>The card for which the player chooses something now, such as its target.</summary>
    public int? ChosenCard => waiting?.Card ?? blocker ?? menuCard;

    public bool IsChoosingTarget => waiting is not null || blocker is not null;

    /// <summary>The side whose graveyard is open as a page, or null.</summary>
    public int? GraveyardSide => graveyardSide;

    /// <summary>The cards on the open page of a graveyard, the newest first.</summary>
    public List<int> GraveyardCards { get; } = [];

    /// <summary>
    /// Whether the picture still shows how it came to what the match is now. So the end of a match is not told before one has seen it.
    /// </summary>
    public bool IsWaiting
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Refresh();
            }
        }
    }

    /// <summary>What the player is told. It is never empty.</summary>
    public string Message => FindMessage();

    /// <summary>Whether the message says why something was not possible.</summary>
    public bool IsRefusal => refusal != MatchRefusal.None;

    /// <summary>Whether the player can do something with a card now.</summary>
    public bool CanUse(int card)
    {
        return usable.Contains(card);
    }

    public bool IsTarget(TableSpot spot)
    {
        return blocker is not null
            ? spot.Name == TableSpot.Card && Active.Contains(spot)
            : waiting is not null && FindTarget(spot) is not null;
    }

    /// <summary>Forgets everything that was begun, such as when the match went on.</summary>
    public void Reset()
    {
        (waiting, blocker, menuCard, graveyardSide, refusal) = (null, null, null, null, MatchRefusal.None);
        attackers.Clear();
        blocks.Clear();
        Refresh();
    }

    /// <summary>Goes back by one step.</summary>
    /// <returns>Whether there was anything to take back.</returns>
    public bool GoBack()
    {
        bool hadSomething = ChosenCard is not null || graveyardSide is not null || attackers.Count > 0 || blocks.Count > 0;

        if (ChosenCard is not null || graveyardSide is not null)
        {
            (waiting, blocker, menuCard, graveyardSide) = (null, null, null, null);
        }
        else
        {
            attackers.Clear();
            blocks.Clear();
        }

        refusal = MatchRefusal.None;
        Refresh();
        return hadSomething;
    }

    /// <summary>Presses the most important button of the turn.</summary>
    public MatchChoice? PressMain()
    {
        return Buttons.Find(button => button.IsMain) is TableButton main ? Press(main.Spot) : null;
    }

    /// <summary>Presses something, with the mouse, a key or a button.</summary>
    /// <returns>What the match should do now, or null when nothing is complete yet.</returns>
    public MatchChoice? Press(TableSpot spot)
    {
        refusal = MatchRefusal.None;
        MatchChoice? choice = spot.Name switch
        {
            _ when spot.IsButton => PressButton(spot),
            TableSpot.Graveyard => OpenGraveyard(spot.Number),
            _ when waiting is not null => ChooseTarget(spot),
            TableSpot.Card when blocker is not null => ChooseAttacker(spot.Number),
            TableSpot.Card => PressCard(spot.Number),
            _ => null,
        };
        Refresh();
        return choice;
    }

    /// <summary>Drops a card that the mouse dragged.</summary>
    public MatchChoice? Drop(TableSpot thing, TableSpot place)
    {
        refusal = MatchRefusal.None;
        int card = thing.Number;
        MatchChoice? choice = null;

        if (view.Phase == MatchPhase.Block)
        {
            blocks.RemoveAll(block => block.Blocker == card);
            blocks.Add(new MatchBlock(card, place.Number));
        }
        else if (!IsInHand(card))
        {
            attackers.Add(card);
        }
        else
        {
            choice = place.Name == TableSpot.Shards ? MatchChoice.PutShard(card) : MatchChoice.Play(card, place.ToTarget());
        }

        Refresh();
        return choice;
    }

    public override bool CanDrop(TableSpot thing, TableSpot place)
    {
        if (thing.Name != TableSpot.Card || !usable.Contains(thing.Number))
        {
            return false;
        }

        int card = thing.Number;

        if (view.Phase == MatchPhase.Block)
        {
            return place.Name == TableSpot.Card && CanBlock(card, place.Number);
        }

        if (!IsInHand(card))
        {
            return place == new TableSpot(TableSpot.Player, CardMatchTable.OtherSide) && CanJoinAttack(card);
        }

        return place.Name switch
        {
            TableSpot.Shards => view.Check(MatchChoice.PutShard(card)) == MatchRefusal.None,
            TableSpot.Table => view.Check(MatchChoice.Play(card)) == MatchRefusal.None,
            TableSpot.Card or TableSpot.Player => view.Check(MatchChoice.Play(card, place.ToTarget())) == MatchRefusal.None,
            _ => false,
        };
    }

    /// <summary>The card that the mouse drags, which does not hide what is below it.</summary>
    public TableSpot? Dragged { get; set; }

    public override TableSpot? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        TableSpot? found = FindSpot(mouse, screen);

        if (Dragged is not TableSpot dragged || map.FindOnTable(mouse, screen) is not Vector3 place)
        {
            return found;
        }

        if (found is TableSpot spot && CanDrop(dragged, spot))
        {
            return spot;
        }

        // A card that needs no target goes anywhere onto the table, and a creature attacks when it is dragged to the side of the enemy.
        bool isInHand = IsInHand(dragged.Number);
        return isInHand && place.Z < file.Own.Hand.Z - (file.CardSize.Height * file.Own.Hand.Scale / 2f) ? new TableSpot(TableSpot.Table)
            : !isInHand && view.Phase == MatchPhase.Turn && place.Z < file.Message.Z ? new TableSpot(TableSpot.Player, CardMatchTable.OtherSide)
            : found;
    }

    public override TableSpot? FindSpot(Vector2 mouse, ScreenSize screen)
    {
        if (base.FindSpot(mouse, screen) is TableSpot button)
        {
            return button;
        }

        if (map.FindOnTable(mouse, screen) is not Vector3 place)
        {
            return null;
        }

        if (graveyardSide is not null)
        {
            return FindOnPage(place);
        }

        if (map.FindCard(mouse, screen, Dragged?.Number) is int card)
        {
            return TableSpot.OfCard(card);
        }

        foreach (TableSpot spot in fixedSpots)
        {
            if (FindArea(spot).Contains(place))
            {
                return spot;
            }
        }

        return null;
    }

    public override Vector3 FindMiddle(TableSpot spot)
    {
        switch (spot.Name)
        {
            case TableSpot.Card:
                return map.FindCard(spot.Number) ?? default;
            case TableSpot.GraveyardCard:
                return FindPlaceOnPage(GraveyardCards.IndexOf(spot.Number));
            case TableSpot.Player or TableSpot.Graveyard or TableSpot.Shards:
                return FindArea(spot).Middle;
            default:
                return base.FindMiddle(spot);
        }
    }

    /// <summary>Gives the middle of a card on the page with a graveyard.</summary>
    public Vector3 FindPlaceOnPage(int index)
    {
        TableCardPage page = file.GraveyardPage;
        float column = (index % page.Columns) - ((page.Columns - 1) / 2f);
        float row = (index / page.Columns) - ((page.Rows - 1) / 2f);
        return new Vector3(page.Area.X + (column * page.ColumnWidth), 0f, page.Area.Z + (row * page.RowHeight));
    }

    /// <summary>Lists what always lies at the same place of the table.</summary>
    private static TableSpot[] ListFixedSpots(CardTableFile file)
    {
        List<TableSpot> spots =
        [
            TableSpot.OfPlayer(CardMatchTable.OwnSide),
            TableSpot.OfPlayer(CardMatchTable.OtherSide),
            new(TableSpot.Graveyard, CardMatchTable.OwnSide),
            new(TableSpot.Graveyard, CardMatchTable.OtherSide),
        ];

        if (file.OwnBar.Shards is not null)
        {
            spots.Add(new TableSpot(TableSpot.Shards, CardMatchTable.OwnSide));
        }

        return [.. spots];
    }

    private TableArea FindArea(TableSpot spot)
    {
        TableBar bar = file.GetBar(spot.Number);
        CardSpread graveyard = file.GetSide(spot.Number).Graveyard;
        return spot.Name switch
        {
            TableSpot.Player => bar.Life,
            TableSpot.Shards when bar.Shards is TableArea shards => shards,
            _ => new TableArea
            {
                X = graveyard.X,
                Z = graveyard.Z,
                Width = file.CardSize.Width * graveyard.Scale,
                Height = file.CardSize.Height * graveyard.Scale,
            },
        };
    }

    private bool IsInHand(int card)
    {
        return view.GetCard(card)?.Place == view.Places.GetHand(CardMatchTable.OwnSide);
    }

    private MatchChoice? PressButton(TableSpot spot)
    {
        switch (spot.Name)
        {
            case TableButtonNames.KeepHand:
                return MatchChoice.KeepHand();
            case TableButtonNames.PutHandBack:
                return MatchChoice.PutHandBack();
            case TableButtonNames.EndTurn:
                return MatchChoice.EndTurn();
            case TableButtonNames.StopReacting:
                return MatchChoice.StopReacting();
            case TableButtonNames.Attack:
                return MatchChoice.Attack([.. attackers]);
            case TableButtonNames.Block or TableButtonNames.NoBlock:
                return MatchChoice.Block([.. blocks]);
            case TableButtonNames.AttackWithAll:
                view.ListAttackers(numbers);
                attackers.Clear();
                attackers.AddRange(numbers);
                return null;
            case TableButtonNames.NextPage:
                graveyardPage++;
                return null;
            case TableButtonNames.Close or TableButtonNames.Cancel or TableButtonNames.StopAttack:
                GoBack();
                return null;
            default:
                return PressInMenu(spot);
        }
    }

    /// <summary>Presses a button of the small menu beside a card.</summary>
    private MatchChoice? PressInMenu(TableSpot spot)
    {
        if (menuCard is not int card)
        {
            return null;
        }

        menuCard = null;
        return Begin(card, spot);
    }

    private MatchChoice? PressCard(int card)
    {
        if (view.Phase == MatchPhase.Block)
        {
            PressBlocker(card);
            return null;
        }

        List<TableSpot> actions = ListActions(card);

        if (actions.Count == 0)
        {
            refusal = FindRefusal(card);
            return null;
        }

        // A card that became a shard is lost for the match, so a single click never does that.
        if (actions.Count == 1 && actions[0].Name != TableButtonNames.MakeShard)
        {
            return Begin(card, actions[0]);
        }

        menuCard = card;
        return null;
    }

    private void PressBlocker(int card)
    {
        if (blocks.RemoveAll(block => block.Blocker == card) > 0)
        {
            return;
        }

        int[] possible = [.. view.Attackers.ToArray().Where(attacker => CanBlock(card, attacker))];

        if (possible.Length == 1)
        {
            blocks.Add(new MatchBlock(card, possible[0]));
        }
        else if (possible.Length > 1)
        {
            blocker = card;
        }
        else
        {
            refusal = view.Check(MatchChoice.Block(new MatchBlock(card, view.Attackers[0])));
        }
    }

    private MatchChoice? ChooseAttacker(int attacker)
    {
        if (blocker is int card && CanBlock(card, attacker))
        {
            blocks.Add(new MatchBlock(card, attacker));
        }

        blocker = null;
        return null;
    }

    private MatchChoice? ChooseTarget(TableSpot spot)
    {
        if (FindTarget(spot) is not MatchTarget target)
        {
            return null;
        }

        MatchChoice choice = waiting! with { Target = target };
        waiting = null;
        return choice;
    }

    private MatchTarget? FindTarget(TableSpot spot)
    {
        MatchTarget? wanted = spot.ToTarget();
        return wanted is MatchTarget target && targets.Contains(target) ? target : null;
    }

    private MatchChoice? OpenGraveyard(int side)
    {
        (graveyardSide, graveyardPage, menuCard) = (side, 0, null);
        return null;
    }

    /// <summary>Lists what the player can do with a card, as the buttons that the small menu would have.</summary>
    private List<TableSpot> ListActions(int card)
    {
        List<TableSpot> actions = [];

        if (view.GetCard(card) is not MatchCard known || known.Side != CardMatchTable.OwnSide)
        {
            return actions;
        }

        if (known.Place == view.Places.GetHand(CardMatchTable.OwnSide))
        {
            AddIfPossible(MatchChoice.Play(card), new TableSpot(TableButtonNames.Play));
            AddIfPossible(MatchChoice.PutShard(card), new TableSpot(TableButtonNames.MakeShard));
            return actions;
        }

        if (attackers.Contains(card))
        {
            actions.Add(new TableSpot(TableButtonNames.LeaveAttack));
        }
        else if (CanJoinAttack(card))
        {
            actions.Add(new TableSpot(TableButtonNames.JoinAttack));
        }

        for (int ability = 0; ability < known.Printed.Abilities.Count; ability++)
        {
            if (known.Printed.Abilities[ability] is UsedAbility)
            {
                AddIfPossible(MatchChoice.UseAbility(card, ability), new TableSpot(TableButtonNames.UseAbility, ability));
            }
        }

        return actions;

        void AddIfPossible(MatchChoice choice, TableSpot button)
        {
            if (view.Check(choice) is MatchRefusal.None or MatchRefusal.NeedsTarget)
            {
                actions.Add(button);
            }
        }
    }

    /// <summary>Begins one of the things that can be done with a card.</summary>
    private MatchChoice? Begin(int card, TableSpot action)
    {
        switch (action.Name)
        {
            case TableButtonNames.JoinAttack:
                attackers.Add(card);
                return null;
            case TableButtonNames.LeaveAttack:
                attackers.Remove(card);
                return null;
            case TableButtonNames.MakeShard:
                return MatchChoice.PutShard(card);
            default:
                MatchChoice choice = action.Name == TableButtonNames.Play ? MatchChoice.Play(card) : MatchChoice.UseAbility(card, action.Number);

                if (view.Check(choice) != MatchRefusal.NeedsTarget)
                {
                    return choice;
                }

                waiting = choice;
                view.ListTargets(choice, targets);
                return null;
        }
    }

    private MatchRefusal FindRefusal(int card)
    {
        if (view.GetCard(card) is not MatchCard known)
        {
            return MatchRefusal.None;
        }

        if (known.Place == view.Places.GetHand(CardMatchTable.OwnSide))
        {
            return view.Check(MatchChoice.Play(card));
        }

        int ability = known.Printed.Abilities.Index().Where(entry => entry.Item is UsedAbility).Select(entry => entry.Index).DefaultIfEmpty(-1).First();
        return ability >= 0 ? view.Check(MatchChoice.UseAbility(card, ability)) : view.Check(MatchChoice.Attack(card));
    }

    private bool CanJoinAttack(int card)
    {
        return !attackers.Contains(card) && view.Check(MatchChoice.Attack([.. attackers, card])) == MatchRefusal.None;
    }

    private bool CanBlock(int card, int attacker)
    {
        return view.Check(MatchChoice.Block([.. blocks.Where(block => block.Blocker != card), new MatchBlock(card, attacker)])) == MatchRefusal.None;
    }

    /// <summary>Works out again what can be pressed and what the buttons say.</summary>
    public void Refresh()
    {
        ClearSpots();
        usable.Clear();

        if (view.IsOver && !IsWaiting)
        {
            AddButton(new TableSpot(TableButtonNames.PlayAgain), words.GetButton(TableButtonNames.PlayAgain), file.TurnButtons[0], isMain: true);

            if (words.FindButton(TableButtonNames.Leave) is string leave)
            {
                AddButton(new TableSpot(TableButtonNames.Leave), leave, file.TurnButtons[1]);
            }

            return;
        }

        if (graveyardSide is int side)
        {
            ListGraveyard(side);
        }
        else if (menuCard is int card)
        {
            AddMenu(card);
        }
        else if (IsChoosingTarget)
        {
            AddTargets();
        }
        else
        {
            AddTable();
        }
    }

    private void ListGraveyard(int side)
    {
        TableCardPage page = file.GraveyardPage;
        int onPage = page.Columns * page.Rows;
        int[] all = [.. view.Cards.GetCards(view.Places.GetGraveyard(side)).ToArray().OfType<int>().Reverse()];
        int pages = Math.Max(1, (all.Length + onPage - 1) / onPage);
        graveyardPage %= pages;
        GraveyardCards.Clear();
        GraveyardCards.AddRange(all.Skip(graveyardPage * onPage).Take(onPage));
        Reachable.AddRange(GraveyardCards.Select(card => new TableSpot(TableSpot.GraveyardCard, card)));
        AddButton(new TableSpot(TableButtonNames.Close), words.GetButton(TableButtonNames.Close), file.TurnButtons[0], isMain: true);

        if (pages > 1)
        {
            AddButton(new TableSpot(TableButtonNames.NextPage), words.GetButton(TableButtonNames.NextPage), file.TurnButtons[1]);
        }
    }

    private void AddMenu(int card)
    {
        Vector3 middle = map.FindCard(card) ?? default;
        List<TableSpot> actions = ListActions(card);

        // Only the texts of abilities are long.
        TableArea first = actions.Exists(action => action.Name == TableButtonNames.UseAbility)
            ? file.CardButton
            : file.CardButton with { Width = file.CardButton.Width * ShortMenuShare };
        float mostAside = (file.ViewWidth - first.Width) / 2f;
        float lowest = middle.Z + first.Z;

        for (int index = 0; index <= actions.Count; index++)
        {
            bool isCancel = index == actions.Count;
            TableSpot spot = isCancel ? new TableSpot(TableButtonNames.Cancel) : actions[index];
            TableArea place = first with { X = Math.Clamp(middle.X + first.X, -mostAside, mostAside), Z = lowest - ((actions.Count - index) * first.Height * 1.08f) };
            AddButton(spot, isCancel ? words.GetButton(TableButtonNames.Cancel) : WriteAction(card, spot), place);
        }
    }

    private string WriteAction(int card, TableSpot action)
    {
        MatchCard known = view.GetCard(card)!.Value;
        return words.GetButton(action.Name).Fill(
            ("cost", known.Cost),
            ("ability", action.Name == TableButtonNames.UseAbility ? cardWords.DescribeAbilities(known.Printed)[action.Number] : ""));
    }

    private void AddTargets()
    {
        IEnumerable<TableSpot> spots = blocker is int card
            ? view.Attackers.ToArray().Where(attacker => CanBlock(card, attacker)).Select(TableSpot.OfCard)
            : targets.Select(target => target.Card is int chosen ? TableSpot.OfCard(chosen) : new TableSpot(TableSpot.Player, target.Player ?? 0));
        Active.AddRange(spots);
        Reachable.AddRange(Active);
        AddButton(new TableSpot(TableButtonNames.Cancel), words.GetButton(TableButtonNames.Cancel), file.TurnButtons[1]);
    }

    private void AddTable()
    {
        AddCards(view.Places.GetHand(CardMatchTable.OwnSide), isOwn: true);

        foreach (int place in TableMap.ListRows(view, CardMatchTable.OwnSide))
        {
            AddCards(place, isOwn: true);
        }

        foreach (int place in TableMap.ListRows(view, CardMatchTable.OtherSide))
        {
            AddCards(place, isOwn: false);
        }

        foreach (int side in new[] { CardMatchTable.OwnSide, CardMatchTable.OtherSide })
        {
            if (view.Cards.Count(view.Places.GetGraveyard(side)) > 0)
            {
                Active.Add(new TableSpot(TableSpot.Graveyard, side));
                Reachable.Add(new TableSpot(TableSpot.Graveyard, side));
            }
        }

        if (view.IsChoosing)
        {
            AddTurnButtons();
        }
    }

    private void AddCards(int place, bool isOwn)
    {
        foreach (int? lying in view.Cards.GetCards(place))
        {
            if (lying is not int card)
            {
                continue;
            }

            Reachable.Add(TableSpot.OfCard(card));

            if (isOwn && view.IsChoosing && view.Phase != MatchPhase.FirstHand)
            {
                Active.Add(TableSpot.OfCard(card));

                if (view.Phase == MatchPhase.Block ? CanBlockAny(card) : ListActions(card).Count > 0)
                {
                    usable.Add(card);
                }
            }
        }
    }

    private bool CanBlockAny(int card)
    {
        foreach (int attacker in view.Attackers)
        {
            if (CanBlock(card, attacker))
            {
                return true;
            }
        }

        return false;
    }

    private void AddTurnButtons()
    {
        List<string> buttons = [];

        switch (view.Phase)
        {
            case MatchPhase.FirstHand:
                buttons.Add(TableButtonNames.KeepHand);
                AddWhen(view.Check(MatchChoice.PutHandBack()) == MatchRefusal.None, TableButtonNames.PutHandBack);
                break;
            case MatchPhase.Reaction:
                buttons.Add(TableButtonNames.StopReacting);
                break;
            case MatchPhase.Block:
                buttons.Add(blocks.Count > 0 ? TableButtonNames.Block : TableButtonNames.NoBlock);
                break;
            case MatchPhase.Turn when attackers.Count > 0:
                buttons.Add(TableButtonNames.Attack);
                buttons.Add(TableButtonNames.StopAttack);
                break;
            default:
                buttons.Add(TableButtonNames.EndTurn);
                view.ListAttackers(numbers);
                AddWhen(numbers.Count > 0, TableButtonNames.AttackWithAll);
                break;
        }

        for (int index = 0; index < buttons.Count; index++)
        {
            string text = words.GetButton(buttons[index]).Fill(("attackers", attackers.Count), ("blockers", blocks.Count));
            AddButton(new TableSpot(buttons[index]), text, file.TurnButtons[index], isMain: index == 0);
        }

        void AddWhen(bool isPossible, string button)
        {
            if (isPossible)
            {
                buttons.Add(button);
            }
        }
    }

    private TableSpot? FindOnPage(Vector3 place)
    {
        TableCardPage page = file.GraveyardPage;

        for (int index = 0; index < GraveyardCards.Count; index++)
        {
            Vector3 way = Vector3.Abs(place - FindPlaceOnPage(index));

            if (way.X <= file.CardSize.Width * page.Scale / 2f && way.Z <= file.CardSize.Height * page.Scale / 2f)
            {
                return new TableSpot(TableSpot.GraveyardCard, GraveyardCards[index]);
            }
        }

        return null;
    }

    private string FindMessage()
    {
        TableTexts texts = words.Texts;

        if (view.IsOver && !IsWaiting)
        {
            return words.DescribeEnd(view);
        }

        if (graveyardSide is int side)
        {
            return side == CardMatchTable.OwnSide ? texts.OwnGraveyard : texts.OtherGraveyard;
        }

        if (refusal != MatchRefusal.None)
        {
            return words.GetRefusal(refusal);
        }

        if (ChosenCard is int card)
        {
            return (menuCard is not null ? texts.ChooseAction : blocker is null ? texts.ChooseTarget : texts.ChooseAttacker).Fill(("card", view.GetCard(card)?.Printed.Title ?? ""));
        }

        if (IsWaiting || !view.IsChoosing)
        {
            // What the player can do next is said when one has seen what happened. Until then nothing covers the cards that fight.
            return "";
        }

        return view.Phase switch
        {
            MatchPhase.FirstHand => texts.FirstHand,
            MatchPhase.Reaction => texts.Reacting,
            MatchPhase.Block => texts.Blocking,
            _ => attackers.Count > 0 ? texts.Attacking : usable.Count == 0 ? texts.NothingLeft : texts.OwnTurn,
        };
    }
}
