// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Playback;
using Shvlchck.Games.WellSpoken.Saving;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Graphics;
using Shvlchck.Music;

namespace Shvlchck.Games.WellSpoken.Reading;

/// <summary>
/// Tells the story in its time: it lets the directions happen, then shows the words together with the voice, and goes on when the player
/// wants. It also goes on by itself, skips what was read before, and goes back to the last choice.
/// </summary>
/// <remarks>It counts steps and not the time of the computer, so the story goes the same way on a slow and on a fast one.</remarks>
internal sealed class SceneReader
{
    private static readonly ConversationInput GoOnButton = new(IsGoOnPressed: true);

    private GameFiles files;
    private readonly Font font;
    private readonly LineSpeaker speaker;
    private readonly ReadLines readLines;
    private readonly int stepsPerSecond;

    /// <summary>The directions of the line that have not happened yet.</summary>
    private readonly Queue<StageDirection> directions = new();

    private Conversation boxedConversation;

    /// <summary>For how many steps no more wax is heard.</summary>
    private int stepsUntilWaxIsHeard;
    private float waxLoose;

    /// <summary>Whether somebody came in already, so that steps are heard only once at a time.</summary>
    private bool hasStepped;

    /// <summary>How many steps nothing happens because a direction says so.</summary>
    private int stepsToWait;

    /// <summary>The direction for which a jar is being opened, or null.</summary>
    private StageDirection? openingDirection;

    /// <summary>True until the words begin.</summary>
    private bool isPerforming;

    private bool isSpoken;

    /// <summary>How long the finished line has been there, while the story goes on by itself or skips.</summary>
    private int stepsOfRest;

    /// <summary>Begins to tell at the place where a story is. Everybody is already there, and the line is said from its beginning.</summary>
    /// <param name="files">The files of the game.</param>
    /// <param name="font">The font of the box.</param>
    /// <param name="speaker">Says the lines.</param>
    /// <param name="readLines">What the player has read.</param>
    /// <param name="progress">The story, new or continued.</param>
    /// <param name="isNew">True to let the directions of the first line happen, for a new story.</param>
    /// <param name="stepsPerSecond">How often <see cref="Step"/> is called.</param>
    public SceneReader(
        GameFiles files, Font font, LineSpeaker speaker, ReadLines readLines, StoryProgress progress, bool isNew, int stepsPerSecond)
    {
        this.files = files;
        this.font = font;
        this.speaker = speaker;
        this.readLines = readLines;
        this.stepsPerSecond = stepsPerSecond;
        Progress = progress;
        boxedConversation = progress.Conversation;
        Box = CreateBox();
        HasJumped = true;

        if (isNew)
        {
            BeginLine();
        }
        else
        {
            OpenLine();
            BeginWords();
        }
    }

    public StoryProgress Progress { get; private set; }

    /// <summary>The box with the words and the choices.</summary>
    public ConversationBox Box { get; private set; }

    /// <summary>The stage as it is now. While directions happen, it is not yet that of the line.</summary>
    public Stage Stage { get; private set; } = Stage.Empty;

    /// <summary>The jar that the player opens now, or null. The story waits for it.</summary>
    public JarOpening? Opening { get; private set; }

    /// <summary>The tunes that scenes asked for, which the music has not played yet.</summary>
    public Queue<SongStinger> Stingers { get; } = new();

    /// <summary>The box is away while a direction lets the player only watch.</summary>
    public bool IsBoxVisible => !isPerforming && Progress.Ending is null;

    /// <summary>Who says the line, by the name in <c>cast.json</c>, or null when nobody does or before the words begin.</summary>
    public string? Speaker => IsBoxVisible ? Progress.Line?.Who : null;

    /// <summary>Whether the story goes on by itself after each line.</summary>
    public bool IsReadingBySelf { get; private set; }

    /// <summary>Whether lines that were read before pass by quickly.</summary>
    public bool IsSkipping { get; private set; }

    /// <summary>Whether this player has read the line before and there is something left to skip. A choice is where skipping ends.</summary>
    public bool CanSkip => WasLineRead && !(IsAtChoice && Box.Text.IsComplete);

    /// <summary>Whether the line was read before it began this time.</summary>
    public bool WasLineRead { get; private set; }

    /// <summary>True when another line began since the last step, also when the reader is new. It is the time to save.</summary>
    public bool HasNewLine { get; private set; }

    /// <summary>True when the story went to another place in it, so nobody should be seen walking there.</summary>
    public bool HasJumped { get; private set; }

