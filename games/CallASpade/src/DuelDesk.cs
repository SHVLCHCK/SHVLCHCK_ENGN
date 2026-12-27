// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Dragging;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Texts;

namespace Shvlchck.Games.CallASpade;

/// <summary>A claw that was let go in a hole and waits for its number.</summary>
/// <param name="Card">The number of the card.</param>
/// <param name="Hole">The hole.</param>
/// <param name="Digs">The number that is chosen now.</param>
internal readonly record struct DepthQuestion(int Card, int Hole, int Digs);

/// <summary>
/// A duel with everything that the player needs to play it: cards that can be carried, what each will do, and what has happened. This is
/// where the actions of <c>input.json</c> get their meaning. For now one person plays both sides.
/// </summary>
internal sealed class DuelDesk
{
    private readonly DraggingFile dragging;
    private readonly DuelTexts texts;
    private readonly HudLayout hudLayout;
    private readonly CardDragTable dragTable;
    private readonly SideView nearView;
    private readonly SideView farView;

    /// <summary>From where the mouse picked up a card to the middle of the card, as shares of the height of the picture.</summary>
    private Vector2 wayToCardCenter;

    /// <summary>Begins a new duel.</summary>
    /// <param name="files">The numbers of the game.</param>
    /// <param name="guest">The place of the guest whose cards are in the deck.</param>
    /// <param name="seed">The number from which the cards are shuffled.</param>
    /// <param name="beginner">Who has the first turn.</param>
    public DuelDesk(GameFiles files, int guest, int seed, Side beginner)
        : this(files, guest, Duel.Deal(files.Setups[guest], seed, beginner), files.Hud.Texts.Begin)
    {
    }

    private DuelDesk(GameFiles files, int guest, Duel duel, string news)
    {
        Guest = guest;
        Duel = duel;
        News = news;
        dragging = files.Dragging;
        texts = new DuelTexts(files.Hud.Texts);
        hudLayout = new HudLayout(files.Hud);
        Layout = new TableLayout(files.Table, files.Dragging);
        dragTable = new CardDragTable(Layout, duel);
        Drag = new DragAndDrop<int, int>(files.Dragging.Drag);
        nearView = new SideView(duel.Setup, Side.Near);
        farView = new SideView(duel.Setup, Side.Far);
        LookAgain();
    }

    /// <summary>The place of the guest whose cards are in the deck.</summary>
    public int Guest { get; }

    public Duel Duel { get; }

    public TableLayout Layout { get; }

    public DragAndDrop<int, int> Drag { get; }

    /// <summary>The claw that waits for its number, or null.</summary>
    public DepthQuestion? Question { get; private set; }

    /// <summary>True when the hand of the side that waits is hidden.</summary>
    public bool HidesWaitingHand { get; private set; }

    /// <summary>How the last card that was carried got away. It stays until the next one.</summary>
    public DragEnd LastEnd { get; private set; }

    /// <summary>What the card would do if it was let go now, or null.</summary>
    public PlayOutcome? Preview { get; private set; }

    /// <summary>What has happened last, in words.</summary>
    public string News { get; private set; }

    /// <summary>The button below the mouse, or null.</summary>
    public HudAction? PointedButton { get; private set; }

    /// <summary>True when the button for the menu was clicked in this step.</summary>
    public bool IsMenuRequested { get; private set; }

    /// <summary>Where the carried card is, or null.</summary>
    public CardPose? CarriedPose { get; private set; }

    /// <summary>Where the carried card was one step before, for drawing between two steps, or null.</summary>
    public CardPose? PreviousCarriedPose { get; private set; }

    /// <summary>The number of the card that is carried or waits for its number, or null.</summary>
    public int? CarriedCard => Question?.Card ?? Drag.Carried;

    /// <summary>The hole that the carried card is above, or null.</summary>
    public int? TargetHole => Question?.Hole ?? Drag.Place;

    /// <summary>True when the button for going back has something to do.</summary>
    public bool CanGoBack => CarriedCard is not null;

    /// <summary>Gives what one side may know.</summary>
    public SideView GetView(Side side)
    {
        return side == Side.Near ? nearView : farView;
    }

