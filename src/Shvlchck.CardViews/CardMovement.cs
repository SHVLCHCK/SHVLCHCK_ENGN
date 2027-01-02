// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cards;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// Lets all cards move softly to where the rules say they are. They are dealt one after the other, turn over on the way and make room.
/// </summary>
/// <remarks>
/// It only looks at a <see cref="CardView"/> and never changes anything, so no rule can depend on a movement and nobody has to wait for
/// one: the rules may be several moves ahead. It gets no name of a hidden card, so it cannot give one away.<br/>
/// The cards lie on a table and have a <see cref="Pose"/> each. Draw them in 3D, or flat with <see cref="FlatCard"/>.<br/>
/// Call <see cref="Step"/> once in each step. It makes no garbage.
/// </remarks>
public sealed class CardMovement
{
    private readonly IReadOnlyList<CardSpread> spreads;
    private readonly CardSize size;
    private readonly CardMovementSettings motion;
    private readonly int stepsPerSecond;
    private readonly List<ShownCard>[] cardsIn;
    private readonly List<ShownCard> fromBelow = [];
    private readonly List<ShownCard> withoutPlace = [];
    private readonly List<CardEvent> moments = [];

    /// <summary>The cards whose next way begins somewhere else, or that are at their goal at once when there is no place.</summary>
    private readonly Dictionary<int, Pose?> starts = [];
    private int seenMoves;
    private long seenHistory;
    private float secondsUntilNext;

    /// <summary>The card that the player carries in this step, and where it should be.</summary>
    private (int Card, Pose Goal, bool FollowsMouse)? carried;

    /// <summary>Which card the mouse carries, and the way from the mouse to its middle, as a share of the height of the picture.</summary>
    private (int Card, Vector2 WayToMiddle)? grabbed;

    /// <summary>Lets every card lie where it belongs, without a movement.</summary>
    /// <param name="view">What the side sees for which the picture is made.</param>
    /// <param name="spreads">How the cards of each place lie, in the order of the places.</param>
    /// <param name="size">How large the cards are.</param>
    /// <param name="motion">How they move.</param>
    /// <param name="stepsPerSecond">How many steps make one second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentException">Thrown when there is not one spread for each place, or a setting is outside of its limits.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step in a second.</exception>
    public CardMovement(CardView view, IReadOnlyList<CardSpread> spreads, CardSize size, CardMovementSettings motion, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(spreads);
        ArgumentNullException.ThrowIfNull(size);
        ArgumentNullException.ThrowIfNull(motion);
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        size.ThrowIfWrong();
        motion.ThrowIfWrong();

        if (spreads.Count != view.Places.Count)
        {
            throw new ArgumentException(
                $"There are {view.Places.Count} places, but {spreads.Count} spreads. Each place needs one, in the same order.", nameof(spreads));
        }

        foreach (CardSpread spread in spreads)
        {
            spread.ThrowIfWrong();
        }

        this.spreads = [.. spreads];
        this.size = size;
        this.motion = motion;
        this.stepsPerSecond = stepsPerSecond;
        cardsIn = [.. spreads.Select(_ => new List<ShownCard>(view.Deck.Count))];
        (seenMoves, seenHistory) = (view.MoveCount, view.History);

        for (int place = 0; place < cardsIn.Length; place++)
        {
            ReadOnlySpan<int?> cards = view.GetCards(place);

            for (int index = 0; index < cards.Length; index++)
            {
                ShownCard card = new(cards[index], place, FindGoal(place, index, cards, lift: 0f), stepsPerSecond);
                cardsIn[place].Add(card);
                fromBelow.Add(card);
            }
        }

        SortFromBelow();
    }

    /// <summary>Gets or sets whether movements are short and straight, for players who chose that.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets or sets the number of the card at which the player points, or null. It comes up a little.</summary>
    public int? Pointed { get; set; }

    /// <summary>
    /// Gets all cards in the order in which a flat picture draws them: the lowest first, then those that fly, and the one that the player
    /// carries last. In 3D, the order makes no difference.
    /// </summary>
    public IReadOnlyList<ShownCard> FromBelow => fromBelow;

    /// <summary>Gets what could be seen since the last <see cref="ClearEvents"/>, such as for sounds. The same is there only once.</summary>
    public IReadOnlyList<CardEvent> Events => moments;