    private bool IsAtChoice => Progress.Conversation.Choices.Count > 0;

    /// <summary>Tells the story for one step.</summary>
    public void Step(in ReadingInput input)
    {
        HasNewLine = false;
        HasJumped = false;

        if (input.Command is ReadingCommand command)
        {
            Do(command);
        }

        if (Progress.Ending is not null)
        {
            return;
        }

        if (IsSkipping)
        {
            // The button only stops here, because nobody can aim at a line that passes by.
            IsSkipping = !input.IsPressed;
            StepSkipping();
        }
        else if (Opening is JarOpening opening)
        {
            StepOpening(opening, input);
        }
        else if (isPerforming)
        {
            Perform(isHurried: input.IsPressed);
        }
        else
        {
            StepWords(input);
        }
    }

    /// <summary>Uses files with words of another size or speed. The line that shows stays whole.</summary>
    public void Restyle(GameFiles restyled)
    {
        files = restyled;
        boxedConversation = Progress.Conversation;
        Box = CreateBox();
        FinishLine();
    }

    /// <summary>Shows the whole line and lets the voice fade, such as before a menu opens.</summary>
    public void FinishLine()
    {
        if (!isPerforming && Progress.Ending is null)
        {
            speaker.Stop();
            isSpoken = false;
            ShowWholeText();
        }
    }

    private void Do(ReadingCommand command)
    {
        switch (command)
        {
            case ReadingCommand.GoBack when Progress.CanGoBack:
                GoBack();
                break;

            case ReadingCommand.Skip when IsSkipping || CanSkip:
                IsSkipping = !IsSkipping;
                stepsOfRest = 0;
                break;

            case ReadingCommand.ReadBySelf:
                IsReadingBySelf = !IsReadingBySelf;
                stepsOfRest = 0;
                break;
        }
    }

    private void GoBack()
    {
        speaker.Stop();
        IsSkipping = false;
        Progress = Progress.GoBack();
        HasJumped = true;
        OpenLine();
        isSpoken = false;
        ShowWholeText();
    }

    private void StepWords(in ReadingInput input)
    {
        bool isFinishing = input.IsPressed && !Box.Text.IsComplete;
        ConversationInput words = IsRestOver() ? input.Words with { IsGoOnPressed = true } : input.Words;
        Box.Step(words, isSpoken ? speaker.CharactersBegun : null);

        if (Progress.Follow())
        {
            speaker.Stop();
            BeginLine();
        }
        else if (isFinishing)
        {
            speaker.Stop();
        }
    }

    /// <summary>Counts how long the line has been finished, and says whether the story should go on by itself now.</summary>
    private bool IsRestOver()
    {
        bool isResting = IsReadingBySelf && Box.IsWaitingForButton && Box.Text.IsComplete && !speaker.IsSpeaking;
        stepsOfRest = isResting ? stepsOfRest + 1 : 0;

        // A voice takes its time. Words without one appear faster than they can be read.
        float secondsToRead = isSpoken ? 0f : Progress.Line!.Says.Length * files.Reading.SelfReading.SecondsPerSilentLetter;
        return stepsOfRest > CountSteps(files.Reading.SelfReading.SecondsAfterLine + secondsToRead);
    }

    private void StepSkipping()
    {
        FinishPerforming();
        FinishLine();
        IsSkipping = IsSkipping && !IsAtChoice;
        stepsOfRest++;

        if (!IsSkipping || stepsOfRest < CountSteps(files.Reading.SecondsPerSkippedLine))
        {
            return;
        }

        stepsOfRest = 0;
        Box.Step(GoOnButton);

        if (!Progress.Follow())
        {
            return;
        }

        // What is new is told like everything else.
        BeginLine();
        IsSkipping = IsSkipping && WasLineRead;

        if (IsSkipping)
        {
            FinishPerforming();
            FinishLine();
        }
    }

    /// <summary>Begins the line where the story is now, with its directions.</summary>
    private void BeginLine()
    {
        if (Progress.Ending is not null)
        {
            IsSkipping = false;
            return;
        }

        OpenLine();
        Stage = Progress.StageBefore;
        isPerforming = true;

        foreach (StageDirection direction in Progress.Line!.Before ?? [])
        {
            directions.Enqueue(direction);
        }

        // Skipping waits for nothing, and nobody wants to hear all its sounds at once.
        if (!IsSkipping || !WasLineRead)
        {
            Perform(isHurried: false);
        }
    }

