// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Inventory;

namespace Shvlchck.InventoryViews;

/// <summary>
/// A page with grids of things, such as a bag beside a chest, for keys, mouse and gamepad. It never draws, so it can be tried without a window.
/// <see cref="InventoryPainter"/> draws it. A thing is named by its square, because two stacks can be of the same thing.
/// </summary>
/// <remarks>A step in which nothing changes makes no garbage.</remarks>
public sealed class InventoryPage : IDragMap<SquarePlace, SquarePlace>
{
    private readonly IInventoryGame game;
    private readonly DragAndDrop<SquarePlace, SquarePlace> drag;
    private readonly SquarePlace[] places;
    private readonly bool[] areOpen;
    private readonly List<SquarePlace> things = [];
    private int thingsListedAt = -1;

    /// <summary>Opens the page.</summary>
    /// <param name="grids">The grids with the things. The page shows those that the look has a place for.</param>
    /// <param name="look">Where everything is on the page, and its texts.</param>
    /// <param name="game">Says what things do, and which grids are open.</param>
    public InventoryPage(ThingGrids grids, InventoryLookFile look, IInventoryGame game)
    {
        ArgumentNullException.ThrowIfNull(grids);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(game);
        Grids = grids;
        Look = look;
        this.game = game;
        drag = new DragAndDrop<SquarePlace, SquarePlace>(new DragSettings { ClickDistance = look.ClickDistance });
        ShownGrids = [.. Enumerable.Range(0, grids.Grids.Count).Where(grid => look.Layouts[0].Grids.ContainsKey(grids.Grids[grid].Name))];
        areOpen = [.. Enumerable.Range(0, grids.Grids.Count).Select(grid => ShownGrids.Contains(grid) && game.IsOpen(grid))];
        places =
        [
            .. from grid in ShownGrids
               where areOpen[grid]
               from square in Enumerable.Range(0, grids.Grids[grid].Squares.Count)
               select new SquarePlace(grid, square),
        ];
        ListThings();
    }

    /// <summary>Gets the grids with the things.</summary>
    public ThingGrids Grids { get; }

    /// <summary>Gets how the page looks.</summary>
    public InventoryLookFile Look { get; }

    /// <summary>Gets the numbers of the grids that show, also of those that are not open.</summary>
    public IReadOnlyList<int> ShownGrids { get; }

    /// <summary>Gets the square whose thing is carried, or null.</summary>
    public SquarePlace? Carried => drag.Carried;

    /// <summary>Gets whether the carried thing is drawn below the mouse, and not at its new square.</summary>
    public bool FollowsMouse => drag.Carried is not null && drag.Kind != DragKind.Keys;

    /// <summary>Gets the square to which the carried thing would go, or null.</summary>
    public SquarePlace? Goal => drag.Carried is null ? null : drag.Place;

    /// <summary>Gets whether that square accepts it.</summary>
    public bool IsGoalAccepted => drag.IsAccepted;

    /// <summary>Gets the square that the mouse or the keys mean while nothing is carried, also an empty one.</summary>
    public SquarePlace? Chosen => drag.Pointed ?? drag.KeyPlace;

    /// <summary>Gets the square about whose thing the page tells, or null.</summary>
    public SquarePlace? Told => (drag.Carried ?? Chosen) is SquarePlace place && !Grids[place].IsEmpty ? place : null;

    /// <summary>Gets the button below the mouse, by its number in the file, or null.</summary>
    public int? PointedButton { get; private set; }

    /// <summary>Gets what the page says about the last thing that the player did, or null.</summary>
    public string? Message { get; private set; }

    /// <summary>Gets what happened in the last step.</summary>
    public InventoryDeed Deed { get; private set; }

    /// <inheritdoc/>
    public IReadOnlyList<SquarePlace> Things => things;

    /// <inheritdoc/>
    public IReadOnlyList<SquarePlace> Places => places;

    /// <summary>Finds out whether things can go into a grid and out of it.</summary>
    /// <param name="grid">The number of the grid.</param>
    /// <returns>Whether it is open.</returns>
    public bool IsOpen(int grid)
    {
        return areOpen[grid];
    }

    /// <summary>Plays one step.</summary>
    /// <param name="input">What the player does.</param>
    /// <returns>Whether the player leaves the page.</returns>
    public bool Step(in InventoryInput input)
    {
        Deed = InventoryDeed.None;
        ListThings();
        PointedButton = FindButton(input.Drag);
        InventoryCommand? command = input.Command;
        DragInput dragInput = input.Drag;

        if (PointedButton is int button)
        {
            // Letting go over a button does the same as clicking on it, so a thing can be dragged onto one.
            bool isDraggedHere = dragInput.IsGrabReleased && drag is { Carried: not null, Kind: DragKind.Held, FollowsMouse: true };
            command = dragInput.IsGrabPressed || isDraggedHere ? Look.Buttons[button].Command : command;
            dragInput = dragInput with { IsGrabPressed = false };
        }

        if (input.IsUsingAtMouse && input.Drag.MousePosition is Vector2 mouse && FindThing(mouse, input.Drag.ScreenSize) is SquarePlace below)
        {
            drag.Interrupt();
            Do(InventoryCommand.Use, below);
        }
        else if (command is InventoryCommand wanted)
        {
            SquarePlace? place = Told;
            drag.Interrupt();

            if (wanted == InventoryCommand.Close)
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

        ListThings();
        return false;
    }

    /// <inheritdoc/>
    public SquarePlace? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return FindPlace(mouse, screen) is SquarePlace place && !Grids[place].IsEmpty ? place : null;
    }

