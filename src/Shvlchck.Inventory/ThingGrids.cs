// 270101_code
// 270101_documentation
namespace Shvlchck.Inventory;

/// <summary>
/// Grids of squares with things in them, and everything that can be done with these. It knows no pictures, and not what a thing does. A move happens
/// completely or not at all, and nothing is ever lost or doubled.
/// </summary>
/// <remarks>Only <see cref="List"/>, <see cref="Restore"/> and <see cref="Sort"/> make garbage, so things can be picked up while playing.</remarks>
public sealed class ThingGrids
{
    private readonly IReadOnlyDictionary<string, ThingRule> things;
    private readonly ThingGridRule[] grids;
    private readonly ThingStack[][] squares;

    /// <summary>Makes empty grids.</summary>
    /// <param name="things">All things that there are, by their names.</param>
    /// <param name="grids">The grids. Each needs a name of its own.</param>
    /// <exception cref="ArgumentException">Thrown when two grids have the same name.</exception>
    public ThingGrids(IReadOnlyDictionary<string, ThingRule> things, IReadOnlyList<ThingGridRule> grids)
    {
        ArgumentNullException.ThrowIfNull(things);
        ArgumentNullException.ThrowIfNull(grids);

        if (grids.Select(grid => grid.Name).Distinct().Count() != grids.Count)
        {
            throw new ArgumentException("Two grids have the same name, so a saved game could not tell them apart.", nameof(grids));
        }

        this.things = things;
        this.grids = [.. grids];
        squares = [.. grids.Select(grid => new ThingStack[grid.Squares.Count])];
    }

    /// <summary>Gets the grids, in the order of their numbers.</summary>
    public IReadOnlyList<ThingGridRule> Grids => grids;

    /// <summary>Gets a number that goes up with every change, so that others notice when to look again.</summary>
    public int ChangeCount { get; private set; }

    /// <summary>
    /// Gets or sets a question that the game answers before something goes from one grid to another, such as whether somebody can pay for it in a shop.
    /// Null allows everything. It is asked for both things when two change places, and never for a move inside one grid.
    /// </summary>
    /// <remarks>It only answers. Take the price after a move with the answer <see cref="MoveAnswer.Done"/>.</remarks>
    public Func<ThingMove, bool>? Allows { get; set; }

    /// <summary>Gets what lies in a square. Look at <see cref="ThingStack.IsEmpty"/> first.</summary>
    /// <param name="place">The square.</param>
    public ThingStack this[SquarePlace place] => squares[place.Grid][place.Square];

    /// <summary>Gives everything in a grid, square by square. Do not keep it beyond the next change.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <returns>Its squares.</returns>
    public ReadOnlySpan<ThingStack> GetSquares(int grid)
    {
        return squares[grid];
    }

    /// <summary>Gives what the rules know about a thing.</summary>
    /// <param name="thing">Its name.</param>
    /// <returns>The rule.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such thing.</exception>
    public ThingRule GetRule(string thing)
    {
        return things.TryGetValue(thing, out ThingRule? rule) ? rule : throw new ArgumentException($"There is no thing '{thing}'.", nameof(thing));
    }

    /// <summary>Counts how many of a thing are in a grid, whatever variant they are.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <param name="thing">The name of the thing.</param>
    /// <returns>How many there are.</returns>
    public int Count(int grid, string thing)
    {
        int count = 0;

        foreach (ref readonly ThingStack stack in squares[grid].AsSpan())
        {
            count += !stack.IsEmpty && stack.Thing == thing ? stack.Count : 0;
        }

        return count;
    }

    /// <summary>Finds the first square of a grid with a thing in it, or null.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <param name="thing">The name of the thing.</param>
    /// <returns>The square, or null when the thing is not in the grid.</returns>
    public SquarePlace? Find(int grid, string thing)
    {
        for (int square = 0; square < squares[grid].Length; square++)
        {
            if (!squares[grid][square].IsEmpty && squares[grid][square].Thing == thing)
            {
                return new SquarePlace(grid, square);
            }
        }

        return null;
    }

