// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Graphics;
using Shvlchck.Music;

namespace Shvlchck.CardTables;

/// <summary>
/// The table at which a person plays a card match against the computer, with the mouse, keys or a gamepad. It draws everything, turns what the
/// player does into choices of the match, says what is possible and why something is not, and lets the other side choose when its turn comes.
/// </summary>
/// <remarks>
/// A game gives it the file of the table, the looks of its cards, its effects and its sounds. Then it calls <see cref="Begin"/> for each match,
/// <see cref="Step"/> in each step and <see cref="Draw"/> for each picture. The player is side 0 of the match, and the other side is side 1.
/// </remarks>
public sealed class CardMatchTable : IDisposable
{
    /// <summary>The side of the player.</summary>
    public const int OwnSide = 0;

    /// <summary>The side of the computer.</summary>
    public const int OtherSide = 1;

    /// <summary>The marks that the table gives to cards. They are in the file with the faces.</summary>
    private static readonly string[] NeededMarks =
        ["chosen", "pointed", "playable", "attacking", "blocking", "shielded", "tired", "frozen", "fresh", "target"];

    private static readonly string[] NeededSigns = ["heart", "deck", "grave", "hand"];

    private readonly CardTableFile file;
    private readonly MatchCardLooks looks;
    private readonly CardWords cardWords;
    private readonly MatchEffects effects;
    private readonly MatchSounds? sounds;
    private readonly GraphicsDevice graphics;
    private readonly MatchWords words;
    private readonly MatchPainter painter;
    private readonly MatchMusic music;
    private readonly CardTilt tilt;
    private readonly List<string> log = [];
    private readonly List<TableSound> asked = [];
    private readonly int stepsPerSecond;
    private readonly float stepSeconds;

    private RunningMatch? running;
    private TablePointer pointer;
    private float otherWait;
    private float seconds;
    private float shownFor;
    private PrintedCard? shown;
    private Vector2? mouse;
    private ScreenSize screen;