    /// <inheritdoc/>
    public SquarePlace? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        InventoryLayout layout = InventoryLayout.Choose(Look, screen);

        foreach (SquarePlace place in places)
        {
            if (layout.IsOver(InventoryLayout.GetSquare(layout.Look, NameOf(place), place.Square), mouse, layout.Look.Gap / 2f))
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>Finds out whether a carried thing can go to a square. Its own square accepts it too, which puts it back.</summary>
    /// <param name="thing">The square from which it comes.</param>
    /// <param name="place">The square to which it would go.</param>
    /// <returns>Whether it can.</returns>
    public bool CanDrop(SquarePlace thing, SquarePlace place)
    {
        return thing == place || Grids.CheckMove(thing, place) == MoveAnswer.Done;
    }

    /// <inheritdoc/>
    public SquarePlace? GetThingAt(SquarePlace place)
    {
        return Grids[place].IsEmpty ? null : place;
    }

    /// <inheritdoc/>
    public Vector2 GetMiddle(SquarePlace place, ScreenSize screen)
    {
        InventoryLayout layout = InventoryLayout.Choose(Look, screen);
        return layout.Fit.ToScreen(InventoryLayout.GetSquare(layout.Look, NameOf(place), place.Square).Center);
    }

    /// <summary>Gives the middle of a button, such as for a test that clicks it.</summary>
    /// <param name="command">What the button does.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>Where it is on the picture, in pixels.</returns>
    /// <exception cref="ArgumentException">Thrown when the page has no button for this.</exception>
    public Vector2 GetMiddle(InventoryCommand command, ScreenSize screen)
    {
        InventoryLayout layout = InventoryLayout.Choose(Look, screen);

        for (int button = 0; button < Look.Buttons.Count; button++)
        {
            if (Look.Buttons[button].Command == command)
            {
                return layout.Fit.ToScreen(InventoryLayout.GetButton(layout.Look, button).Center);
            }
        }

        throw new ArgumentException($"The page has no button for {command}.", nameof(command));
    }

    /// <summary>Tells tests and tools what shows.</summary>
    /// <param name="state">Where to write it.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("bagOpenGrids", string.Join(", ", ShownGrids.Where(IsOpen).Select(grid => Grids.Grids[grid].Name)));
        state.Add("bagChosen", Describe(Chosen));
        state.Add("bagCarried", Describe(Carried));
        state.Add("bagGoal", Describe(Goal));
        state.Add("bagMessage", Message);
    }

    private string Describe(SquarePlace? square)
    {
        return square is SquarePlace place ? $"{NameOf(place)} {place.Square}: {Grids[place].Count} {Grids[place].Thing}".TrimEnd() : "none";
    }

    private string NameOf(SquarePlace place)
    {
        return Grids.Grids[place.Grid].Name;
    }

    private void Carry(in DragInput input)
    {
        DragResult<SquarePlace, SquarePlace> result = drag.Step(input, this);

        if (result is { End: DragEnd.Dropped or DragEnd.Refused, Thing: SquarePlace from, Place: SquarePlace to })
        {
            if (from == to)
            {
                Message = null;
            }
            else
            {
                Tell(Grids.Move(from, to));
            }
        }
        else if (drag is { Carried: SquarePlace carried, Place: SquarePlace goal, IsAccepted: false })
        {
            // Nothing happened yet, but the player can already read why it will not.
            Message = Look.GetText(Grids.CheckMove(carried, goal));
        }
        else if (drag.Carried is not null)
        {
            Message = null;
        }
    }

    private void Do(InventoryCommand command, SquarePlace? chosen)
    {
        if (command == InventoryCommand.Sort)
        {
            Tell(Sort());
        }
        else if (chosen is not SquarePlace place)
        {
            Tell(MoveAnswer.NothingThere);
        }
        else if (command == InventoryCommand.Halve)
        {
            Tell(Grids.Halve(place));
        }
        else if (command == InventoryCommand.Send)
        {
            Send(place);
        }
        else
        {
            Tell(command == InventoryCommand.Use ? game.Use(place) : game.PutDown(place));
        }
    }

    /// <summary>Sorts every open grid that can be sorted.</summary>
    private MoveAnswer Sort()
    {
        MoveAnswer answer = MoveAnswer.CannotBeSorted;

        foreach (int grid in ShownGrids.Where(IsOpen))
        {
            answer = Grids.Sort(grid) == MoveAnswer.Done ? MoveAnswer.Done : answer;
        }

        return answer;
    }

    private void Send(SquarePlace place)
    {
        int goal = game.FindGoal(place);

        if (IsOpen(goal))
        {
            Tell(Grids.Send(place, goal));
        }
        else
        {
            string? why = null;
            _ = Look.Closed?.TryGetValue(Grids.Grids[goal].Name, out why);
            Tell(why is null ? InventoryReply.From(MoveAnswer.NotAllowed) : InventoryReply.Refuse(why));
        }
    }

    private void Tell(MoveAnswer answer)
    {
        Tell(InventoryReply.From(answer));
    }

    private void Tell(InventoryReply reply)
    {
        Deed = reply.Deed;
        Message = reply.Message ?? (reply.Answer is MoveAnswer refused and not MoveAnswer.Done ? Look.GetText(refused) : null);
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

        InventoryLayout layout = InventoryLayout.Choose(Look, input.ScreenSize);

        for (int button = 0; button < Look.Buttons.Count; button++)
        {
            if (layout.IsOver(InventoryLayout.GetButton(layout.Look, button), mouse))
            {
                return button;
            }
        }

        return null;
    }
}