    /// <summary>Says what <see cref="Move"/> would answer, and changes nothing.</summary>
    /// <param name="from">The square from which it goes.</param>
    /// <param name="to">The square to which it goes.</param>
    /// <returns>Whether it happens, or why not.</returns>
    public MoveAnswer CheckMove(SquarePlace from, SquarePlace to)
    {
        ThingStack moved = this[from];
        ThingStack other = this[to];

        if (moved.IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        if (from == to)
        {
            return MoveAnswer.SamePlace;
        }

        if (!Accepts(to, moved))
        {
            return MoveAnswer.NotAccepted;
        }

        if (other.IsEmpty)
        {
            return IsNeeded(from) ? MoveAnswer.IsNeeded : AskGame(moved, from.Grid, to.Grid);
        }

        if (!moved.IsLike(other))
        {
            return !Accepts(from, other) ? MoveAnswer.CannotChangePlaces
                : AskGame(moved, from.Grid, to.Grid) != MoveAnswer.Done ? MoveAnswer.NotAllowed
                : AskGame(other, to.Grid, from.Grid);
        }

        int room = GetRule(moved.Thing).MostInSquare - other.Count;
        return room <= 0 ? MoveAnswer.SquareIsFull
            : room >= moved.Count && IsNeeded(from) ? MoveAnswer.IsNeeded
            : AskGame(moved with { Count = Math.Min(room, moved.Count) }, from.Grid, to.Grid);
    }

    /// <summary>
    /// Moves everything from one square to another. Two different things change places. Two of the same are put together: the other square gets full, and
    /// what does not fit stays where it was.
    /// </summary>
    /// <param name="from">The square from which it goes.</param>
    /// <param name="to">The square to which it goes.</param>
    /// <returns>Whether it happens, or why not.</returns>
    public MoveAnswer Move(SquarePlace from, SquarePlace to)
    {
        MoveAnswer answer = CheckMove(from, to);

        if (answer != MoveAnswer.Done)
        {
            return answer;
        }

        ThingStack moved = this[from];
        ThingStack other = this[to];

        if (!other.IsEmpty && moved.IsLike(other))
        {
            int count = Math.Min(GetRule(moved.Thing).MostInSquare - other.Count, moved.Count);
            Set(to, other with { Count = other.Count + count });
            Set(from, moved with { Count = moved.Count - count });
        }
        else
        {
            Set(to, moved);
            Set(from, other);
        }

        return MoveAnswer.Done;
    }

    /// <summary>
    /// Sends everything in a square to another grid: first to others of the same, then into empty squares. Where the squares are for certain kinds and all
    /// that would accept it are taken, it changes places with the first of them, such as new boots with old ones. It never sends only a part, which
    /// <see cref="Move"/> does.
    /// </summary>
    /// <param name="from">The square from which it goes.</param>
    /// <param name="grid">The number of the grid to which it goes.</param>
    /// <returns>Whether it happened, or why not.</returns>
    public MoveAnswer Send(SquarePlace from, int grid)
    {
        ThingStack sent = this[from];

        if (sent.IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        if (from.Grid == grid)
        {
            return MoveAnswer.SamePlace;
        }

        if (CountRoom(grid, sent) >= sent.Count)
        {
            if (IsNeeded(from))
            {
                return MoveAnswer.IsNeeded;
            }

            if (AskGame(sent, from.Grid, grid) != MoveAnswer.Done)
            {
                return MoveAnswer.NotAllowed;
            }

            Set(from, default);
            PutIn(grid, sent);
            return MoveAnswer.Done;
        }

        if (FindAccepting(grid, sent) is not int square)
        {
            return MoveAnswer.NotAccepted;
        }

        // Two of the same do not change places. A move would put them together as far as they fit, and leave the others behind.
        SquarePlace to = new(grid, square);
        return grids[grid].Squares[square].Accepts is null || this[to].IsLike(sent) ? MoveAnswer.NoRoom : Move(from, to);
    }

    /// <summary>Puts half of what is in a square into the first empty square of the same grid. Of an odd number, the larger half stays.</summary>
    /// <param name="place">The square.</param>
    /// <returns>Whether it happened, or why not.</returns>
    public MoveAnswer Halve(SquarePlace place)
    {
        ThingStack whole = this[place];

        if (whole.IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        if (whole.Count < 2)
        {
            return MoveAnswer.TooFew;
        }

        for (int square = 0; square < squares[place.Grid].Length; square++)
        {
            SquarePlace empty = new(place.Grid, square);

            if (this[empty].IsEmpty && Accepts(empty, whole))
            {
                Set(empty, whole with { Count = whole.Count / 2 });
                Set(place, whole with { Count = whole.Count - (whole.Count / 2) });
                return MoveAnswer.Done;
            }
        }

        return MoveAnswer.NoRoom;
    }

    /// <summary>Puts everything in a grid together and in order, with the empty squares at the end.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <returns>Whether it happened, or why not.</returns>
    public MoveAnswer Sort(int grid)
    {
        if (grids[grid].Squares.Any(square => square.Accepts is not null || square.IsNeeded))
        {
            return MoveAnswer.CannotBeSorted;
        }

        var kinds = squares[grid]
            .Where(stack => !stack.IsEmpty)
            .GroupBy(stack => (stack.Thing, stack.Variant))
            .OrderBy(kind => GetRule(kind.Key.Thing).Order)
            .ThenBy(kind => kind.Key.Thing, StringComparer.Ordinal)
            .ThenBy(kind => kind.Key.Variant, StringComparer.Ordinal)
            .Select(kind => new ThingStack(kind.Key.Thing, kind.Sum(stack => stack.Count), kind.Key.Variant))
            .ToArray();
        Array.Clear(squares[grid]);
        ChangeCount++;

        foreach (ThingStack kind in kinds)
        {
            PutIn(grid, kind);
        }

        return MoveAnswer.Done;
    }

    /// <summary>Puts something new into a grid, such as what somebody picks up.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <param name="stack">What to put in, and how many of it.</param>
    /// <returns>Whether it is in now. If not all of it fits, nothing is.</returns>
    public MoveAnswer Add(int grid, in ThingStack stack)
    {
        if (stack.IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        if (CountRoom(grid, stack) < stack.Count)
        {
            return FindAccepting(grid, stack) is null ? MoveAnswer.NotAccepted : MoveAnswer.NoRoom;
        }

        PutIn(grid, stack);
        return MoveAnswer.Done;
    }

    /// <summary>Takes everything out of a square, such as to put it on the ground.</summary>
    /// <param name="place">The square.</param>
    /// <param name="taken">What was in it, when the answer is that it happened.</param>
    /// <returns>Whether it happened, or why not.</returns>
    public MoveAnswer Take(SquarePlace place, out ThingStack taken)
    {
        taken = default;

        if (this[place].IsEmpty)
        {
            return MoveAnswer.NothingThere;
        }

        if (IsNeeded(place))
        {
            return MoveAnswer.IsNeeded;
        }

        taken = this[place];
        Set(place, default);
        return MoveAnswer.Done;
    }

    /// <summary>
    /// Uses up or pays with things of a grid. The last squares are emptied first. One stays in each square that must not become empty, and cannot be paid
    /// with.
    /// </summary>
    /// <param name="grid">The number of the grid.</param>
    /// <param name="thing">The name of the thing.</param>
    /// <param name="count">How many to take.</param>
    /// <returns>Whether that many could be taken, or why not. If not, nothing changes.</returns>
    public MoveAnswer Remove(int grid, string thing, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        if (Count(grid, thing) < count)
        {
            return MoveAnswer.TooFew;
        }

        if (CountRemovable(grid, thing) < count)
        {
            return MoveAnswer.IsNeeded;
        }

        for (int square = squares[grid].Length - 1; square >= 0 && count > 0; square--)
        {
            SquarePlace place = new(grid, square);
            int taken = Math.Min(CountRemovable(place, thing), count);

            if (taken > 0)
            {
                Set(place, this[place] with { Count = this[place].Count - taken });
                count -= taken;
            }
        }

        return MoveAnswer.Done;
    }

    /// <summary>Counts how many of something would still fit into a grid.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <param name="stack">What it is. How many there are does not matter.</param>
    /// <returns>How many.</returns>
    public int CountRoom(int grid, in ThingStack stack)
    {
        int most = GetRule(stack.Thing).MostInSquare;
        int room = 0;

        for (int square = 0; square < squares[grid].Length; square++)
        {
            ThingStack there = squares[grid][square];

            if (Accepts(new SquarePlace(grid, square), stack))
            {
                room += there.IsEmpty ? most : there.IsLike(stack) ? most - there.Count : 0;
            }
        }

        return room;
    }

    /// <summary>Lists everything, for a saved game.</summary>
    /// <returns>What lies in every square that is not empty.</returns>
    public IReadOnlyList<PlacedThing> List()
    {
        return
        [
            .. from grid in Enumerable.Range(0, grids.Length)
               from square in Enumerable.Range(0, squares[grid].Length)
               where !squares[grid][square].IsEmpty
               select new PlacedThing(grids[grid].Name, square, squares[grid][square]),
        ];
    }

    /// <summary>
    /// Puts everything where it was, in place of what is here now. The rules can have changed since it was saved. What does not fit into its square any more
    /// goes into another one of its grid, and then into the other grids, but only into those that accept everything in every square. So nothing is put on
    /// by itself, also when the place for it is free.
    /// </summary>
    /// <param name="list">What <see cref="List"/> gave.</param>
    /// <returns>What does not exist any more, or found no place. It is in no grid now, so decide what happens to it, or it is lost.</returns>
    public IReadOnlyList<PlacedThing> Restore(IEnumerable<PlacedThing> list)
    {
        ArgumentNullException.ThrowIfNull(list);

        foreach (ThingStack[] grid in squares)
        {
            Array.Clear(grid);
        }

        ChangeCount++;
        List<PlacedThing> later = [];
        List<PlacedThing> left = [];

        foreach (PlacedThing placed in list)
        {
            if (!things.TryGetValue(placed.Stack.Thing, out ThingRule? rule) || placed.Stack.IsEmpty)
            {
                left.Add(placed);
                continue;
            }

            int grid = Array.FindIndex(grids, grid => grid.Name == placed.Grid);
            SquarePlace place = new(grid, placed.Square);
            bool isThere = grid >= 0 && placed.Square >= 0 && placed.Square < squares[grid].Length;

            if (isThere && this[place].IsEmpty && Accepts(place, placed.Stack) && placed.Stack.Count <= rule.MostInSquare)
            {
                Set(place, placed.Stack);
            }
            else
            {
                later.Add(placed);
            }
        }

        foreach (PlacedThing placed in later)
        {
            int count = PutAnywhere(placed);

            if (count > 0)
            {
                left.Add(placed with { Stack = placed.Stack with { Count = count } });
            }
        }

        return left;
    }

    /// <summary>Puts as many as fit into the grid in which they were, and then into the others that accept everything.</summary>
    /// <returns>How many found no place.</returns>
    private int PutAnywhere(PlacedThing placed)
    {
        int left = placed.Stack.Count;

        foreach (int grid in Enumerable.Range(0, grids.Length).OrderBy(grid => grids[grid].Name == placed.Grid ? 0 : 1))
        {
            int count = Math.Min(CountRoom(grid, placed.Stack), left);

            // What was in a chest is not put on by itself.
            if (count > 0 && (grids[grid].Name == placed.Grid || grids[grid].Squares.All(square => square.Accepts is null)))
            {
                PutIn(grid, placed.Stack with { Count = count });
                left -= count;
            }
        }

        return left;
    }

    /// <summary>Puts something in for which there is room: first to others of the same, then into empty squares.</summary>
    private void PutIn(int grid, ThingStack stack)
    {
        int most = GetRule(stack.Thing).MostInSquare;
        int left = PutInto(grid, stack, stack.Count, most, intoEmpty: false);
        left = PutInto(grid, stack, left, most, intoEmpty: true);

        if (left > 0)
        {
            throw new InvalidOperationException($"{left} of '{stack.Thing}' did not fit, although there was room.");
        }
    }

    private int PutInto(int grid, in ThingStack stack, int left, int most, bool intoEmpty)
    {
        for (int square = 0; square < squares[grid].Length && left > 0; square++)
        {
            SquarePlace place = new(grid, square);
            ThingStack there = this[place];

            if (there.IsEmpty == intoEmpty && (intoEmpty || there.IsLike(stack)) && Accepts(place, stack))
            {
                int before = intoEmpty ? 0 : there.Count;
                int count = Math.Clamp(most - before, 0, left);
                Set(place, stack with { Count = before + count });
                left -= count;
            }
        }

        return left;
    }

    /// <summary>Finds the first square of a grid that is for such a thing, whether something lies in it or not.</summary>
    private int? FindAccepting(int grid, in ThingStack stack)
    {
        for (int square = 0; square < squares[grid].Length; square++)
        {
            if (Accepts(new SquarePlace(grid, square), stack))
            {
                return square;
            }
        }

        return null;
    }

    /// <summary>Counts how many of a thing can be taken out of a grid without emptying a square that is needed.</summary>
    private int CountRemovable(int grid, string thing)
    {
        int count = 0;

        for (int square = 0; square < squares[grid].Length; square++)
        {
            count += CountRemovable(new SquarePlace(grid, square), thing);
        }

        return count;
    }

    private int CountRemovable(SquarePlace place, string thing)
    {
        ThingStack stack = this[place];
        return stack.IsEmpty || stack.Thing != thing ? 0 : IsNeeded(place) ? stack.Count - 1 : stack.Count;
    }

    private MoveAnswer AskGame(in ThingStack stack, int from, int to)
    {
        return from == to || Allows is null || Allows(new ThingMove(stack, from, to)) ? MoveAnswer.Done : MoveAnswer.NotAllowed;
    }

    private bool Accepts(SquarePlace place, in ThingStack stack)
    {
        IReadOnlyList<string>? kinds = grids[place.Grid].Squares[place.Square].Accepts;

        if (kinds is null)
        {
            return true;
        }

        string kind = GetRule(stack.Thing).Kind;

        // A loop and not a method of the list, because this is asked in every step while somebody drags.
        for (int index = 0; index < kinds.Count; index++)
        {
            if (kinds[index] == kind)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsNeeded(SquarePlace place)
    {
        return grids[place.Grid].Squares[place.Square].IsNeeded;
    }

    private void Set(SquarePlace place, ThingStack stack)
    {
        squares[place.Grid][place.Square] = stack.IsEmpty ? default : stack;
        ChangeCount++;
    }
}
