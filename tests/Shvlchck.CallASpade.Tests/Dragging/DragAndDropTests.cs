// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Dragging;

namespace Shvlchck.CallASpade.Tests.Dragging;

/// <summary>
/// Drags letters to numbered places on a flat screen, because dragging knows nothing about cards. Things are in the upper row, each 10
/// pixels wide, and places in the row from 50 to 60. The last place accepts nothing.
/// </summary>
public sealed class DragAndDropTests
{
    private const float ThingY = 5f;
    private const float PlaceY = 55f;
    private static readonly ScreenSize Screen = new(100, 100);
    private static readonly Vector2 Nowhere = new(95f, 90f);

    private readonly FlatTable table = new();
    private readonly DragAndDrop<char, int> drag = new(new DragSettings { ClickDistance = 0.03f });
    private Vector2? lastMouse;

    [Fact]
    public void AThingIsDroppedWhereTheButtonIsLetGo()
    {
        Assert.Equal(DragEnd.None, Grab(ThingAt(1)).End);
        Assert.Equal(('b', CarryKind.Held), (drag.Carried, drag.Kind));
        Assert.False(drag.FollowsMouse);

        Assert.Equal(DragEnd.None, Move(PlaceAt(0)).End);
        Assert.Equal((0, true, true), (drag.Place, drag.IsAccepted, drag.FollowsMouse));

        Assert.Equal(new DragResult<char, int>(DragEnd.Dropped, 'b', 0), LetGo(PlaceAt(0)));
        AssertNothingIsCarried();
    }

    [Fact]
    public void LettingGoElsewhereBringsItBack()
    {
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(new DragResult<char, int>(DragEnd.LetGoElsewhere, 'a', null), LetGo(Nowhere));
        AssertNothingIsCarried();
    }

    [Fact]
    public void APlaceThatDoesNotAcceptItBringsItBack()
    {
        Grab(ThingAt(0));
        Move(PlaceAt(FlatTable.ClosedPlace));
        Assert.Equal((FlatTable.ClosedPlace, false), (drag.Place, drag.IsAccepted));

        Assert.Equal(DragEnd.Refused, LetGo(PlaceAt(FlatTable.ClosedPlace)).End);
        AssertNothingIsCarried();
    }

    [Theory]
    [InlineData(-1f, 55f)]
    [InlineData(100f, 55f)]
    [InlineData(5f, -1f)]
    [InlineData(5f, 100f)]
    public void LeavingTheWindowBringsItBackAtOnce(float x, float y)
    {
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(DragEnd.LeftWindow, Move(new Vector2(x, y)).End);
        AssertNothingIsCarried();

        // The button is still down, but coming back with it picks up nothing.
        Move(ThingAt(0));
        Assert.Equal(DragEnd.None, LetGo(PlaceAt(0)).End);
    }

    [Fact]
    public void AnInterruptionBringsItBack()
    {
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(DragEnd.Interrupted, drag.Interrupt().End);
        AssertNothingIsCarried();
        Assert.Equal(DragEnd.None, drag.Interrupt().End);

        // The button is let go after the pause, above a place that would accept the thing.
        Assert.Equal(DragEnd.None, LetGo(PlaceAt(0)).End);
    }

    [Fact]
    public void GoingBackBringsItBack()
    {
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(DragEnd.TakenBack, Step(new DragInput { Mouse = PlaceAt(0), IsBackPressed = true }).End);
        AssertNothingIsCarried();
    }

    [Fact]
    public void AThingThatIsGoneIsNoLongerCarried()
    {
        Grab(ThingAt(0));
        table.Things.Remove('a');

        Assert.Equal(DragEnd.TakenBack, Move(PlaceAt(0)).End);
        AssertNothingIsCarried();
    }

    [Fact]
    public void AClickAndAnotherClickDoTheSameAsDragging()
    {
        Click(ThingAt(2));
        Assert.Equal(('c', CarryKind.Clicked, false), (drag.Carried, drag.Kind, drag.FollowsMouse));

        Move(PlaceAt(1));
        Assert.Equal((1, true), (drag.Place, drag.IsAccepted));

        Assert.Equal(new DragResult<char, int>(DragEnd.Dropped, 'c', 1), Grab(PlaceAt(1)));
    }

    [Fact]
    public void ASmallMovementIsStillAClick()
    {
        Grab(ThingAt(0));
        LetGo(ThingAt(0) + new Vector2(2f, 0f));
        Assert.Equal(CarryKind.Clicked, drag.Kind);
    }

    [Fact]
    public void ADragThatComesBackToItsBeginningIsNoClick()
    {
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(DragEnd.LetGoElsewhere, LetGo(ThingAt(0)).End);
    }

    [Fact]
    public void AfterAClickAnotherThingCanBeClickedOrTheSameOnePutBack()
    {
        Click(ThingAt(0));
        Click(ThingAt(1));
        Assert.Equal('b', drag.Carried);

        Grab(ThingAt(1));
        Assert.Equal(DragEnd.TakenBack, LetGo(ThingAt(1)).End);
        AssertNothingIsCarried();
    }

    [Fact]
    public void AfterAClickTheSameThingCanStillBeDragged()
    {
        Click(ThingAt(0));
        Grab(ThingAt(0));
        Move(PlaceAt(0));

        Assert.Equal(DragEnd.Dropped, LetGo(PlaceAt(0)).End);
    }

    [Theory]
    [InlineData(95f, 90f, (int)DragEnd.LetGoElsewhere)]
    [InlineData(25f, 55f, (int)DragEnd.Refused)]
    public void ASecondClickWithoutAPlaceBringsItBack(float x, float y, int end)
    {
        Click(ThingAt(0));

        Assert.Equal((DragEnd)end, Grab(new Vector2(x, y)).End);
        AssertNothingIsCarried();
    }

