// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Inventory;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>What the page has just done, for a sound.</summary>
internal enum BagDeed
{
    None,
    Moved,
    Refused,
    Ate,
}

/// <summary>
/// The page with the bag, the storage chest and what she wears, for keys, mouse and gamepad. It never draws. A thing is named by its square, because
/// two stacks can be of the same thing.
/// </summary>
internal sealed class BagPage : IDragMap<SquarePlace, SquarePlace>
{
    private readonly IBagHolder run;
    private readonly BagLookFile look;
    private readonly DragAndDrop<SquarePlace, SquarePlace> drag;
    private readonly SquarePlace[] places;
    private readonly List<SquarePlace> things = [];
    private readonly ThingStack[] wornBefore;
    private int thingsListedAt = -1;

    /// <param name="run">Whoever holds what she has.</param>
    /// <param name="look">Where everything is on the page, and its texts.</param>
    public BagPage(IBagHolder run, BagLookFile look)
    {
        this.run = run;
        this.look = look;
        drag = new DragAndDrop<SquarePlace, SquarePlace>(new DragSettings { ClickDistance = look.ClickDistance });
        places =
        [
            .. from grid in Enumerable.Range(0, Grids.Grids.Count)
               where grid != Belongings.Chest || IsChestOpen
               from square in Enumerable.Range(0, Grids.Grids[grid].Squares.Count)
               select new SquarePlace(grid, square),
        ];
        wornBefore = Grids.GetSquares(Belongings.Worn).ToArray();
        ListThings();
    }

    public Belongings Belongings => run.Belongings;

    /// <summary>Whoever holds the things.</summary>
    public IBagHolder Holder => run;

    /// <summary>Whether things can go into the storage chest and out of it. It stands beside the well in the village.</summary>
    public bool IsChestOpen => run.IsChestHere;

    /// <summary>The square whose thing is carried, or null.</summary>
    public SquarePlace? Carried => drag.Carried;

    /// <summary>Whether the carried thing is drawn below the mouse, and not at its new square.</summary>
    public bool FollowsMouse => drag.Carried is not null && drag.Kind != DragKind.Keys;

    /// <summary>The square to which the carried thing would go, or null.</summary>
    public SquarePlace? Goal => drag.Carried is null ? null : drag.Place;

    /// <summary>Whether that square accepts it.</summary>
    public bool IsGoalAccepted => drag.IsAccepted;

    /// <summary>The square that the mouse or the keys mean while nothing is carried, also an empty one.</summary>
    public SquarePlace? Chosen => drag.Pointed ?? drag.KeyPlace;

    /// <summary>The square about whose thing the page tells, or null.</summary>
    public SquarePlace? Told => (drag.Carried ?? Chosen) is SquarePlace place && !Grids[place].IsEmpty ? place : null;

    /// <summary>The button below the mouse, by its number in the file, or null.</summary>
    public int? PointedButton { get; private set; }

    /// <summary>What the page says about the last thing that the player did, or null.</summary>
    public string? Message { get; private set; }

    /// <summary>What happened in the last step.</summary>
    public BagDeed Deed { get; private set; }

    public IReadOnlyList<SquarePlace> Things => things;

    public IReadOnlyList<SquarePlace> Places => places;

    private ThingGrids Grids => run.Belongings.Grids;

    /// <summary>Plays one step.</summary>
    /// <returns>Whether the player leaves the page.</returns>
    public bool Step(in BagInput input)
    {
        Deed = BagDeed.None;
        ListThings();
        PointedButton = FindButton(input.Drag);
        BagCommand? command = input.Command;
        DragInput dragInput = input.Drag;

        if (PointedButton is int button)
        {
            // Letting go over a button does the same as clicking on it, so a thing can be dragged onto one.
            bool isDraggedHere = dragInput.IsGrabReleased && drag is { Carried: not null, Kind: DragKind.Held, FollowsMouse: true };
            command = dragInput.IsGrabPressed || isDraggedHere ? look.Buttons[button].Command : command;
            dragInput = dragInput with { IsGrabPressed = false };
        }

        if (input.IsUsingAtMouse && input.Drag.MousePosition is Vector2 mouse && FindThing(mouse, input.Drag.ScreenSize) is SquarePlace below)
        {
            drag.Interrupt();
            Do(BagCommand.Use, below);
        }
        else if (command is BagCommand wanted)
        {
            SquarePlace? place = Told;
            drag.Interrupt();

            if (wanted == BagCommand.Close)
            {
                return true;
            }

            Do(wanted, place);
        }
        else if (dragInput.IsBackPressed && drag.Carried is null)
        {
            return true;
        }
        else
        {
            Carry(dragInput);
        }

        CountWorn();
        ListThings();
        return false;
    }

