// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.TurnedEarth;

/// <summary>
/// Lead the villagers through a small battle on a grid, against raiders that the computer leads. This class connects the battle and the menus to the player and the picture.
/// </summary>
internal sealed class TurnedEarthGame : Game
{
    private readonly GameData data;
    private readonly string? firstBattleName;
    private readonly RecordedBattle? recorded;
    private readonly bool isExported;
    private readonly SafePlayerFiles playerFiles;
    private readonly RandomNumbers random;
    private GameFiles files;

    /// <summary>The file of the battle that goes on, or null for the first one. A development key changes it.</summary>
    private string? battleName;
    private GameDevices? devices;
    private Painters? painters;

    /// <param name="start">What the engine gives every game.</param>
    public TurnedEarthGame(GameStart start)
        : this(start, battleName: null)
    {
    }

    /// <param name="start">What the engine gives every game.</param>
    /// <param name="battleName">The file of the battle to play, or null for the first one.</param>
    /// <param name="recorded">A battle that was played before and is only shown, or null.</param>
    internal TurnedEarthGame(GameStart start, string? battleName, RecordedBattle? recorded = null)
    {
        this.battleName = battleName;
        firstBattleName = battleName;
        this.recorded = recorded;
        data = start.Data;
        isExported = start.IsExported;
        random = start.Random;
        files = ReadFiles(battleName);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        Flow = new GameFlow(files.Menus, settings, files.Planning.Level);
        Desk = BeginBattle(isComputerPlaying: true, arePlansShown: false);
    }

    /// <summary>The menus and the way into them.</summary>
    public GameFlow Flow { get; }

    /// <summary>The battle and what the player needs to lead it.</summary>
    public BattleDesk Desk { get; private set; }

    /// <summary>What the development key has to say, or null.</summary>
    public Notice? Notice { get; private set; }