    /// <summary>Gives the cards of a hand as far as they may be seen now. The spectacles show a hand that is hidden.</summary>
    /// <returns>The numbers of the cards, or nothing for a hidden hand.</returns>
    public ReadOnlySpan<byte> GetOpenHand(Side side)
    {
        return !HidesWaitingHand || side == Duel.Turn ? GetView(side).GetHand() : GetView(side.GetOther()).GetOtherHand();
    }

    /// <summary>Explains the card that the player points at or carries, or tells what has happened last.</summary>
    public string DescribeNow()
    {
        return (CarriedCard ?? Drag.Pointed) is int card ? texts.DescribeCard(Duel.Setup.Cards[card], Duel.Setup.Numbers) : News;
    }

    /// <summary>Goes on with the same duel after the data files were read again, or begins a new one from the same number.</summary>
    public DuelDesk ContinueWith(GameFiles files)
    {
        int guest = Math.Min(Guest, files.Setups.Count - 1);
        DuelDesk desk = files.Setups[guest].CanTakeOver(Duel.Setup)
            ? new DuelDesk(files, guest, Duel.ContinueWith(files.Setups[guest]), News)
            : new DuelDesk(files, guest, Duel.Seed, Duel.Beginner);
        desk.HidesWaitingHand = HidesWaitingHand;
        return desk;
    }

    /// <summary>Plays one step.</summary>
    public void Step(InputState input)
    {
        bool isClicked = input.WasPressed("grab");
        PointedButton = input.MousePosition is Vector2 mouse ? hudLayout.FindButton(mouse, input.ScreenSize) : null;
        IsMenuRequested = isClicked && PointedButton == HudAction.Menu;

        if (input.WasPressed("hide-hand") || (isClicked && PointedButton == HudAction.HideHand))
        {
            HidesWaitingHand = !HidesWaitingHand;
        }

        // A button never picks up or drops what lies below it.
        DragInput drag = ReadDragInput(input, isClicked && PointedButton is null);

        if (Question is DepthQuestion question)
        {
            StepQuestion(drag, question);
        }
        else
        {
            StepDrag(drag);
        }

        Preview = ForeseeNow();
        MoveCarriedCard(drag);
    }

    /// <summary>Puts a carried card back, because the game does not go on. Call it instead of <see cref="Step"/>.</summary>
    public void Interrupt()
    {
        bool wasCarrying = CanGoBack;
        Drag.Interrupt();
        PutBack();
        LastEnd = wasCarrying ? DragEnd.Interrupted : LastEnd;
        IsMenuRequested = false;
        PointedButton = null;
    }

    private static DragInput ReadDragInput(InputState input, bool isGrabPressed)
    {
        return new DragInput
        {
            Mouse = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            IsGrabPressed = isGrabPressed,
            IsGrabReleased = input.WasReleased("grab"),
            Steps = (input.WasPressed("next") ? 1 : 0) - (input.WasPressed("previous") ? 1 : 0),
            IsChoosePressed = input.WasPressed("choose"),
            IsBackPressed = input.WasPressed("back"),
        };
    }

    private void StepDrag(in DragInput input)
    {
        CarryKind kindBefore = Drag.Kind;
        DragResult<int, int> result = Drag.Step(input, dragTable);

        if (input.IsGrabPressed && Drag.Kind == CarryKind.Held && Drag.Carried is int grabbed)
        {
            RememberWhereItWasGrabbed(grabbed, input);
        }

        if (result.End == DragEnd.None)
        {
            LastEnd = Drag.Kind != CarryKind.None && kindBefore == CarryKind.None ? DragEnd.None : LastEnd;
            return;
        }

        LastEnd = result.End;

        if (result is { End: DragEnd.Dropped, Place: int hole })
        {
            Drop(result.Thing, hole);
        }
    }

