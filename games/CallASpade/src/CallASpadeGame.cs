// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.CallASpade;

/// <summary>
/// A duel with cards about digging for treasures, against the computer. This class connects the duel and the menus to the player and the
/// picture.
/// </summary>
internal sealed class CallASpadeGame : Game
{
    /// <summary>The highest number from which cards are shuffled. It is short enough to write down.</summary>
    private const int HighestSeed = 999_999;

    private readonly GameData data;
    private readonly RandomNumbers random;
    private readonly bool isExported;
    private readonly SafePlayerFiles playerFiles;
    private GameFiles files;
    private GameDevices? devices;
    private Painters? painters;

    public CallASpadeGame(GameStart start)
    {
        data = start.Data;
        random = start.Random;
        isExported = start.IsExported;
        files = GameFiles.Read(data);

        // A damaged file or a full disk must not keep the player from playing.
        playerFiles = new SafePlayerFiles(start.PlayerFiles);
        SettingsKeeper settings = new(playerFiles, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        Flow = new GameFlow(files.Menus, files.Guests, settings, files.Planning.Level);
        Desk = BeginDuel(guest: 0, Side.Near, isComputerPlaying: true);
    }

    /// <summary>The menus and the way into them.</summary>
    public GameFlow Flow { get; }

    /// <summary>The duel and what the player needs to play it.</summary>
    public DuelDesk Desk { get; private set; }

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
            UseDevelopmentKeys(input);
        }

        bool goesOn = Flow.Step(ReadMenuInput(input));
        Desk.Level = Flow.Level;

        if (goesOn)
        {
            StepDuel(input, time.StepSeconds);
        }
        else
        {
            Desk.Interrupt();
        }

        if (Flow.IsNewDuelRequested)
        {
            // Beginning is a small disadvantage, so the two take turns.
            bool werePlansShown = Desk.ArePlansShown;
            Desk = BeginDuel(Flow.ChosenGuest ?? Desk.Guest, Desk.Duel.Beginner.GetOther(), Desk.IsComputerPlaying);
            Desk.ArePlansShown = werePlansShown;
        }

        ApplyRequests(GetDevices().Window, wasFullScreen);
        Notice = Notice?.Step(time.StepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        Painters loaded = GetPainters();
        frame.Clear(files.Look.Background);
        loaded.Table.Draw(frame, Desk, frame.Blend);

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
        DuelReport.Add(state.AddGroup("duel"), Desk, files.Guests[Desk.Guest]);
        state.Add("notice", Notice?.Text);
        state.Add("playerFileProblem", playerFiles.Problem);
        Settings.ReportState(state.AddGroup("settings"));
    }

    private DuelDesk BeginDuel(int guest, Side beginner, bool isComputerPlaying)
    {
        int seed = random.NextInteger(1, HighestSeed);

        // The guesses of the computer follow from a number that no deck can have, so they say nothing about the real cards.
        int computerSeed = random.NextInteger(HighestSeed + 1, 2 * HighestSeed);
        return new DuelDesk(files, guest, seed, beginner, new OpponentChoice(isComputerPlaying, Flow.Level, computerSeed));
    }

    /// <summary>Does what helps whoever develops the game.</summary>
    private void UseDevelopmentKeys(InputState input)
    {
        if (input.WasPressed("read-data-again"))
        {
            ReadDataAgain();
        }

        if (input.WasPressed("play-both-sides"))
        {
            Desk.IsComputerPlaying = !Desk.IsComputerPlaying;
        }

        if (input.WasPressed("show-plans"))
        {
            Desk.ArePlansShown = !Desk.ArePlansShown;
        }
    }

    private void StepDuel(InputState input, float seconds)
    {
        Desk.Step(input, seconds);

        if (Desk.IsMenuRequested)
        {
            Desk.Interrupt();
            Flow.Pause();
        }
        else if (Desk.Duel.Winner is Side winner)
        {
            Flow.ShowWinner(winner, Desk.Duel.GetHoney(Side.Near), Desk.Duel.GetHoney(Side.Far), Desk.IsComputerPlaying);
        }
    }

    /// <summary>Escape puts a card back first, and pauses only when none is carried.</summary>
    private MenuInput ReadMenuInput(InputState input)
    {
        MenuInput menuInput = MenuInput.Read(input);
        bool putsCardBack = Flow.Screen == GameScreen.Playing && input.WasPressed("back") && Desk.CanGoBack;
        return putsCardBack ? menuInput with { IsPausePressed = false } : menuInput;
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
    /// Uses the numbers that are in the files now. The duel goes on, unless its cards or treasures have changed, and a mistake in a file
    /// leaves everything as it was.
    /// </summary>
    private void ReadDataAgain()
    {
        try
        {
            GameFiles newFiles = GameFiles.Read(data);
            Painters newPainters = CreatePainters(newFiles);
            Flow.UseMenus(newFiles.Menus, newFiles.Guests);
            GetPainters().Dispose();
            painters = newPainters;
            files = newFiles;
            Duel before = Desk.Duel;
            Desk = Desk.ContinueWith(files);
            bool goesOn = Desk.Duel.IsSameAs(before);
            Notice = new Notice(
                goesOn ? files.Hud.Texts.DataWasReadAgain : files.Hud.Texts.DuelBeganAgain,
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

        return new Painters(
            white,
            new TablePicture(
                newFiles, graphics, Image.Load(data, newFiles.Look.Cards.Picture), Image.Load(data, newFiles.Look.Signs.Picture)),
            new HudPainter(newFiles.Hud, white, Font.Load(data, newFiles.Hud.Font, graphics)),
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
    private sealed record Painters(SpriteSheet White, TablePicture Table, HudPainter Hud, MenuPainter Menu) : IDisposable
    {
        public void Dispose()
        {
            White.Texture.Dispose();
            Table.Dispose();
            Menu.Dispose();
        }
    }
}
