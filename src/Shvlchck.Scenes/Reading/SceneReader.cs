// 261228_code
// 261228_documentation
using Shvlchck.Conversations;

namespace Shvlchck.Scenes;

/// <summary>
/// Tells a story in its time: it lets the directions happen, then shows the words together with the voice, and goes on when the player
/// wants. It also goes on by itself, skips what was read before, and goes back to the last choice.
/// </summary>
/// <remarks>
/// It draws nothing. Draw <see cref="Box"/> with a <c>ConversationPainter</c> while <see cref="IsBoxVisible"/> is true, and the people of
/// <see cref="Stage"/> in your own way, such as with large figures. It counts steps and not the time of the computer, so the story goes the same
/// way on a slow and on a fast one.
/// </remarks>
public sealed class SceneReader
{
    private static readonly ConversationInput GoOnButton = new(IsGoOnPressed: true);

    private SceneReaderSettings settings;

    /// <summary>The directions of the line that have not happened yet.</summary>
    private readonly Queue<StageDirection> directions = new();

    private Conversation boxedConversation;

    /// <summary>How many steps nothing happens because a direction says so.</summary>
    private int stepsToWait;

    /// <summary>The direction that waits for the task, or null.</summary>
    private StageDirection? waitingDirection;

    /// <summary>True until the words begin.</summary>
    private bool isPerforming;

    private bool isSpoken;

    /// <summary>How long the finished line has been there, while the story goes on by itself or skips.</summary>
    private int stepsOfRest;