    /// <summary>Gets whether any card is still on its way.</summary>
    public bool IsMoving
    {
        get
        {
            foreach (ShownCard card in fromBelow)
            {
                if (card.IsMoving || card.IsFlying)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Gets the cards that belong to a place, in their order, also those that are still on their way.</summary>
    /// <param name="place">The number of the place.</param>
    public IReadOnlyList<ShownCard> GetCards(int place)
    {
        return cardsIn[place];
    }

    /// <summary>Counts the cards that lie in a place in the picture. Those that wait to be dealt still count, and those that fly do not.</summary>
    /// <param name="place">The number of the place.</param>
    public int CountLying(int place)
    {
        int count = 0;

        foreach (ShownCard card in fromBelow)
        {
            count += (card.IsWaiting ? card.From : card.IsFlying ? -1 : card.Place) == place ? 1 : 0;
        }

        return count;
    }

    /// <summary>Forgets what could be seen, after the game has played its sounds.</summary>
    public void ClearEvents()
    {
        moments.Clear();
    }

    /// <summary>Lets a card follow the mouse in this step. Call it in each step while the player drags the card.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="camera">What finds the table below the mouse.</param>
    public void CarryWithMouse(int card, Vector2 mouse, ScreenSize screen, CardCamera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);

        // The card stays below the mouse where it was taken, and does not jump to its middle.
        if (grabbed?.Card != card)
        {
            Vector2 middle = Find(card) is ShownCard shown ? camera.FindOnScreen(shown.Pose.Position, screen) ?? mouse : mouse;
            grabbed = (card, (middle - mouse) / screen.Height);
        }

        Vector2 wanted = mouse + (grabbed.Value.WayToMiddle * screen.Height);

        if (camera.FindOnTable(wanted, screen, motion.CarryHeight) is Vector3 place)
        {
            Quaternion tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(motion.CarryTilt));
            carried = (card, new Pose(place, tilt, Scale: 1f), FollowsMouse: true);
        }
    }

    /// <summary>
    /// Lets a card wait above a place in this step, for a player who uses clicks, keys or a gamepad. Call it in each step while the card
    /// is picked up.
    /// </summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="place">The number of the place to which it would go now, or null when it only comes up where it is.</param>
    public void CarryAbove(int card, int? place)
    {
        if (Find(card) is not ShownCard shown)
        {
            return;
        }

        int count = cardsIn[place ?? shown.Place].Count;
        bool isGoing = place is int other && other != shown.Place;
        int index = isGoing ? count : cardsIn[shown.Place].IndexOf(shown);
        Pose goal = spreads[place ?? shown.Place].GetPose(index, isGoing ? count + 1 : count, size, motion.ChosenLift);
        carried = (card, goal, FollowsMouse: false);
    }

    /// <summary>Finds a card in the picture, wherever it is.</summary>
    /// <param name="card">The number of the card.</param>
    /// <returns>The card, or null when nobody may know where it is.</returns>
    public ShownCard? Find(int card)
    {
        foreach (ShownCard shown in fromBelow)
        {
            if (shown.Card == card)
            {
                return shown;
            }
        }

        return null;
    }

    /// <summary>
    /// Says where the next way of a card begins, when that is not where it lies now: a copy comes out of its original, a token appears in its
    /// place, and a card that burned is in the graveyard at once.
    /// </summary>
    /// <param name="card">The number of the card, which is about to go to another place.</param>
    /// <param name="start">Where its way begins, or null when it does not fly and is at its goal at once.</param>
    public void StartFrom(int card, Pose? start)
    {
        starts[card] = start;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="view">What the side sees after the same step of the rules. It must be for the same table.</param>
    public void Step(CardView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GoOn(view, IsCalm ? motion.CalmShare : 1f);
    }

    /// <summary>
    /// Puts every card into its place at once. Call it when the player does something while cards are still on their way, so that nobody
    /// has to wait. A card that the player carried in the last step stays where it is, because it is about to go somewhere.
    /// </summary>
    /// <param name="view">What the side sees.</param>
    public void Finish(CardView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GoOn(view, timeShare: 0f);
        starts.Clear();
    }

    /// <summary>Finds the card of a place that is below the mouse. A card that has come up still counts where it lay before.</summary>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="camera">What finds the table below the mouse.</param>
    /// <param name="place">The number of the place.</param>
    /// <returns>Where the card is in its place, from 0, or null. Ask the <see cref="CardView"/> which card that is.</returns>
    public int? FindCard(Vector2 mouse, ScreenSize screen, CardCamera camera, int place)
    {
        ArgumentNullException.ThrowIfNull(camera);
        int count = cardsIn[place].Count;

        // Where cards overlap, the last one lies on top.
        for (int index = count - 1; index >= 0; index--)
        {
            if (camera.IsOn(mouse, screen, spreads[place].GetPose(index, count, size), new Vector2(size.Width, size.Height) / 2f))
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>Finds the place that is below the mouse, also an empty one. Where two are above each other, the last one in the list counts.</summary>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="camera">What finds the table below the mouse.</param>
    /// <param name="margin">How far beside the cards still counts, in units, so that nobody has to aim exactly.</param>
    /// <returns>The number of the place, or null.</returns>
    public int? FindPlace(Vector2 mouse, ScreenSize screen, CardCamera camera, float margin = 0f)
    {
        ArgumentNullException.ThrowIfNull(camera);
        NumberCheck.ThrowIfBelowZero(margin, nameof(margin));

        for (int place = spreads.Count - 1; place >= 0; place--)
        {
            (Pose middle, Vector2 halfSize) = spreads[place].FindArea(cardsIn[place].Count, size);

            if (camera.IsOn(mouse, screen, middle, halfSize + new Vector2(margin)))
            {
                return place;
            }
        }

        return null;
    }

    /// <param name="view">What the side sees.</param>
    /// <param name="timeShare">Which part of the usual time a movement takes. With 0, everything is at its goal at once.</param>
    private void GoOn(CardView view, float timeShare)
    {
        secondsUntilNext = timeShare == 0f ? 0f : MathF.Max(0f, secondsUntilNext - (1f / stepsPerSecond));
        FollowMoves(view, timeShare);
        MakeCountsRight(view);

        for (int place = 0; place < cardsIn.Length; place++)
        {
            ReadOnlySpan<int?> cards = view.GetCards(place);
            NameCards(cardsIn[place], cards);

            for (int index = 0; index < cards.Length; index++)
            {
                MoveCard(cardsIn[place][index], index, cards, timeShare);
            }
        }

        grabbed = carried is { FollowsMouse: true } ? grabbed : null;
        carried = null;
        SortFromBelow();
    }

    /// <summary>Lets each card that changed its place set off, one after the other.</summary>
    private void FollowMoves(CardView view, float timeShare)
    {
        // The moves of a table that was filled anew do not begin with the cards in the picture, so nothing can follow them.
        int first = view.History == seenHistory ? Math.Max(seenMoves, view.OldestMove) : view.MoveCount;
        int count = view.MoveCount - first;
        float pause = MathF.Min(motion.PauseSeconds, motion.MostPauseSeconds / Math.Max(1, count)) * timeShare;
        (seenMoves, seenHistory) = (view.MoveCount, view.History);

        for (int number = first; number < view.MoveCount; number++)
        {
            CardMove move = view.GetMove(number);
            List<ShownCard> left = cardsIn[move.From];

            // Somebody has sorted the cards in their hand, which nobody else can see.
            if (left.Count == 0 || (move.From == move.To && move.FromIndex is null))
            {
                continue;
            }

            // Nobody knows which card of a hidden hand it was, so it is the one in the middle.
            int fromIndex = Math.Min(move.FromIndex ?? left.Count / 2, left.Count - 1);
            ShownCard card = left[fromIndex];
            left.RemoveAt(fromIndex);
            List<ShownCard> reached = cardsIn[move.To];
            reached.Insert(Math.Min(move.ToIndex ?? reached.Count, reached.Count), card);

            if (move.From != move.To)
            {
                card.Fly(move.To, secondsUntilNext);
                secondsUntilNext += pause;
            }
        }
    }

    /// <summary>
    /// After the moves, each place has as many cards as it should. Only when the table was filled anew, or much happened without a look,
    /// some cards have to go where others are missing.
    /// </summary>
    private void MakeCountsRight(CardView view)
    {
        for (int place = 0; place < cardsIn.Length; place++)
        {
            List<ShownCard> cards = cardsIn[place];

            while (cards.Count > view.Count(place))
            {
                withoutPlace.Add(cards[^1]);
                cards.RemoveAt(cards.Count - 1);
            }
        }

        for (int place = 0; place < cardsIn.Length && withoutPlace.Count > 0; place++)
        {
            while (cardsIn[place].Count < view.Count(place))
            {
                ShownCard card = withoutPlace[^1];
                withoutPlace.RemoveAt(withoutPlace.Count - 1);
                card.Fly(place, waitSeconds: 0f);
                cardsIn[place].Add(card);
            }
        }
    }

    /// <summary>Gives each card that may be seen its number. A card that had the number already comes to the right place.</summary>
    private static void NameCards(List<ShownCard> shown, ReadOnlySpan<int?> cards)
    {
        for (int index = 0; index < cards.Length; index++)
        {
            if (cards[index] is not int number || shown[index].Card == number)
            {
                continue;
            }

            int found = FindIndex(shown, number, index);

            // Without it, a card that nobody knows yet gets the number, and one that is needed later keeps its own.
            for (int other = index; found < 0 && other < shown.Count; other++)
            {
                found = shown[other].Card is not int name || !cards.Contains(name) ? other : -1;
            }

            found = Math.Max(found, index);
            ShownCard card = shown[found];
            shown.RemoveAt(found);
            shown.Insert(index, card);
            card.Card = number;
        }
    }

    private static int FindIndex(List<ShownCard> shown, int number, int from)
    {
        for (int index = from; index < shown.Count; index++)
        {
            if (shown[index].Card == number)
            {
                return index;
            }
        }

        return -1;
    }

    private void MoveCard(ShownCard card, int index, ReadOnlySpan<int?> cards, float timeShare)
    {
        int? number = cards[index];

        if (timeShare == 0f && card.IsCarried)
        {
            return;
        }

        card.IsCarried = number is int name && name == carried?.Card;
        CardEventKind? moment;

        if (card.IsCarried)
        {
            (_, Pose goal, bool followsMouse) = carried!.Value;
            Pose leaning = IsCalm ? goal : goal.LeanBack(card.Speed, motion.LeanDegrees, motion.MostLeanDegrees);
            moment = card.StepTo(leaning, (followsMouse ? motion.CarrySeconds : motion.SecondsBehind) * timeShare, hop: 0f);
        }
        else
        {
            float lift = number is not null && number == Pointed ? motion.PointedLift : 0f;
            Pose goal = FindGoal(card.Place, index, cards, lift);

            if (number is int known && starts.Count > 0)
            {
                UseStart(card, known, goal);
            }

            moment = card.StepTo(goal, (card.IsFlying ? motion.FlySeconds : motion.SecondsBehind) * timeShare, IsCalm ? 0f : motion.Hop);
        }

        // Once its front is gone, nothing remembers which card it was.
        if (number is null && !card.IsFrontUp)
        {
            card.Card = null;
        }

        if (moment is CardEventKind kind)
        {
            AddMoment(new CardEvent(kind, kind == CardEventKind.TurnedOver ? card.Place : card.From, card.Place));
        }
    }

    /// <summary>Finds where a card belongs. A hidden one has its back up.</summary>
    private Pose FindGoal(int place, int index, ReadOnlySpan<int?> cards, float lift)
    {
        Pose goal = spreads[place].GetPose(index, cards.Length, size, lift);
        return cards[index] is null ? goal.TurnOver() : goal;
    }

    /// <summary>Much happens at once when movements are finished, and nobody wants to hear the same sound many times.</summary>
    private void AddMoment(in CardEvent moment)
    {
        if (!moments.Contains(moment))
        {
            moments.Add(moment);
        }
    }

    /// <summary>A card that begins its way somewhere else is there before its first step, so nobody sees it jump.</summary>
    private void UseStart(ShownCard card, int number, in Pose goal)
    {
        if (card.IsFlying && starts.Remove(number, out Pose? start))
        {
            card.Begin(start ?? goal, isThere: start is null);
        }
    }

    /// <summary>Almost nothing changes from one step to the next, so each card goes only a few places down.</summary>
    private void SortFromBelow()
    {
        for (int index = 1; index < fromBelow.Count; index++)
        {
            ShownCard card = fromBelow[index];
            int place = index;

            while (place > 0 && IsAbove(fromBelow[place - 1], card))
            {
                fromBelow[place] = fromBelow[place - 1];
                place--;
            }

            fromBelow[place] = card;
        }
    }

    private static bool IsAbove(ShownCard card, ShownCard other)
    {
        (int rank, int otherRank) = (FindRank(card), FindRank(other));
        return rank == otherRank ? card.Pose.Position.Y > other.Pose.Position.Y : rank > otherRank;
    }

    private static int FindRank(ShownCard card)
    {
        return card.IsCarried ? 2 : card.IsFlying && !card.IsWaiting ? 1 : 0;
    }
}
