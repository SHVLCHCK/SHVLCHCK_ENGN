// 261228_code
// 261228_documentation
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken.Development;
using Shvlchck.Games.WellSpoken.Drawing;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Playback;
using Shvlchck.Games.WellSpoken.Reading;
using Shvlchck.Games.WellSpoken.Saving;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Games.WellSpoken.Telling;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Music;

namespace Shvlchck.Games.WellSpoken;

/// <summary>
/// A visual novel about a well with voices in jars. This class connects the story and the menus to the player, the picture and the sound.
/// </summary>
internal sealed class WellSpokenGame : Game
{
    /// <summary>The actions in <c>input.json</c> for what the player can do besides reading and choosing.</summary>
    private static readonly IReadOnlyList<(string Action, ReadingCommand Command)> CommandActions =
    [
        ("go-back", ReadingCommand.GoBack),
        ("show-said", ReadingCommand.ShowSaid),
        ("skip", ReadingCommand.Skip),
        ("read-by-self", ReadingCommand.ReadBySelf),
    ];

    private readonly GameData data;
    private readonly bool isExported;
    private readonly int stepsPerSecond;
    private readonly SafePlayerFiles playerFiles;
    private readonly StoryBook book;
    private readonly ReadLines readLines;
    private readonly LastJar lastJar;

    // Whoever develops the game can read these again while it runs.
    private GameFiles files;
    private ReadingButtonRow buttons;
    private StageShow show;

    /// <summary>This font only measures. So the story can be told without a graphics card.</summary>
    private Font measuringFont;

    /// <summary>What went wrong when the data was read again, or null.</summary>
    private string[]? dataMistake;
    private Devices? devices;
    private ReadingCommand? pointedButton;

    public WellSpokenGame(GameStart start)
    {
        data = start.Data;
        isExported = start.IsExported;
        files = GameFiles.Read(data);
        stepsPerSecond = data.ReadGameFile().StepsPerSecond;
        measuringFont = Font.Load(data, files.Reading.Box.Font, graphics: null);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        book = new StoryBook(start.PlayerFiles);
        readLines = new ReadLines(playerFiles);
        lastJar = new LastJar(playerFiles);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        Flow = new GameFlow(files.Menus, settings, () => book.HasStory);
        buttons = new ReadingButtonRow(files.Reading);
        show = new StageShow(files, stepsPerSecond);
        ShowTitlePlace();
    }

    /// <summary>The page with all people and feelings, while it is open. Only the one who develops the game can open it.</summary>
    public PeoplePage? People { get; private set; }

    /// <summary>How the stage of the story is shown.</summary>
    public StageShow Show => show;

    /// <summary>The screens that lead through the game.</summary>
    public GameFlow Flow { get; }

    /// <summary>What is read now, or null before a story was begun or continued.</summary>
    public SceneReader? Reader { get; private set; }

    /// <summary>The page with everything that was said so far, while it is open.</summary>
    public SaidPage? Said { get; private set; }

    private PlayerSettings Settings => Flow.Settings.Current;

    private PlayerFileProblem Problem => playerFiles.Problem != PlayerFileProblem.None ? playerFiles.Problem : book.Problem;

    protected override void Load(GameDevices gameDevices)
    {
        GraphicsDevice graphics = gameDevices.Graphics;
        MenuPainter menuPainter = new(files.Menus.Style, Font.Load(data, files.Menus.Style.Font, graphics), graphics);
        devices = CreateDevices(gameDevices, files, buttons, menuPainter, new PlainShapes(graphics));
        ApplyVolumes(devices);
        gameDevices.Window.IsFullScreen = Settings.IsFullScreen;
        SongPlayer song = new(Song.Load(data, files.Sounds.Song), files.Sounds.SongState);
        gameDevices.Mixer.PlayMusic(song, fadeSeconds: files.Sounds.SecondsOfMusicFade);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (!isExported && UseDevelopmentKeys(input))
        {
            return;
        }

        Devices loaded = GetDevices();
        bool wasFullScreen = Settings.IsFullScreen;
        MenuInput menuInput = MenuInput.Read(input);
        pointedButton = buttons.Find(menuInput.Pointer, menuInput.ScreenSize);
        GameScreen screenBefore = Flow.Screen;
        bool goesOn = Flow.Step(menuInput);
        ApplyVolumes(loaded);

        if (goesOn)
        {
            StepStory(loaded, input, menuInput);
        }
        else if (screenBefore != Flow.Screen)
        {
            FollowFlow(loaded);
        }

        ApplyRequests(loaded.Engine.Window, wasFullScreen);
    }

