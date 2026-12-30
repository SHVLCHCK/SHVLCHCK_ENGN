// 261230_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <summary>The pages of the shelf.</summary>
internal enum ShelfPage
{
    Cartridges,
    NewGame,
    Agent,
    Manual,
}

/// <summary>A shelf of cartridges. A click on one starts an editor or makes a new game.</summary>
internal sealed partial class ShelfProgram : Game
{
    private const string CartridgesFolder = "cartridges";
    private const float FormWidth = 700f;
    private const string AgentButton = "Use an AI Agent";

    private readonly ShelfServices services;
    private readonly PanelStyle style;
    private readonly IReadOnlyList<Cartridge> cartridges;
    private readonly GameData data;
    private readonly GameMaker maker;
    private readonly GameManual manual;
    private readonly FileQuestion folderQuestion = new("game-folder", FileQuestionKind.ChooseFolder);
    private ToolScreen? screen;
    private ManualPanel? manualPanel;

    /// <summary>The page that shows again after the manual.</summary>
    private ShelfPage pageBeforeManual;
    private GameWindow? window;
    private CartridgePage? cartridgePage;
    private ProgramLauncher? player;
    private string gameName = "";
    private string parentFolder;
    private string problem = "";
    private string pathLine = "";

    /// <summary>The folder of the game that the player started last with "Play it".</summary>
    private string playedFolder = "";

    private long stepNumber;
    private int stepsPerSecond = 60;

    public ShelfProgram(GameStart start)
        : this(start, ShelfServices.ForThisComputer())
    {
    }

    internal ShelfProgram(GameStart start, ShelfServices services)
    {
        this.services = services;
        data = start.Data;
        style = data.Read(PanelStyle.FileName, PanelStyle.Format);
        cartridges = data.Read(CartridgeFile.FileName, CartridgeFile.Format).Cartridges;
        maker = new GameMaker(services.Programs, services.EngineFolder);
        manual = GameManual.Open(data);
        parentFolder = services.DocumentsFolder;
        UpdateForm();
        UpdateAgentForm();
    }

    public ShelfPage Page { get; private set; }

    public GameMaker Maker => maker;

    public ProgramLauncher? Player => player;

    public CartridgePage Cartridges => cartridgePage ?? throw NotLoaded();

    public ToolScreen Screen => screen ?? throw NotLoaded();

    public ManualPanel Manual => manualPanel ?? throw NotLoaded();

    public string Problem => problem;

    /// <summary>Gets the text that the shelf put into the title bar, or null for its own name.</summary>
    public string? TitleBarText => window?.TitleBarText;

    public string Missing => FindMissing();

    public string AgentMessage => agentMessage;

    public string GameName => gameName;

    public string ParentFolder => parentFolder;

    /// <summary>Gets the whole path of the game's folder, or an empty text while the name or the folder cannot be used.</summary>
    public string GameFolder => GameMaker.FindGameFolder(gameName, parentFolder) ?? "";

    protected override void Load(GameDevices devices)
    {
        window = devices.Window;
        screen = new ToolScreen(style, data, devices.Graphics);
        manualPanel = new ManualPanel(manual, devices.Graphics);
        cartridgePage = new CartridgePage([.. cartridges.Select(cartridge => CreateShelfCartridge(cartridge, devices.Graphics))]);
    }