    private void Drop(int card, int hole)
    {
        CardNumbers numbers = Duel.Setup.Numbers;

        if (Duel.Setup.Cards[card].NeedsDepth)
        {
            // It begins as deep as possible without making the hole cave in.
            Question = new DepthQuestion(card, hole, Math.Clamp(Duel.GetHole(hole).Left, numbers.ClawLeast, numbers.ClawMost));
            return;
        }

        Play(DuelRules.CreateCommand(Duel.Setup, card, hole, digs: 0));
    }

    private void StepQuestion(in DragInput input, DepthQuestion question)
    {
        CardNumbers numbers = Duel.Setup.Numbers;
        int count = numbers.ClawMost - numbers.ClawLeast + 1;
        int? pointed = input.Mouse is Vector2 mouse ? hudLayout.FindDepth(mouse, input.ScreenSize, count) : null;

        if (input.IsBackPressed || (input.IsGrabPressed && pointed is null))
        {
            PutBack();
            LastEnd = DragEnd.TakenBack;
            return;
        }

        int digs = pointed is int index && (input.HasMouseMoved || input.IsGrabPressed)
            ? numbers.ClawLeast + index
            : Math.Clamp(question.Digs + input.Steps, numbers.ClawLeast, numbers.ClawMost);
        Question = question with { Digs = digs };

        if (input.IsGrabPressed || input.IsChoosePressed)
        {
            Question = null;
            Play(DuelRules.CreateCommand(Duel.Setup, question.Card, question.Hole, digs));
        }
    }

    private void Play(DuelCommand command)
    {
        PlayOutcome outcome = DuelRules.Foresee(Duel, command);
        string played = texts.DescribePlayed(Duel, outcome);
        DuelRules.Play(Duel, command);
        News = string.Join('\n', texts.DescribeSkipped(outcome.Side, Duel.SkippedTurns).Prepend(played));
        LookAgain();
    }

    private void LookAgain()
    {
        dragTable.Update();
        nearView.Update(Duel);
        farView.Update(Duel);
    }

    private void PutBack()
    {
        Question = null;
        Preview = null;
        CarriedPose = null;
        PreviousCarriedPose = null;
    }

    private PlayOutcome? ForeseeNow()
    {
        if (Question is DepthQuestion question)
        {
            return DuelRules.Foresee(Duel, new DuelCommand(question.Card, question.Hole, question.Digs));
        }

        // What a claw does is known only once it has its number.
        return Drag is { Carried: int card, Place: int hole, IsAccepted: true } && !Duel.Setup.Cards[card].NeedsDepth
            ? DuelRules.Foresee(Duel, DuelRules.CreateCommand(Duel.Setup, card, hole, digs: 0))
            : null;
    }

    /// <summary>Keeps the same point of the card below the mouse, so that it does not jump when it is picked up.</summary>
    private void RememberWhereItWasGrabbed(int card, in DragInput input)
    {
        Vector3 center = GetPoseInHand(card, lift: 0f).Position;
        wayToCardCenter = Layout.Camera.WorldToScreen(center, input.ScreenSize) is Vector2 place
            ? (place - Drag.GrabbedAt) / input.ScreenSize.Height
            : Vector2.Zero;
    }

    private void MoveCarriedCard(in DragInput input)
    {
        PreviousCarriedPose = CarriedPose;
        CarriedPose = CarriedCard is int card ? FindCarriedPose(card, input) : null;
    }

    private CardPose FindCarriedPose(int card, in DragInput input)
    {
        if (Drag.FollowsMouse && input.Mouse is Vector2 mouse)
        {
            return Layout.FindCarriedPose(mouse + (wayToCardCenter * input.ScreenSize.Height), input.ScreenSize)
                ?? CarriedPose
                ?? GetPoseInHand(card, dragging.ChosenLift);
        }

        bool isAboveHole = Question is not null || Drag.IsAccepted;
        return isAboveHole && TargetHole is int hole ? Layout.GetPoseAboveHole(hole) : GetPoseInHand(card, dragging.ChosenLift);
    }

    private CardPose GetPoseInHand(int card, float lift)
    {
        ReadOnlySpan<byte> hand = Duel.GetHand(Duel.Turn);
        return Layout.GetHandPose(Duel.Turn, hand.IndexOf((byte)card), hand.Length, lift);
    }
}