    public SquarePlace? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return FindPlace(mouse, screen) is SquarePlace place && !Grids[place].IsEmpty ? place : null;
    }

    public SquarePlace? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        BagLayout layout = BagLayout.Choose(look, screen);

        foreach (SquarePlace place in places)
        {
            if (layout.IsOver(layout.GetSquare(place), mouse, layout.Look.Gap / 2f))
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>Its own square accepts a thing too, which puts it back.</summary>
    public bool CanDrop(SquarePlace thing, SquarePlace place)
    {
        return thing == place || Grids.CheckMove(thing, place) == MoveAnswer.Done;
    }

    public SquarePlace? GetThingAt(SquarePlace place)
    {
        return Grids[place].IsEmpty ? null : place;
    }

    public Vector2 GetMiddle(SquarePlace place, ScreenSize screen)
    {
        BagLayout layout = BagLayout.Choose(look, screen);
        return layout.Fit.ToScreen(layout.GetSquare(place).Center);
    }

    /// <summary>Tells tests and tools what shows.</summary>
    public void ReportState(GameState state)
    {
        state.Add("isChestOpen", IsChestOpen);
        state.Add("bagChosen", Describe(Chosen));
        state.Add("bagCarried", Describe(Carried));
        state.Add("bagGoal", Describe(Goal));
        state.Add("bagMessage", Message);
    }

    private string Describe(SquarePlace? square)
    {
        return square is SquarePlace place ? $"{Grids.Grids[place.Grid].Name} {place.Square}: {Grids[place].Count} {Grids[place].Thing}".TrimEnd() : "none";
    }

    private void Carry(in DragInput input)
    {
        DragResult<SquarePlace, SquarePlace> result = drag.Step(input, this);

        if (result is { End: DragEnd.Dropped or DragEnd.Refused, Thing: SquarePlace from, Place: SquarePlace to })
        {
            Answer(from == to ? null : Grids.Move(from, to));
        }
        else if (drag is { Carried: SquarePlace carried, Place: SquarePlace goal, IsAccepted: false })
        {
            // Nothing happened yet, but the player can already read why it will not.
            Message = look.GetText(Grids.CheckMove(carried, goal));
        }
        else if (drag.Carried is not null)
        {
            Message = null;
        }
    }

    private void Do(BagCommand command, SquarePlace? chosen)
    {
        if (command == BagCommand.Sort)
        {
            Grids.Sort(Belongings.Bag);
            Answer(IsChestOpen ? Grids.Sort(Belongings.Chest) : MoveAnswer.Done);
            return;
        }

        if (chosen is not SquarePlace place)
        {
            Answer(MoveAnswer.NothingThere);
            return;
        }

        switch (command)
        {
            case BagCommand.Use:
                Use(place);
                break;

            case BagCommand.Halve:
                Answer(Grids.Halve(place));
                break;

            case BagCommand.Send:
                Send(place);
                break;

            case BagCommand.PutDown:
                if (!run.CanPutDown)
                {
                    Deed = BagDeed.Refused;
                    Message = look.Texts.NotHere;
                    break;
                }

                Answer(run.PutDown(place));
                Message = Deed == BagDeed.Moved ? look.Texts.PutDown : Message;
                break;
        }
    }

    private void Use(SquarePlace place)
    {
        string thing = Grids[place].Thing;

        if (place.Grid == Belongings.Worn)
        {
            Answer(Grids.Send(place, Belongings.Bag));
        }
        else if (Belongings.Rules.Wearables.Contains(thing))
        {
            Answer(Grids.Send(place, Belongings.Worn));
        }
        else if (thing == CarryingRules.Cake)
        {
            (bool ate, CarryingNews news) = run.TryEat();
            Deed = ate ? BagDeed.Ate : BagDeed.Refused;
            Message = CarryingWords.Fill(look.GetText(news.Kind), news, run.Belongings);
        }
        else
        {
            Deed = BagDeed.Refused;
            Message = look.Texts.NoUse;
        }
    }

    private void Send(SquarePlace place)
    {
        if (place.Grid == Belongings.Chest || (place.Grid == Belongings.Worn && !IsChestOpen))
        {
            Answer(Grids.Send(place, Belongings.Bag));
        }
        else if (IsChestOpen)
        {
            Answer(Grids.Send(place, Belongings.Chest));
        }
        else
        {
            Deed = BagDeed.Refused;
            Message = look.Texts.ChestIsShut;
        }
    }

    /// <param name="answer">What the rules said, or null when nothing was asked.</param>
    private void Answer(MoveAnswer? answer)
    {
        Message = answer is MoveAnswer refused and not MoveAnswer.Done ? look.GetText(refused) : null;
        Deed = answer switch
        {
            null => BagDeed.None,
            MoveAnswer.Done => BagDeed.Moved,
            _ => BagDeed.Refused,
        };
    }

    /// <summary>What she puts on counts at once.</summary>
    private void CountWorn()
    {
        ReadOnlySpan<ThingStack> worn = Grids.GetSquares(Belongings.Worn);

        if (!worn.SequenceEqual(wornBefore))
        {
            worn.CopyTo(wornBefore);
            run.CountWorn();
        }
    }

    private void ListThings()
    {
        if (thingsListedAt == Grids.ChangeCount)
        {
            return;
        }

        thingsListedAt = Grids.ChangeCount;
        things.Clear();
        things.AddRange(places.Where(place => !Grids[place].IsEmpty));
    }

    private int? FindButton(in DragInput input)
    {
        if (input.MousePosition is not Vector2 mouse)
        {
            return null;
        }

        BagLayout layout = BagLayout.Choose(look, input.ScreenSize);

        for (int button = 0; button < look.Buttons.Count; button++)
        {
            if (layout.IsOver(layout.GetButton(button), mouse))
            {
                return button;
            }
        }

        return null;
    }
}