    /// <summary>Begins to tell at the place where a story is. Everybody is already there, and the line is said from its beginning.</summary>
    /// <param name="progress">The story, from <see cref="StoryProgress.Begin"/> or <see cref="StoryProgress.Continue"/>. It must not be over.</param>
    /// <param name="settings">What the reader needs from the game.</param>
    /// <param name="isNew">
    /// True to let all directions of the first line happen, for a new story. False for a saved one, where only those happen that were left
    /// when it was saved.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when the story is over.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step in a second.</exception>
    public SceneReader(StoryProgress progress, SceneReaderSettings settings, bool isNew)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.StepsPerSecond, 1);

        if (progress.Ending is not null)
        {
            throw new ArgumentException("The story is over, so there is nothing to read. Begin it again, or use GoBack() first.", nameof(progress));
        }

        this.settings = settings;
        Progress = progress;
        boxedConversation = progress.Conversation;
        Box = CreateBox();
        HasJumped = true;

        if (isNew)
        {
            BeginLine();
        }
        else if (progress.DirectionsDone is int done)
        {
            BeginLine(done);
        }
        else
        {
            OpenLine();
            BeginWords();
        }
    }

    /// <summary>Gets the story. After going back it is another one than before.</summary>
    public StoryProgress Progress { get; private set; }

    /// <summary>Gets the box with the words and the choices.</summary>
    public ConversationBox Box { get; private set; }

    /// <summary>Gets the stage as it is now. While directions happen, it is not yet that of the line.</summary>
    public Stage Stage { get; private set; } = Stage.Empty;

    /// <summary>Gets what the player has to do now, or null. The story waits for it.</summary>
    public ISceneTask? Task { get; private set; }

    /// <summary>Gets whether to draw the box. It is away while a direction lets the player only watch.</summary>
    public bool IsBoxVisible => !isPerforming && Progress.Ending is null;

    /// <summary>Gets who says the line, by the name in the cast, or null when nobody does or before the words begin.</summary>
    public string? Speaker => IsBoxVisible ? Progress.Line?.Who : null;

    /// <summary>Gets whether the story goes on by itself after each line.</summary>
    public bool IsReadingBySelf { get; private set; }

    /// <summary>Gets whether lines that were read before pass by quickly.</summary>
    public bool IsSkipping { get; private set; }

    /// <summary>Gets whether this player has read the line before and there is something left to skip. A choice is where skipping ends.</summary>
    public bool CanSkip => WasLineRead && !(IsAtChoice && Box.Text.IsComplete);

    /// <summary>Gets whether the line was read before it began this time.</summary>
    public bool WasLineRead { get; private set; }

    /// <summary>Gets whether another line began since the last step, also when the reader is new.</summary>
    public bool HasNewLine { get; private set; }

    /// <summary>
    /// Gets whether it is time to save, also when the reader is new: another line or its words began in the last step, or the player finished
    /// a task. Then nobody has to do anything twice, and whatever has not happened yet still happens after loading.
    /// </summary>
    public bool IsTimeToSave { get; private set; }

    /// <summary>Gets whether the story went to another place in it, so that nobody should be seen walking there.</summary>
    public bool HasJumped { get; private set; }

    private bool IsAtChoice => Progress.Conversation.Choices.Count > 0;

    /// <summary>Tells the story for one step.</summary>
    /// <param name="input">What the player does.</param>
    public void Step(in SceneInput input)
    {
        HasNewLine = false;
        IsTimeToSave = false;
        HasJumped = false;

        if (input.Command is SceneCommand command)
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
        else if (Task is ISceneTask task)
        {
            StepTask(task, input);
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

    /// <summary>
    /// Uses other settings from now on, such as a box with larger words that the player just chose. The line that shows stays, and is there as a
    /// whole at once.
    /// </summary>
    /// <param name="newSettings">The settings, usually the old ones with another box.</param>
    public void Restyle(SceneReaderSettings newSettings)
    {
        ArgumentNullException.ThrowIfNull(newSettings);
        ArgumentOutOfRangeException.ThrowIfLessThan(newSettings.StepsPerSecond, 1);
        settings = newSettings;
        boxedConversation = Progress.Conversation;
        Box = CreateBox();
        FinishLine();
    }

    /// <summary>Shows the whole line and lets the voice fade, such as before a menu opens.</summary>
    public void FinishLine()
    {
        if (!isPerforming && Progress.Ending is null)
        {
            settings.Speaker?.Stop();
            isSpoken = false;
            ShowWholeText();
        }
    }

    private void Do(SceneCommand command)
    {
        switch (command)
        {
            case SceneCommand.GoBack when Progress.CanGoBack:
                GoBack();
                break;

            case SceneCommand.Skip when IsSkipping || CanSkip:
                IsSkipping = !IsSkipping;
                stepsOfRest = 0;
                break;

            case SceneCommand.ReadBySelf:
                IsReadingBySelf = !IsReadingBySelf;
                stepsOfRest = 0;
                break;
        }
    }

    private void GoBack()
    {
        settings.Speaker?.Stop();
        IsSkipping = false;
        Progress = Progress.GoBack();
        HasJumped = true;
        OpenLine();
        ShowWords();
        ShowWholeText();
    }

    private void StepWords(in SceneInput input)
    {
        bool isFinishing = input.IsPressed && !Box.Text.IsComplete;
        ConversationInput words = IsRestOver() ? input.Words with { IsGoOnPressed = true } : input.Words;
        Box.Step(words, isSpoken ? settings.Speaker?.CharactersBegun : null);

        if (Progress.Follow())
        {
            settings.Speaker?.Stop();
            BeginLine();
        }
        else if (isFinishing)
        {
            settings.Speaker?.Stop();
        }
    }

    /// <summary>Counts how long the line has been finished, and says whether the story should go on by itself now.</summary>
    private bool IsRestOver()
    {
        bool isResting = IsReadingBySelf && Box.IsWaitingForButton && Box.Text.IsComplete && settings.Speaker is not { IsSpeaking: true };
        stepsOfRest = isResting ? stepsOfRest + 1 : 0;

        // A voice takes its time. Words without one appear faster than they can be read.
        float secondsToRead = isSpoken ? 0f : Progress.Line!.Says.Length * settings.SelfReading.SecondsPerSilentLetter;
        return stepsOfRest > CountSteps(settings.SelfReading.SecondsAfterLine + secondsToRead);
    }

    private void StepSkipping()
    {
        FinishPerforming();
        FinishLine();
        IsSkipping = IsSkipping && !IsAtChoice;
        stepsOfRest++;

        if (!IsSkipping || stepsOfRest < CountSteps(settings.SecondsPerSkippedLine))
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
    /// <param name="directionsDone">How many of them happened before, such as before the story was saved.</param>
    private void BeginLine(int directionsDone = 0)
    {
        if (Progress.Ending is not null)
        {
            IsSkipping = false;
            return;
        }

        OpenLine();
        Stage = Progress.StageBefore;
        isPerforming = true;
        Progress.DirectionsDone = directionsDone;

        foreach ((int index, StageDirection direction) in Progress.Line!.Directions.Index())
        {
            if (index < directionsDone)
            {
                Stage = Stage.After(direction, Progress.Cast);
            }
            else
            {
                directions.Enqueue(direction);
            }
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
        Task = null;
        stepsToWait = 0;
        stepsOfRest = 0;
        isPerforming = false;
        isSpoken = false;
        Stage = Progress.Stage;
        HasNewLine = true;
        IsTimeToSave = true;
        WasLineRead = settings.ReadLines?.WasRead(Progress.Scene.Name, Progress.Conversation.Place!.Value) ?? false;
    }

    /// <summary>Lets directions happen until one says to wait or the player has to do something. After the last one the words begin.</summary>
    /// <param name="isHurried">True to wait for nothing.</param>
    private void Perform(bool isHurried)
    {
        stepsToWait = isHurried ? 0 : Math.Max(0, stepsToWait - 1);

        while (stepsToWait == 0 && directions.TryDequeue(out StageDirection? direction))
        {
            if (settings.Directions?.CreateTask(direction, Stage) is ISceneTask task)
            {
                waitingDirection = direction;
                Task = task;
                return;
            }

            Happen(direction);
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
        if (isPerforming)
        {
            directions.Clear();
            Task = null;
            stepsToWait = 0;
            Stage = Progress.Stage;
            ShowWords();
        }
    }

    /// <summary>Waits until the player has done something. Then its direction happens, and the others after it.</summary>
    private void StepTask(ISceneTask task, in SceneInput input)
    {
        if (task.Step(input, IsReadingBySelf))
        {
            Task = null;
            IsTimeToSave = true;
            Happen(waitingDirection!);
            Perform(isHurried: false);
        }
    }

    private void Happen(StageDirection direction)
    {
        Stage = Stage.After(direction, Progress.Cast);
        Progress.DirectionsDone++;
        settings.Directions?.Handle(direction, Stage);
    }

    private void BeginWords()
    {
        ShowWords();
        isSpoken = settings.Speaker?.Say(Progress.Line!, Stage.Place) ?? false;
    }

    /// <summary>Lets the player see the words. Only from now on the line counts as read.</summary>
    private void ShowWords()
    {
        isPerforming = false;
        Progress.DirectionsDone = null;
        IsTimeToSave = true;
        settings.ReadLines?.Remember(Progress.Scene.Name, Progress.Conversation.Place!.Value);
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
        return new ConversationBox(Progress.Conversation, settings.Box, settings.Font, settings.StepsPerSecond);
    }

    private int CountSteps(float seconds)
    {
        return (int)MathF.Round(seconds * settings.StepsPerSecond);
    }
}