    protected override void Update(StepTime time, InputState input)
    {
        stepNumber = time.StepNumber;
        stepsPerSecond = time.StepsPerSecond;
        StepMaker();
        player?.Step();
        Cartridges.Step();
        TakeFiles(input);

        if (input.WasPressed("manual") && !Screen.HasPopup)
        {
            OpenOrCloseManual();
        }

        Screen.Begin(time, input);
        ShowPage();
        window!.TitleBarText = Page == ShelfPage.Agent ? AgentPageTitle : null;

        // Asked after all controls, so that a field keeps the key for itself.
        if (Page is not (ShelfPage.Cartridges or ShelfPage.Manual) && Screen.WasKeyPressed(EditingKey.Escape))
        {
            Page = ShelfPage.Cartridges;
        }

        Screen.End();
        window!.Typing = Screen.Typing;

        if (Screen.CopiedText is string copied)
        {
            window.CopyText(copied);
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(style.Colors.Background);
        Screen.Draw(frame);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("page", Page);
        state.Add("making", maker.State);
        state.Add("message", Cartridges.Message);
        state.Add("problem", problem);
        Manual.ReportState(state.AddGroup("manual"));
        Screen.ReportState(state.AddGroup("controls"));
    }

    private static InvalidOperationException NotLoaded()
    {
        return new InvalidOperationException("The shelf has not been loaded yet.");
    }

    private ShelfCartridge CreateShelfCartridge(Cartridge cartridge, GraphicsDevice graphics)
    {
        ProgramLauncher? launcher = cartridge.Does == CartridgeAction.StartProgram
            ? new ProgramLauncher(
                services.Programs,
                Path.Combine(services.EngineFolder, cartridge.Program ?? throw new InvalidDataException(
                    $"The cartridge '{cartridge.Name}' in {CartridgeFile.FileName} starts a program, but does not say which. "
                        + "Add \"program\".")),
                services.EngineFolder)
            : null;
        return new ShelfCartridge(cartridge, LoadPicture(cartridge.Picture, graphics), launcher);
    }

    /// <summary>The build copies the pictures next to the program. A missing or damaged one gives a plain cartridge.</summary>
    private static SpriteSheet? LoadPicture(string name, GraphicsDevice graphics)
    {
        string path = Path.Combine(AppContext.BaseDirectory, CartridgesFolder, name);

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return new SpriteSheet(graphics.CreateTexture(Image.FromPng(File.ReadAllBytes(path), name)), pixelsPerUnit: 1f);
        }
        catch (Exception exception) when (exception is ShvlchckException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void StepMaker()
    {
        bool wasBusy = maker.IsBusy;
        maker.Step();

        if (wasBusy && !maker.IsBusy)
        {
            UpdateForm();
            UpdateAgentForm();
        }
    }

    /// <summary>The name or the folder is another one now, so what was said about the last game no longer fits.</summary>
    private void ChangeForm()
    {
        maker.Forget();
        agentMessage = "";
        UpdateForm();
    }

    private void ShowPage()
    {
        switch (Page)
        {
            case ShelfPage.NewGame:
                ShowNewGame();
                break;

            case ShelfPage.Agent:
                ShowAgent();
                break;

            case ShelfPage.Manual:
                ShowManual();
                break;

            default:
                ShowCartridges();
                break;
        }
    }

    private void OpenOrCloseManual()
    {
        if (Page == ShelfPage.Manual)
        {
            Page = pageBeforeManual;
            return;
        }

        pageBeforeManual = Page;
        Manual.Open(Page switch
        {
            ShelfPage.NewGame => "#make-a-new-game",
            ShelfPage.Agent => "#use-an-ai-agent",
            _ => null,
        });
        Page = ShelfPage.Manual;
    }

    private void ShowManual()
    {
        Screen.BeginArea("manual", AreaSide.Rest);
        ManualPanelResponse response = Screen.Manual(Manual);
        Screen.EndArea();

        // The panel asked the person already.
        if (response.AddressToOpen is string address)
        {
            window!.ShowWebPage(address);
        }

        if (response.IsLeaving)
        {
            Page = pageBeforeManual;
        }
    }

    private void ShowCartridges()
    {
        Screen.BeginArea("shelf", AreaSide.Rest);
        Screen.Heading("SHVLCHCK");
        Screen.Note("Pick a cartridge.");

        if (Cartridges.Show(Screen, stepNumber) is ShelfCartridge chosen)
        {
            if (chosen.Cartridge.Does == CartridgeAction.NewGame)
            {
                Page = ShelfPage.NewGame;
                UpdateForm();
            }
            else
            {
                Cartridges.Choose(chosen);
            }
        }

        ShowAgentButton();

        if (Screen.Button("Manual"))
        {
            OpenOrCloseManual();
        }

        Screen.Hint("F1 opens it from everywhere.");
        string status = Cartridges.FindStatus(stepNumber, stepsPerSecond);

        if (status.Length > 0)
        {
            Screen.Text(status);
        }

        ShowDetails(Cartridges.Details);
        Screen.EndArea();
    }

    /// <summary>The button for an AI agent stands under the cartridge that makes a new game.</summary>
    private void ShowAgentButton()
    {
        Screen.Indent(Cartridges.FindNewGameLeft(Screen));
        Screen.SetNextWidth(CartridgePage.CardWidth);

        if (Screen.Button(AgentButton))
        {
            OpenAgentPage();
        }
    }

    private void ShowNewGame()
    {
        Screen.BeginArea("form", AreaSide.Left, FormWidth, options: AreaOptions.FixedSize | AreaOptions.NoLine);
        Screen.Heading("Make a new game");

        if (Screen.Button("Back to the shelf"))
        {
            Page = ShelfPage.Cartridges;
        }

        Screen.BeginDisabled(maker.IsBusy);
        ShowNameAndFolder();
        Screen.EndDisabled();

        if (pathLine.Length > 0 && maker.State is not (MakingState.Done or MakingState.CheckFailed))
        {
            Screen.Text(pathLine);
        }

        if (problem.Length > 0 && maker.State is not (MakingState.Done or MakingState.CheckFailed))
        {
            Screen.Note(problem);
        }

        ShowMaking();
        Screen.EndArea();
    }

    private void ShowNameAndFolder()
    {
        bool isChanged = Screen.TextField("Name", ref gameName, "StarCatch", mostCharacters: 40);
        isChanged |= Screen.TextField("Put it in", ref parentFolder, GameMaker.ExampleFolder, mostCharacters: 200);
        Screen.Hint("The game gets a folder of its own inside this one.");

        if (Screen.Button("Choose a folder"))
        {
            AskForParentFolder();
        }

        if (isChanged)
        {
            ChangeForm();
        }
    }

    private void ShowMaking()
    {
        switch (maker.State)
        {
            case MakingState.Making:
                Screen.Text("Making the game" + Dots());
                break;

            case MakingState.Checking:
                Screen.Text("The game is made. Now it is built and played for a moment, to see that it runs" + Dots());
                break;

            case MakingState.Done:
                Screen.Text($"Your game is in {maker.GameFolder} and runs.");
                ShowOffers(canPlay: true);
                break;

            case MakingState.CheckFailed:
                Screen.Text(
                    $"The game is made and stays in {maker.GameFolder}, but it did not run. Copy the details and ask for help with them.");
                ShowOffers(canPlay: false);
                ShowDetails(maker.Details);
                break;

            case MakingState.NotMade:
                Screen.Text("The game was not made. Copy the details and ask for help with them.");
                ShowDetails(maker.Details);
                break;

            default:
                break;
        }

        if (maker.State is not MakingState.Making and not MakingState.Checking and not MakingState.Done and not MakingState.CheckFailed)
        {
            Screen.BeginDisabled(problem.Length > 0);

            if (Screen.Button("Make the game"))
            {
                maker.Make(gameName, parentFolder);
                UpdateForm();
            }

            Screen.EndDisabled();
        }
    }

    private void ShowOffers(bool canPlay)
    {
        if (canPlay)
        {
            if (Screen.Button("Play it"))
            {
                Play();
            }

            Screen.SameLine();
        }

        if (Screen.Button("Open its folder"))
        {
            OpenPath(maker.GameFolder!);
        }

        if (canPlay)
        {
            Screen.SameLine();

            if (Screen.Button(AgentButton))
            {
                OpenAgentPageForMadeGame();
            }
        }

        if (player?.State == LaunchState.Building)
        {
            Screen.Text("Starting your game" + Dots());
        }
        else if (player?.State == LaunchState.Failed)
        {
            Screen.Text("Your game did not start. Copy the details and ask for help with them.");
            ShowDetails(player.Details);
        }

        if (agentMessage.Length > 0)
        {
            Screen.Note(agentMessage);
        }
    }

    /// <summary>A button for what went wrong, which is too long to read on the screen.</summary>
    private void ShowDetails(string details)
    {
        if (details.Length > 0 && Screen.Button("Copy the details"))
        {
            window!.CopyText(details);
        }
    }

    private void Play()
    {
        string folder = maker.GameFolder!;

        if (player is null || playedFolder != folder)
        {
            player = new ProgramLauncher(services.Programs, Path.Combine(folder, "src"), folder);
            playedFolder = folder;
        }

        player.Start();
    }

    private void OpenPath(string path)
    {
        agentMessage = services.Open(path) ? "" : $"It could not be opened. It is here: {path}";
    }

    private void AskForParentFolder()
    {
        window!.AskForFile(folderQuestion with { StartPath = Directory.Exists(parentFolder) ? parentFolder : null });
    }

    /// <summary>Takes the folder or the file that the player chose, and the files that were dropped on the window.</summary>
    private void TakeFiles(InputState input)
    {
        foreach (FileAnswer answer in input.FileAnswers)
        {
            if (answer.Path is null)
            {
                continue;
            }

            if (answer.Question == resourceQuestion.Name)
            {
                AddResource(answer.Path);
            }
            else if (answer.Question == agentFolderQuestion.Name)
            {
                agentLocation = answer.Path;
                ChangeAgentForm();
            }
            else
            {
                parentFolder = answer.Path;
                UpdateForm();
            }
        }

        // Elsewhere nobody would see that a file was taken.
        if (Page == ShelfPage.Agent && !maker.IsBusy)
        {
            foreach (DroppedFile file in input.DroppedFiles)
            {
                AddResource(file.Path);
            }
        }
    }

    /// <summary>Looks at the folder and the name again. Only when something changed, so that not every step reads the disk.</summary>
    private void UpdateForm()
    {
        problem = maker.FindProblem(gameName, parentFolder) ?? "";
        string folder = GameFolder;
        pathLine = folder.Length == 0 ? "" : $"The game's folder: {folder}";
    }

    private string Dots()
    {
        return new string('.', 1 + (int)(stepNumber / (stepsPerSecond / 2) % 3));
    }
}