    protected override void Draw(Frame frame)
    {
        Devices loaded = GetDevices();
        frame.Clear(Color.Black);

        if (People is not null)
        {
            loaded.StagePainter.Draw(frame, People.Show, frame.Blend);
            loaded.DevelopmentPainter.Draw(frame, dataMistake ?? People.Lines);
            return;
        }

        // Behind a menu nothing moves, and drawing between the last two steps would make everybody tremble.
        loaded.StagePainter.Draw(frame, show, Flow.Screen == GameScreen.Reading ? frame.Blend : 1f);

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.MenuPainter.Draw(frame, menu);
            loaded.MenuPainter.DrawProblem(frame, Problem, files.Menus.PlayerFiles);
        }
        else if (Said is not null)
        {
            loaded.ReadingPainter.DrawSaid(frame, Said);
        }
        else if (Reader is not null)
        {
            loaded.ReadingPainter.DrawWords(frame, Reader, pointedButton);
        }

        if (dataMistake is not null)
        {
            loaded.DevelopmentPainter.Draw(frame, dataMistake);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        Flow.Menu?.ReportState(state);

        if (Reader is SceneReader reader)
        {
            ReportStory(state.AddGroup("story"), reader);
        }

        if (Said is SaidPage page)
        {
            GameState said = state.AddGroup("said");
            said.Add("count", page.List.Count);
            said.Add("selected", page.Said[page.List.Selected].Text);
            said.Add("saidAgain", page.SaidAgain?.Text);
        }

        state.Add("playerFileProblem", Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private void ReportStory(GameState state, SceneReader reader)
    {
        state.Add("scene", reader.Progress.Scene.FileName);
        state.Add("part", reader.Progress.Conversation.Place?.Part);
        state.Add("line", reader.Progress.Position.Line);
        state.Add("ending", reader.Progress.Ending);
        state.Add("place", reader.Stage.Place);
        state.AddList("people", reader.Stage.People, (group, person) =>
        {
            group.Add("name", person.Name);
            group.Add("spot", person.Spot);
        });
        state.Add("placeShown", show.Scenery.Name);
        state.Add("jarToOpen", reader.Opening?.Jar);
        state.Add("isBoxVisible", reader.IsBoxVisible);
        reader.Box.ReportState(state.AddGroup("box"));
        state.Add("wasLineRead", reader.WasLineRead);
        state.Add("isSkipping", reader.IsSkipping);
        state.Add("isReadingBySelf", reader.IsReadingBySelf);
        state.Add("canGoBack", reader.Progress.CanGoBack);
    }

    /// <summary>Does what helps whoever develops the game.</summary>
    /// <returns>True when the page with all people is open, so the story stands still.</returns>
    private bool UseDevelopmentKeys(InputState input)
    {
        Devices loaded = GetDevices();

        if (input.WasPressed("read-data-again"))
        {
            ReadDataAgain(loaded);
            loaded = GetDevices();
        }

        if (input.WasPressed("show-people"))
        {
            loaded.Speaker.Stop();
            Reader?.FinishLine();
            People = People is null ? new PeoplePage(files, loaded.Speaker, stepsPerSecond) : null;
            return true;
        }

        People?.Step(input);
        return People is not null;
    }

    /// <summary>Reads everything again except the menus, the settings and the song. The story goes on at the same line.</summary>
    private void ReadDataAgain(Devices loaded)
    {
        try
        {
            GameFiles newFiles = GameFiles.Read(data);
            ReadingButtonRow newButtons = new(newFiles.Reading);
            StoryProgress? progress = Reader is null ? null : StoryProgress.Continue(newFiles.Story, Reader.Progress.Position);
            Devices newDevices = CreateDevices(loaded.Engine, newFiles, newButtons, loaded.MenuPainter, loaded.Shapes);
            loaded.Speaker.Stop();
            loaded.StagePainter.Dispose();
            files = newFiles;
            buttons = newButtons;
            devices = newDevices;
            measuringFont = Font.Load(data, files.Reading.Box.Font, graphics: null);
            show = new StageShow(files, stepsPerSecond);
            People = People is null ? null : new PeoplePage(files, newDevices.Speaker, stepsPerSecond);
            dataMistake = null;
            ContinueAfterReading(newDevices, progress);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            // An editor that is still saving a file can make it impossible to read for a moment.
            dataMistake = exception.Message.Split('\n', StringSplitOptions.TrimEntries);
        }
    }

    private void ContinueAfterReading(Devices loaded, StoryProgress? progress)
    {
        if (progress is null)
        {
            ShowTitlePlace();
            return;
        }

        Reader = new SceneReader(files, measuringFont, loaded.Speaker, readLines, progress, isNew: false, stepsPerSecond);
        show.Jump(Reader.Stage, FindSpeech(loaded, Reader), Reader.Progress.Facts);
    }

    private Devices CreateDevices(
        GameDevices engine, GameFiles from, ReadingButtonRow buttonRow, MenuPainter menuPainter, PlainShapes shapes)
    {
        Font font = Font.Load(data, from.Reading.Box.Font, engine.Graphics);
        return new Devices(
            engine,
            new LineSpeaker(data, from, engine.Mixer),
            menuPainter,
            shapes,
            new StagePainter(data, from, shapes, engine.Graphics),
            new ReadingPainter(from, font, shapes, buttonRow, engine.Graphics),
            new DevelopmentPainter(from.Stage, font, shapes));
    }

    /// <summary>Does what opening or leaving a menu means for the story.</summary>
    private void FollowFlow(Devices loaded)
    {
        // Whatever was said again on the page ends with it.
        if (Said is not null)
        {
            Said = null;
            loaded.Speaker.Stop();
        }

        switch (Flow.StoryRequest)
        {
            case MenuAction.NewStory:
                Open(loaded, StoryProgress.Begin(files.Story, lastJar.Facts), isNew: true);
                break;

            case MenuAction.ContinueStory when book.Load() is StoryPosition position:
                Open(loaded, StoryProgress.Continue(files.Story, position), isNew: false);
                break;

            case MenuAction.GoBack:
                StepReader(loaded, new ReadingInput(default, ReadingCommand.GoBack));
                break;

            default:
                Reader?.FinishLine();
                break;
        }

        if (Flow.Screen == GameScreen.Title)
        {
            Reader = null;
            ShowTitlePlace();
        }
    }

    private void ShowTitlePlace()
    {
        show.Jump(Stage.Empty.After(new StageDirection { ChangePlace = files.Stage.TitlePlace }, files.Cast), default);
    }

    private void Open(Devices loaded, StoryProgress progress, bool isNew)
    {
        Reader = new SceneReader(files, measuringFont, loaded.Speaker, readLines, progress, isNew, stepsPerSecond);
        show.Jump(Reader.Stage, FindSpeech(loaded, Reader), Reader.Progress.Facts);
        Save(Reader);
    }

    private void StepStory(Devices loaded, InputState input, in MenuInput menuInput)
    {
        ReadingCommand? command = ReadCommand(input, menuInput);

        if (command == ReadingCommand.ShowSaid)
        {
            SwitchSaidPage(loaded);
        }
        else if (Said is not null)
        {
            // The buttons are behind the page.
            Said.Step(menuInput);
        }
        else
        {
            StepReader(loaded, new ReadingInput(ReadWords(input, menuInput), command)
            {
                IsGoOnDown = input.IsDown("go-on"),
                IsClickDown = menuInput.IsClickDown,
            });
        }
    }

    private void SwitchSaidPage(Devices loaded)
    {
        if (Said is null)
        {
            Reader!.FinishLine();
            Said = new SaidPage(files.Reading, loaded.Speaker, Reader.Progress.ListSaid());
        }
        else
        {
            Said = null;
            loaded.Speaker.Stop();
        }

        Flow.ShowSaid(Said is not null);
    }

    private void StepReader(Devices loaded, in ReadingInput input)
    {
        SceneReader reader = Reader!;
        reader.Step(input);

        if (reader.HasJumped)
        {
            show.Jump(reader.Stage, FindSpeech(loaded, reader), reader.Progress.Facts);
        }

        show.Step(reader.Stage, FindSpeech(loaded, reader), reader.Opening?.Movement ?? default, reader.Progress.Facts);

        if (reader.HasNewLine)
        {
            Save(reader);
        }

        if (reader.Progress.Ending is string ending)
        {
            lastJar.Keep(reader.Progress.Facts);
            Flow.End(ending);
        }
    }

    private static Speech FindSpeech(Devices loaded, SceneReader reader)
    {
        string? feeling = reader.Speaker is null ? null : reader.Progress.Line?.Feeling;
        return new Speech(reader.Speaker, feeling, loaded.Speaker.MouthOpenness);
    }

    private void Save(SceneReader reader)
    {
        book.Save(reader.Progress.Position, reader.Progress.Scene.File.Title);
        readLines.Save();
    }

    private ReadingCommand? ReadCommand(InputState input, in MenuInput menuInput)
    {
        foreach ((string action, ReadingCommand command) in CommandActions)
        {
            if (input.WasPressed(action))
            {
                return command;
            }
        }

        return menuInput.IsClickPressed && Said is null ? pointedButton : null;
    }

    private ConversationInput ReadWords(InputState input, in MenuInput menuInput)
    {
        return new ConversationInput(input.WasPressed("go-on"), input.WasPressed("choice-up"), input.WasPressed("choice-down"))
        {
            IsClickPressed = menuInput.IsClickPressed && pointedButton is null,
            HasMouseMoved = menuInput.HasMouseMoved,
            Pointer = menuInput.Pointer,
            ScreenSize = menuInput.ScreenSize,
        };
    }

    private void ApplyVolumes(Devices loaded)
    {
        loaded.Engine.Mixer.MusicVolume = Settings.MusicLoudness;
        loaded.Engine.Mixer.EffectsVolume = Settings.EffectsLoudness;
        loaded.Engine.Mixer.VoicesVolume = Settings.VoicesLoudness;
    }

    private void ApplyRequests(GameWindow window, bool wasFullScreen)
    {
        // The window changes only when the player switches it, because it may refuse.
        if (Settings.IsFullScreen != wasFullScreen)
        {
            window.IsFullScreen = Settings.IsFullScreen;
        }

        // Every exported game must let the player read these.
        if (Flow.AreLicensesRequested)
        {
            window.ShowLicenses();
        }

        if (Flow.IsQuitRequested)
        {
            window.Close();
        }
    }

    private Devices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays and draws only after loading.");
    }

    /// <summary>What exists only after loading.</summary>
    private sealed record Devices(
        GameDevices Engine,
        LineSpeaker Speaker,
        MenuPainter MenuPainter,
        PlainShapes Shapes,
        StagePainter StagePainter,
        ReadingPainter ReadingPainter,
        DevelopmentPainter DevelopmentPainter);
}