    private PlayerSettings Settings => Flow.Settings.Current;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        painters = CreatePainters(files);
        gameDevices.Window.IsFullScreen = Settings.IsFullScreen;
    }

    protected override void Update(StepTime time, InputState input)
    {
        bool wasFullScreen = Settings.IsFullScreen;

        if (!isExported)
        {
            StepDevelopmentKeys(input);
        }

        if (Flow.Step(ReadMenuInput(input)))
        {
            StepBattle(input, time.StepSeconds);
        }

        if (Flow.IsNewBattleRequested)
        {
            Desk = BeginBattle(Desk.Computer is not null, Desk.ArePlansShown);
        }

        Desk.Level = Flow.Level;

        ApplyRequests(GetDevices().Window, wasFullScreen);
        Notice = Notice?.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        Painters loaded = GetPainters();

        // Behind a menu nothing moves, and drawing between the last two steps would make the picture tremble.
        float blend = Flow.Screen == GameScreen.Playing ? frame.Blend : 1f;
        frame.Clear(files.Look.Background);
        frame.UseCamera(Desk.View.GetCamera(blend, frame.ScreenSize));
        loaded.Battle.Draw(frame, Desk.Commander, Desk.Figures, Desk.Pointer.Tile, blend);

        if (Flow.Menu is Menu<MenuAction> menu)
        {
            loaded.Menu.Draw(frame, menu, Flow.GetNote());
            loaded.Menu.DrawProblem(frame, playerFiles.Problem, files.Menus.PlayerFiles);
        }
        else
        {
            loaded.Hud.Draw(frame, Desk);
        }

        if (Notice is Notice notice)
        {
            loaded.Hud.DrawNotice(frame, notice.Text);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("screen", Flow.Screen);
        Flow.Menu?.ReportState(state);
        state.Add("note", Flow.GetNote());
        state.Add("level", Flow.Level);
        BattleReport.Add(state.AddGroup("battle"), Desk, files.Hud.Texts);
        state.Add("notice", Notice?.Text);
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private GameFiles ReadFiles(string? name)
    {
        GameFiles read = GameFiles.Read(data, name);
        return recorded is null ? read : read with { Battle = recorded.Setup };
    }

    private BattleDesk BeginBattle(bool isComputerPlaying, bool arePlansShown)
    {
        if (recorded is not null)
        {
            return new BattleDesk(files, random, recorded);
        }

        return new BattleDesk(files, random, isComputerPlaying) { Level = Flow.Level, ArePlansShown = arePlansShown };
    }

    /// <summary>Plays the keys that only whoever makes the game has. An exported game has none of them.</summary>
    private void StepDevelopmentKeys(InputState input)
    {
        if (input.WasPressed("read-data-again"))
        {
            ReadDataAgain();
        }

        if (input.WasPressed("lead-both-sides"))
        {
            Desk.SwitchWhoLeads();
        }

        if (input.WasPressed("fight-the-badger") && recorded is null)
        {
            SwitchToBadger();
        }

        if (input.WasPressed("show-plans"))
        {
            Desk.ArePlansShown = !Desk.ArePlansShown;
        }
    }

    /// <summary>Begins the battle against the badger, or goes back to the one from before when it is that already.</summary>
    private void SwitchToBadger()
    {
        try
        {
            string badger = data.Read(BattlesFile.FileName, BattlesFile.Format).Badger;
            string? next = battleName == badger ? firstBattleName : badger;
            files = ReadFiles(next);
            battleName = next;
            Desk = BeginBattle(Desk.Computer is not null, Desk.ArePlansShown);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            Notice = new Notice(exception.Message, IsMistake: true, SecondsLeft: 0f);
        }
    }

    private void StepBattle(InputState input, float seconds)
    {
        Desk.Step(input, seconds);
        Battle battle = Desk.Commander.Battle;

        // The player sees the last command of the computer to its end first.
        if (battle.Winner is Side winner && !Desk.IsWatching)
        {
            Flow.ShowWinner(winner, battle.Round);
        }
        else if (Desk.IsRecordingOver && recorded is not null)
        {
            Notice = new Notice(recorded.EndText, IsMistake: false, files.Hud.Texts.NoticeSeconds);
        }
    }

    /// <summary>Escape goes back in the battle first, and pauses only when there is nothing to go back from.</summary>
    private MenuInput ReadMenuInput(InputState input)
    {
        MenuInput menuInput = MenuInput.Read(input);
        bool goesBackInBattle = Flow.Screen == GameScreen.Playing && input.WasPressed("back") && Desk.Commander.CanGoBack;
        return goesBackInBattle ? menuInput with { IsPausePressed = false } : menuInput;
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

    /// <summary>
    /// Uses the numbers that are in the files now. The battle goes on, unless its map or its people have changed, and a mistake in a
    /// file leaves everything as it was.
    /// </summary>
    private void ReadDataAgain()
    {
        try
        {
            GameFiles newFiles = ReadFiles(battleName);
            Painters newPainters = CreatePainters(newFiles);
            Flow.UseMenus(newFiles.Menus);
            bool goesOn = newFiles.Battle.CanTakeOver(files.Battle);
            GetPainters().Dispose();
            painters = newPainters;
            files = newFiles;
            Desk = recorded is null ? Desk.ContinueWith(files) : BeginBattle(isComputerPlaying: false, arePlansShown: false);
            Notice = new Notice(
                goesOn ? files.Hud.Texts.DataWasReadAgain : files.Hud.Texts.BattleBeganAgain,
                IsMistake: false,
                files.Hud.Texts.NoticeSeconds);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            // An editor that is still saving a file can make it impossible to read for a moment.
            Notice = new Notice(exception.Message, IsMistake: true, SecondsLeft: 0f);
        }
    }

    private Painters CreatePainters(GameFiles newFiles)
    {
        GraphicsDevice graphics = GetDevices().Graphics;
        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        SpriteSheet white = new(graphics.CreateTexture(whitePixel), pixelsPerUnit: 1f);
        SpriteSheet shapes = new(graphics.CreateTexture(Image.Load(data, newFiles.Look.Picture)), pixelsPerUnit: 1f);
        Font hudFont = Font.Load(data, newFiles.Hud.Font, graphics);

        return new Painters(
            shapes,
            white,
            new BattlePicture(newFiles.Look, newFiles.Hud.Texts.States, shapes, hudFont),
            new HudPainter(newFiles.Hud, new HudLayout(newFiles.Hud), white, hudFont),
            new MenuPainter(newFiles.Menus.Style, Font.Load(data, newFiles.Menus.Style.Font, graphics), graphics));
    }

    private GameDevices GetDevices()
    {
        return devices ?? throw new InvalidOperationException("The engine plays only after loading.");
    }

    private Painters GetPainters()
    {
        return painters ?? throw new InvalidOperationException("The engine draws only after loading.");
    }

    /// <summary>What draws the game. It exists only after loading.</summary>
    private sealed record Painters(SpriteSheet Shapes, SpriteSheet White, BattlePicture Battle, HudPainter Hud, MenuPainter Menu)
        : IDisposable
    {
        public void Dispose()
        {
            Shapes.Texture.Dispose();
            White.Texture.Dispose();
            Menu.Dispose();
        }
    }
}