    /// <summary>Prepares everything for the line where the story is now, with everybody already in their place.</summary>
    private void OpenLine()
    {
        if (boxedConversation != Progress.Conversation)
        {
            boxedConversation = Progress.Conversation;
            Box = CreateBox();
        }

        directions.Clear();
        Opening = null;
        stepsToWait = 0;
        stepsOfRest = 0;
        isPerforming = false;
        isSpoken = false;
        Stage = Progress.Stage;
        HasNewLine = true;
        ConversationPlace place = Progress.Conversation.Place!.Value;
        WasLineRead = readLines.WasRead(Progress.Scene.FileName, place);
        readLines.Remember(Progress.Scene.FileName, place);
    }

    /// <summary>Lets directions happen until one says to wait or a jar has to be opened. After the last one the words begin.</summary>
    /// <param name="isHurried">True to wait for nothing.</param>
    private void Perform(bool isHurried)
    {
        stepsToWait = isHurried ? 0 : Math.Max(0, stepsToWait - 1);

        hasStepped = false;

        while (stepsToWait == 0 && directions.TryDequeue(out StageDirection? direction))
        {
            if (IsOpenedByHand(direction, out StagePerson jar))
            {
                openingDirection = direction;
                Opening = new JarOpening(files, jar.Name, jar.Spot, stepsPerSecond);
                waxLoose = 0f;
                return;
            }

            Stage = Stage.After(direction, files.Cast);
            Hear(direction);
            stepsToWait = isHurried ? 0 : CountSteps(direction.Wait ?? 0f);
        }

        if (stepsToWait == 0)
        {
            BeginWords();
        }
    }

    /// <summary>Puts everybody where the line has them, without waiting and without sounds.</summary>
    private void FinishPerforming()
    {
        directions.Clear();
        Opening = null;
        stepsToWait = 0;
        isPerforming = false;
        Stage = Progress.Stage;
    }

    /// <summary>Waits until the jar is open. Then the other directions happen.</summary>
    private void StepOpening(JarOpening opening, in ReadingInput input)
    {
        bool isOpen = opening.Step(input, IsReadingBySelf);
        HearWax(opening);

        if (isOpen)
        {
            speaker.PlaySound(files.Sounds.Cues.WaxOff, Stage.Place);
            Stage = Stage.After(openingDirection!, files.Cast);
            Opening = null;
            Perform(isHurried: false);
        }
    }

    /// <summary>Plays what a direction makes heard.</summary>
    private void Hear(StageDirection direction)
    {
        if (direction.PlaySound is string sound)
        {
            speaker.PlaySound(sound, Stage.Place);
        }

        if (direction.PlayStinger is SongStinger stinger)
        {
            Stingers.Enqueue(stinger);
        }

        if (direction.Enter is not string enters)
        {
            return;
        }

        if (files.Cast.People[enters].Jar is not null)
        {
            speaker.PlaySound(files.Sounds.Cues.JarArrives, Stage.Place);
        }
        else if (!hasStepped && Stage.Place is string place && files.Places.Places[place].Steps is string steps)
        {
            hasStepped = true;
            speaker.PlaySound(steps, place);
        }
    }

    /// <summary>The wax creaks while it gets loose.</summary>
    private void HearWax(JarOpening opening)
    {
        stepsUntilWaxIsHeard = Math.Max(0, stepsUntilWaxIsHeard - 1);

        if (opening.Movement.Loose > waxLoose && stepsUntilWaxIsHeard == 0)
        {
            speaker.PlaySound(files.Sounds.Cues.WaxLoose, Stage.Place);
            stepsUntilWaxIsHeard = CountSteps(0.3f);
        }

        waxLoose = opening.Movement.Loose;
    }

    /// <summary>Says whether the player has to open the jar of a direction. A jar that is not there cannot be opened by hand.</summary>
    private bool IsOpenedByHand(StageDirection direction, out StagePerson jar)
    {
        jar = default;
        return direction.Open is string name && files.Cast.People[name].Jar!.OpensByItself != true && Stage.TryFind(name, out jar);
    }

    private void BeginWords()
    {
        isPerforming = false;
        isSpoken = speaker.Say(Progress.Line!, Stage.Place);
    }

    private void ShowWholeText()
    {
        while (!Box.Text.IsComplete)
        {
            Box.Step(GoOnButton);
        }
    }

    private ConversationBox CreateBox()
    {
        return new ConversationBox(Progress.Conversation, files.Reading.Box, font, stepsPerSecond);
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }
}