    /// <summary>Initializes a new instance of the <see cref="CardMatchTable"/> class.</summary>
    /// <param name="file">Where everything lies, and what the table says.</param>
    /// <param name="looks">What the cards look like. Free them after the table.</param>
    /// <param name="cardWords">The words of the cards, for the abilities in the small menu beside a card.</param>
    /// <param name="effects">The effects of a match.</param>
    /// <param name="sounds">The sounds of a match, or null for a silent one.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <exception cref="ShvlchckException">Thrown when the file with the faces has no mark or sign that the table needs. The message names them.</exception>
    public CardMatchTable(
        CardTableFile file, MatchCardLooks looks, CardWords cardWords, MatchEffects effects, MatchSounds? sounds, GraphicsDevice graphics, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(looks);
        ArgumentNullException.ThrowIfNull(cardWords);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);
        ThrowIfMissing("marks", NeededMarks, looks.Faces.File.Marks?.Keys ?? []);
        ThrowIfMissing("signs", NeededSigns, looks.Faces.Signs.Names);
        this.file = file;
        this.looks = looks;
        this.cardWords = cardWords;
        this.effects = effects;
        this.sounds = sounds;
        this.graphics = graphics;
        this.stepsPerSecond = stepsPerSecond;
        stepSeconds = 1f / stepsPerSecond;
        words = new MatchWords(file);
        painter = new MatchPainter(file, looks);
        music = new MatchMusic(file.Music);
        tilt = new CardTilt(stepsPerSecond);
        pointer = new TablePointer(file.Dragging, stepSeconds);
    }

    /// <summary>Gets the moods that <see cref="LeadMusic"/> sets, for the names of <see cref="GameMusicNames"/>.</summary>
    public static IReadOnlyCollection<string> MusicMoods => MatchMusic.Moods;

    /// <summary>Gets the tunes that <see cref="LeadMusic"/> plays, for the names of <see cref="GameMusicNames"/>.</summary>
    public static IReadOnlyCollection<string> MusicTunes => MatchMusic.Tunes;

    /// <summary>Gets or sets whether as little as possible moves, for players who chose that in the settings.</summary>
    public bool IsCalm { get; set; }

    /// <summary>Gets what the player may see and do in the match as it is now. The picture can still be behind it.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public MatchView View => Running.View;

    /// <summary>Gets the match as the picture shows it, one event after the other.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public ShownMatch Shown => Running.Shown;

    /// <summary>Gets what moves the cards and plays the effects.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public MatchShow Show => Running.Show;

    /// <summary>Gets the buttons, and everything else that the mouse or the keys can reach now.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public TablePage Page => Running.Control;

    /// <summary>Gets what the player points at, or null.</summary>
    public TableSpot? Pointed => pointer.Pointed;

    /// <summary>Gets how far the card at which the player points is tilted, from -1 to 1 to each side.</summary>
    public Vector2 Tilt => IsCalm ? Vector2.Zero : tilt.Value;

    /// <summary>Gets whether everything that happened was shown, and all cards lie where they belong.</summary>
    public bool IsQuiet => running is null || (!running.Map.Movement.IsMoving && !running.Show.IsShowing && shown is null);

    /// <summary>Gets the card that is shown large, or null.</summary>
    public PrintedCard? Reading => shown ?? (pointer.PointedSeconds >= file.ReadingSeconds && pointer.Carried is null ? FindPointedCard() : null);

    /// <summary>Gets what the table tells the player now.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public string Message => Running.Control.Message;

    /// <summary>Gets whether <see cref="Message"/> says why something was not possible.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public bool IsRefusal => Running.Control.IsRefusal;

    /// <summary>Gets the cards that the player chose for an attack that did not begin yet.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public IReadOnlyList<int> Attackers => Running.Control.Attackers;

    /// <summary>Gets who blocks whom, as far as the player chose it already.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public IReadOnlyList<MatchBlock> Blocks => Running.Control.Blocks;

    /// <summary>Gets the card for which the player chooses something now, such as its target, or null.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public int? ChosenCard => Running.Control.ChosenCard;

    /// <summary>Gets whether that card waits for a target or an attacker.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public bool IsChoosingTarget => Running.Control.IsChoosingTarget;

    /// <summary>Gets the side whose graveyard is open as a page, or null.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public int? GraveyardSide => Running.Control.GraveyardSide;

    /// <summary>Gets the cards on the page with the open graveyard, the newest first, or none.</summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public IReadOnlyList<int> GraveyardCards => Running.Control.GraveyardSide is null ? [] : Running.Control.GraveyardCards;

    /// <summary>Gets what should be heard after the last step, such as because something was pressed. The game plays it.</summary>
    public IReadOnlyList<TableSound> Sounds => asked;

    private RunningMatch Running => running ?? throw new InvalidOperationException($"No match began at this table yet. Call {nameof(Begin)} first.");

    /// <summary>Begins a match. What was on the table before is gone.</summary>
    /// <param name="match">The match, in which the player is side 0. It must be made with the cards of the looks.</param>
    /// <param name="chooseForOther">What the other side does next. It gets only what that side may see, such as <c>CardOpponent.Choose</c>.</param>
    /// <param name="ownName">What is written for the player, such as the name of the deck.</param>
    /// <param name="otherName">What is written for the other side.</param>
    public void Begin(CardMatch match, Func<MatchView, MatchChoice> chooseForOther, string ownName, string otherName)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(chooseForOther);
        running?.Dispose();
        ShownMatch picture = match.CreateShownMatch(OwnSide);
        MatchView view = match.CreateView(OwnSide);
        TableMap map = new(file, picture.View, stepsPerSecond);
        ShownTable table = new(file, map, picture.View, looks);
        MatchShow show = new(picture, map.Movement, file.CardSize, effects, table, graphics, looks.Faces.Font, stepsPerSecond, sounds) { IsCalm = IsCalm };
        running = new RunningMatch
        {
            Match = match,
            View = view,
            OtherView = match.CreateView(OtherSide),
            ChooseForOther = chooseForOther,
            Shown = picture,
            Map = map,
            Show = show,
            Control = new MatchControl(view, file, map, words, cardWords),
            OwnName = ownName,
            OtherName = otherName,
        };
        pointer = new TablePointer(file.Dragging, stepSeconds);
        (otherWait, shownFor, shown) = (0f, 0f, null);
        log.Clear();
        music.Begin();
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="input">What the player does, usually from <see cref="TableInput.Read"/>.</param>
    /// <returns>What the player wants from the game, such as another match.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public TableWish Step(in TableInput input)
    {
        MatchControl control = Running.Control;
        asked.Clear();
        screen = input.ScreenSize;
        seconds += IsCalm ? 0f : stepSeconds;
        control.Dragged = pointer.Carried;
        (TableSpot? pressed, DragResult<TableSpot, TableSpot> dropped) = pointer.Step(input, control);

        // Keys forget the mouse, so the light goes back to its usual place.
        mouse = pointer.IsLedByKeys ? null : input.MousePosition;

        if (pointer.HasMovedWithKeys)
        {
            asked.Add(TableSound.Move);
        }

        StepTilt();
        TableWish wish = FindWish(input, pressed);

        if (wish == TableWish.None)
        {
            StepMatch(input, pressed, dropped);
        }
        else if (!input.IsMainPressed)
        {
            asked.Add(TableSound.Choose);
        }

        return wish;
    }

    /// <summary>Lets go of everything that the mouse holds, such as when a menu opens above the table.</summary>
    public void Interrupt()
    {
        pointer.Interrupt();
    }

    /// <summary>
    /// Shows the match as it is now without waiting for anything. A game needs it only after it did something in the match itself, such as for a
    /// saved match.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public void CatchUp()
    {
        EndShowing();
        Running.Control.Reset();
    }

    /// <summary>Tells the music what the match is like at the moment. Call it once in each step, before the step of the music.</summary>
    /// <param name="music">The music, whose file needs the moods and tunes of <see cref="MusicMoods"/> and <see cref="MusicTunes"/> that it uses.</param>
    public void LeadMusic(GameMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);

        if (running is not null)
        {
            this.music.Lead(music, running.Show.View);
        }
    }

    /// <summary>Draws the table and everything on it. It uses a camera of its own, and the layers from 0 to 11.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="blend">How far the picture is between the last two steps, from 0 to 1.</param>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public void Draw(Frame frame, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        RunningMatch now = Running;
        TableSpot? pointed = pointer.Pointed;
        bool isPointedRight = pointed is TableSpot at && now.Control.FindMiddle(at).X > 0f;
        painter.Draw(frame, now.Show, now.Map, now.Control, new TableNow
        {
            Pointed = pointed,
            Dragged = pointer.Dragged?.Number,
            Reading = Reading,
            ReadingNow = shown is null && pointed is { Name: TableSpot.Card } spot ? now.View.GetCard(spot.Number) : null,
            IsReadingLeft = shown is null && isPointedRight,
            Mouse = mouse is Vector2 place && !IsCalm ? now.Map.Camera.ScreenToGround(place, screen) : null,
            Tilt = Tilt,
            Log = log,
            Seconds = seconds,
            OwnName = now.OwnName,
            OtherName = now.OtherName,
            Blend = blend,
            Screen = screen,
        });
    }

    /// <summary>Gives where something is in the picture of the last step, such as for a test that plays with the mouse.</summary>
    /// <param name="spot">What it is.</param>
    /// <returns>The place in pixels from the top left corner.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no match began yet.</exception>
    public Vector2 FindOnScreen(TableSpot spot)
    {
        return Running.Control.GetCenter(spot, screen);
    }

    /// <summary>Writes what can be seen and pressed, for tests and for AI models that play.</summary>
    /// <param name="state">The state of the game, or a group in it.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("isQuiet", IsQuiet);
        state.Add("buttons", string.Join(", ", Page.Buttons.Select(button => button.Text)));
        state.Add("message", Message);
        state.Add("reading", Reading?.Name);
        View.ReportState(state.AddGroup("match"));
    }

    /// <summary>Frees what shows the match. The looks of the cards still belong to the game.</summary>
    public void Dispose()
    {
        running?.Dispose();
    }

    private static void ThrowIfMissing(string what, string[] needed, IEnumerable<string> known)
    {
        string[] missing = [.. needed.Except(known)];

        if (missing.Length > 0)
        {
            throw new ShvlchckException(
                CardTableErrorCodes.WrongTable, $"The table of a match needs these {what} in the files of the faces of the cards: {string.Join(", ", missing)}.");
        }
    }

    /// <summary>After a match, the most important button and its key begin another one.</summary>
    private TableWish FindWish(in TableInput input, TableSpot? pressed)
    {
        return input.IsBackPressed ? TableWish.None
            : input.IsMainPressed ? View.IsOver ? TableWish.PlayAgain : TableWish.None
            : pressed?.Name switch
            {
                TableButtonNames.PlayAgain => TableWish.PlayAgain,
                TableButtonNames.Leave => TableWish.Leave,
                _ => TableWish.None,
            };
    }

    private void StepTilt()
    {
        Vector3? way = pointer is { Carried: null, Pointed: { Name: TableSpot.Card } spot } && mouse is Vector2 place
            ? Running.Map.FindOnTable(place, screen) - Running.Control.FindMiddle(spot) : null;
        tilt.Step(way, file.CardSize);
    }

    private void StepMatch(in TableInput input, TableSpot? pressed, DragResult<TableSpot, TableSpot> dropped)
    {
        RunningMatch now = Running;

        if (now.Show.IsShowing && input.IsAnythingPressed)
        {
            EndShowing();
        }

        MatchChoice? choice = Choose(input, pressed, dropped);

        // The reason stays on the table until the player does something else, and the sound comes only with the press.
        if (now.Control.IsRefusal && (pressed is not null || dropped.End == DragEnd.Dropped))
        {
            asked.Add(TableSound.Refuse);
        }

        if (choice is not null)
        {
            EndShowing();
            now.Match.Do(choice);
            now.Control.IsWaiting = true;
            now.Control.Reset();
        }
        else
        {
            StepOther();
        }

        StepShow();
    }

    private MatchChoice? Choose(in TableInput input, TableSpot? pressed, DragResult<TableSpot, TableSpot> dropped)
    {
        MatchControl control = Running.Control;

        if (input.IsBackPressed)
        {
            pointer.Interrupt();

            if (control.GoBack())
            {
                asked.Add(TableSound.GoBack);
            }

            return null;
        }

        if (input.IsMainPressed)
        {
            pointer.Interrupt();
            return control.PressMain();
        }

        if (dropped is { End: DragEnd.Dropped, Thing: TableSpot thing, Place: TableSpot place })
        {
            return control.Drop(thing, place);
        }

        if (pressed is TableSpot spot)
        {
            asked.Add(TableSound.Choose);
            return control.Press(spot);
        }

        return null;
    }

    /// <summary>What is still on its way ends, so nobody has to wait for it.</summary>
    private void EndShowing()
    {
        Running.Show.Finish();
        WriteDown();
        (shown, shownFor) = (null, 0f);
        Running.Control.IsWaiting = false;
    }

    /// <summary>The other side waits until everything lies still, and then a short moment more, so that one can follow.</summary>
    private void StepOther()
    {
        RunningMatch now = Running;
        shownFor = MathF.Max(0f, shownFor - stepSeconds);

        if (shownFor <= 0f)
        {
            shown = null;
        }

        if (!now.OtherView.IsChoosing || !IsQuiet)
        {
            otherWait = 0f;
            return;
        }

        otherWait += stepSeconds;

        if (otherWait >= file.OtherPause)
        {
            otherWait = 0f;
            now.Match.Do(now.ChooseForOther(now.OtherView));
            now.Control.IsWaiting = true;
            now.Control.Reset();
        }
    }

    /// <summary>Writes down what was just shown. A card that the other side played is shown large before it does something.</summary>
    private void WriteDown()
    {
        MatchShow show = Running.Show;

        foreach (MatchEvent happened in show.Events)
        {
            if (happened.Kind == MatchEventKind.MatchEnded)
            {
                music.End(show.View.Winner);
            }

            if (words.Describe(happened, show.View) is string text)
            {
                log.Add(text);
            }

            if (happened is { Kind: MatchEventKind.CardPlayed, Side: OtherSide, Printed: PrintedCard printed })
            {
                (shown, shownFor) = (printed, file.ShowSeconds);
                show.Hold(file.EffectPause);
            }
        }

        show.ClearEvents();
        log.RemoveRange(0, Math.Max(0, log.Count - file.LogLines));
    }

    private void StepShow()
    {
        RunningMatch now = Running;
        CardMovement movement = now.Map.Movement;
        movement.IsCalm = IsCalm;
        now.Show.IsCalm = IsCalm;
        movement.Pointed = pointer.Pointed is { Name: TableSpot.Card } spot ? spot.Number : null;

        if (pointer.Dragged is { Name: TableSpot.Card } carried && mouse is Vector2 place)
        {
            now.Map.CarryWithMouse(carried.Number, place, screen);
        }

        now.Show.Step();
        WriteDown();
        now.Control.IsWaiting = now.Show.IsShowing;
        movement.ClearEvents();
    }

    private PrintedCard? FindPointedCard()
    {
        return pointer.Pointed switch
        {
            { Name: TableSpot.Card or TableSpot.GraveyardCard } spot => View.GetCard(spot.Number)?.Printed,
            { Name: TableSpot.Graveyard } grave => FindNewest(grave.Number),
            _ => null,
        };
    }

    private PrintedCard? FindNewest(int side)
    {
        return View.Cards.GetTop(View.Places.GetGraveyard(side)) is int card ? View.GetCard(card)?.Printed : null;
    }

    /// <summary>Everything that belongs to one match, and is made anew for the next one.</summary>
    private sealed class RunningMatch : IDisposable
    {
        public required CardMatch Match { get; init; }

        public required MatchView View { get; init; }

        public required MatchView OtherView { get; init; }

        public required Func<MatchView, MatchChoice> ChooseForOther { get; init; }

        public required ShownMatch Shown { get; init; }

        public required TableMap Map { get; init; }

        public required MatchShow Show { get; init; }

        public required MatchControl Control { get; init; }

        public required string OwnName { get; init; }

        public required string OtherName { get; init; }

        public void Dispose()
        {
            Show.Dispose();
            Shown.Dispose();
        }
    }
}