    [Fact]
    public void KeysPickUpAndDrop()
    {
        // The first key only shows where the keys are.
        Step(new DragInput { Steps = 1 });
        Assert.Equal('a', drag.Pointed);
        Step(new DragInput { Steps = 1 });
        Assert.Equal('b', drag.Pointed);
        Step(default);
        Assert.Equal('b', drag.Pointed);

        Step(new DragInput { IsChoosePressed = true });
        Assert.Equal(('b', CarryKind.Keys, 0, true), (drag.Carried, drag.Kind, drag.Place, drag.IsAccepted));
        Step(new DragInput { Steps = 1 });
        Assert.Equal(1, drag.Place);

        Assert.Equal(new DragResult<char, int>(DragEnd.Dropped, 'b', 1), Step(new DragInput { IsChoosePressed = true }));
    }

    [Fact]
    public void KeysGoAroundAndLeaveOutPlacesThatAcceptNothing()
    {
        Step(new DragInput { Steps = -1 });
        Step(new DragInput { Steps = -1 });
        Assert.Equal('c', drag.Pointed);
        Step(new DragInput { IsChoosePressed = true });

        Step(new DragInput { Steps = -1 });

        Assert.Equal(1, drag.Place);
        Step(new DragInput { Steps = 1 });
        Assert.Equal(0, drag.Place);
    }

    [Fact]
    public void KeysDropNothingWhenNoPlaceAcceptsIt()
    {
        table.IsEverythingClosed = true;
        Step(new DragInput { IsChoosePressed = true });
        Step(new DragInput { IsChoosePressed = true });
        Assert.Equal('a', drag.Carried);

        Assert.Equal(DragEnd.None, Step(new DragInput { IsChoosePressed = true }).End);
        Assert.Null(drag.Place);
        Assert.Equal(DragEnd.TakenBack, Step(new DragInput { IsBackPressed = true }).End);
    }

    [Fact]
    public void WhateverWasUsedLastLeads()
    {
        Move(ThingAt(2));
        Assert.Equal('c', drag.Pointed);

        // The mouse picks up what it points at, also when a key says so. Then the keys carry it on.
        Step(new DragInput { Mouse = ThingAt(2), IsChoosePressed = true });
        Assert.Equal(('c', CarryKind.Keys), (drag.Carried, drag.Kind));

        Move(PlaceAt(1));
        Assert.Equal((CarryKind.Clicked, 1), (drag.Kind, drag.Place));

        Step(new DragInput { Mouse = PlaceAt(1), Steps = 1 });
        Assert.Equal((CarryKind.Keys, 0), (drag.Kind, drag.Place));
        Assert.Equal(DragEnd.Dropped, Step(new DragInput { Mouse = PlaceAt(1), IsChoosePressed = true }).End);
    }

    [Fact]
    public void WithoutThingsNothingCanBePickedUp()
    {
        table.Things.Clear();
        Step(new DragInput { Steps = 1 });
        Step(new DragInput { IsChoosePressed = true });
        Grab(ThingAt(0));

        Assert.Null(drag.Pointed);
        AssertNothingIsCarried();
    }

    private static Vector2 ThingAt(int index)
    {
        return new Vector2((index * 10f) + 5f, ThingY);
    }

    private static Vector2 PlaceAt(int index)
    {
        return new Vector2((index * 10f) + 5f, PlaceY);
    }

    private void AssertNothingIsCarried()
    {
        Assert.Null(drag.Carried);
        Assert.Null(drag.Place);
        Assert.Equal((CarryKind.None, false, false), (drag.Kind, drag.IsAccepted, drag.FollowsMouse));
    }

    private void Click(Vector2 mouse)
    {
        Grab(mouse);
        LetGo(mouse);
    }

    private DragResult<char, int> Grab(Vector2 mouse)
    {
        return Step(new DragInput { Mouse = mouse, IsGrabPressed = true });
    }

    private DragResult<char, int> Move(Vector2 mouse)
    {
        return Step(new DragInput { Mouse = mouse });
    }

    private DragResult<char, int> LetGo(Vector2 mouse)
    {
        return Step(new DragInput { Mouse = mouse, IsGrabReleased = true });
    }

    private DragResult<char, int> Step(DragInput input)
    {
        Vector2? mouse = input.Mouse ?? lastMouse;
        bool hasMoved = lastMouse is not null && mouse != lastMouse;
        lastMouse = mouse;
        return drag.Step(input with { Mouse = mouse, HasMouseMoved = hasMoved, ScreenSize = Screen }, table);
    }

    private sealed class FlatTable : IDragTable<char, int>
    {
        public const int ClosedPlace = 2;

        public List<char> Things { get; } = ['a', 'b', 'c'];

        public bool IsEverythingClosed { get; set; }

        public IReadOnlyList<int> Places { get; } = [0, 1, ClosedPlace];

        IReadOnlyList<char> IDragTable<char, int>.Things => Things;

        public char? FindThing(Vector2 mouse, ScreenSize screen)
        {
            int index = (int)(mouse.X / 10f);
            return mouse.Y < 10f && index < Things.Count ? Things[index] : null;
        }

        public int? FindPlace(Vector2 mouse, ScreenSize screen)
        {
            int index = (int)(mouse.X / 10f);
            return mouse.Y is >= 50f and < 60f && index < Places.Count ? Places[index] : null;
        }

        public bool CanDrop(char thing, int place)
        {
            return place != ClosedPlace && !IsEverythingClosed;
        }
    }
}
