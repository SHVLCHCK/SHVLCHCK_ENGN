// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <content>The page about AI agents: what is needed, and the form that the prompt is made from.</content>
internal sealed partial class ShelfProgram
{
    private const float PageWidth = 880f;
    private const float DropHeight = 60f;

    /// <summary>The width of the button beside the filename, and of those that remove a file.</summary>
    private const float BesideWidth = 110f;

    private const int FewestDescriptionLines = 3;
    private const int MostDescriptionLines = 12;

    private const string FirstVersion = "1.0.0.0";
    private const string DropText = "Drop files here, or click to choose one";

    private const string PageAddress = "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/New-Game-Prompt.html";
    private const string SdkAddress = "https://dotnet.microsoft.com/en-us/download/dotnet/11.0";
    private const string ExportAddress = "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/Exporting.html#what-you-need";

    private const string ResourceLimits =
        "AI agents match an art style only roughly, and most cannot listen to music, so say in a note what it is like. A game takes PNG "
            + "pictures, WAV sounds and .song files of the Soundtrack Editor. A JPG is fine as an example, but MP3 and OGG do not play. "
            + "Only add files that you are allowed to use.";

    private readonly FileQuestion resourceQuestion = new("resource-file", FileQuestionKind.OpenFile);
    private readonly GameResources resources = new();
    private AgentGuide? guide;
    private string guideProblem = "";
    private string title = "";
    private string subtitle = "";
    private string summary = "";
    private string author = "";
    private string version = FirstVersion;
    private string description = "";
    private string resourceProblem = "";
    private bool includesIntro;
    private bool usesShortIntro;

    /// <summary>The example that waits for the player to say whether it may replace what was written.</summary>
    private PromptExample? askedExample;

    public GameResources Resources => resources;

    /// <summary>Gets the intro that the player chose for the game.</summary>
    public EngineIntro ChosenIntro =>
        includesIntro ? usesShortIntro ? EngineIntro.Short : EngineIntro.Full : EngineIntro.None;

    private GameDetails Details => new(title.Trim(), subtitle.Trim(), author.Trim(), version.Trim());

    private void OpenAgentPage()
    {
        Page = ShelfPage.Agent;
        agentMessage = "";
        UpdateAgentForm();

        // Read again every time, so that what the document says now is what the page uses.
        try
        {
            guide = AgentGuide.Read(File.ReadAllText(Path.Combine(services.EngineFolder, AgentGuide.RelativePath)));
            guideProblem = "";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            guide = null;
            guideProblem = $"A prompt cannot be made. {exception.Message}";
        }
    }

    /// <summary>The page for a game that was just made goes on with its filename and location.</summary>
    private void OpenAgentPageForMadeGame()
    {
        agentFileName = Path.GetFileName(maker.GameFolder!);
        agentLocation = Path.GetDirectoryName(maker.GameFolder!) ?? "";
        OpenAgentPage();
    }

    private void ShowAgent()
    {
        Screen.BeginArea("prompt", AreaSide.Left, PageWidth, options: AreaOptions.FixedSize | AreaOptions.NoLine);
        ShowTop();
        ShowRequirements();
        Screen.Separator();
        ShowGameForm();
        Screen.EndArea();
        AskBeforeReplacing();
    }

    private void ShowTop()
    {
        Screen.Heading("Make it with an AI agent");

        if (Screen.Button("Back to the shelf"))
        {
            Page = ShelfPage.Cartridges;
        }

        Screen.Hint("Returns to the cartridges. What you wrote stays. Escape does the same.");
        ShowTextWithLink("You can read more about this process", "here", PageAddress, "Opens the page about AI agents in your browser.");

        if (guideProblem.Length > 0)
        {
            Screen.Note(guideProblem);
        }
    }

    private void ShowRequirements()
    {
        Screen.Heading("Requirements");
        Screen.Text("• Windows or macOS (Apple Silicon)");
        ShowTextWithLink("•", ".NET 11 SDK", SdkAddress, "Opens the download page of the .NET 11 SDK in your browser.");
        Screen.Text("• An AI agent (Claude, ChatGPT, etc.)");
        ShowTextWithLink(
            "• Visual Studio (Windows) or Xcode command line tools (macOS) to",
            "export games",
            ExportAddress,
            "Opens what an export needs in your browser. You only need it to give your game to others.");
    }

    private void ShowGameForm()
    {
        Screen.Heading("The game");
        Screen.AlignsNamesRight = true;
        Screen.BeginDisabled(maker.IsBusy);
        ShowExampleButtons();
        ShowAboutTheGame();
        ShowFileName();
        ShowLocation();
        ShowResources();
        ShowIntroChoice();
        Screen.EndDisabled();
        Screen.AlignsNamesRight = false;
        ShowCopyButton();
    }

    private void ShowExampleButtons()
    {
        foreach (PromptExample example in guide?.Examples ?? [])
        {
            bool isPressed = Screen.Button($"Fill in an example: {example.Label}");
            Screen.Hint("Writes a finished idea into the form, which you can change. It asks before it writes over what you wrote.");

            if (!isPressed)
            {
                continue;
            }

            if (WouldReplace(example))
            {
                askedExample = example;
            }
            else
            {
                FillIn(example);
            }
        }
    }

    /// <summary>Whether the example would write over something that the player wrote.</summary>
    private bool WouldReplace(PromptExample example)
    {
        (string Written, string Offered)[] fields =
        [
            (title, example.Title),
            (subtitle, example.Subtitle),
            (summary, example.Summary),
            (description, example.Description),
            (agentFileName, example.Name),
        ];

        return fields.Any(field => field.Written.Trim().Length > 0 && field.Written != field.Offered);
    }

    private void AskBeforeReplacing()
    {
        if (askedExample is null)
        {
            return;
        }

        int? answer = Screen.Question(
            "replace-with-example",
            "Replace what you wrote?",
            "The example writes over the title, subtitle, summary, description and filename.",
            ["Replace", "Keep mine"]);

        if (answer is null)
        {
            return;
        }

        if (answer == 0)
        {
            FillIn(askedExample);
        }

        askedExample = null;
    }

    /// <summary>The author, the version, the location and the files stay as they are.</summary>
    private void FillIn(PromptExample example)
    {
        title = example.Title;
        subtitle = example.Subtitle;
        summary = example.Summary;
        description = example.Description;
        agentFileName = example.Name;
        ChangeAgentForm();
    }

    /// <summary>The fields about the game itself. A star marks those that have to be filled in.</summary>
    private void ShowAboutTheGame()
    {
        bool isChanged = Screen.TextField("Title *", ref title, "My Great Game!", mostCharacters: 40);
        Screen.Hint("The name that players see.");
        isChanged |= Screen.TextField("Subtitle", ref subtitle, "A line under the title", mostCharacters: 60);
        Screen.Hint("A line below the title on the title screen. It may stay empty.");
        isChanged |= Screen.TextField("Summary", ref summary, "Catch falling stars with a basket", mostCharacters: 200);
        Screen.Hint("What the player does, in a sentence or two.");
        isChanged |= Screen.TextArea(
            "Description",
            ref description,
            "What happens, how you win or lose, how it looks, and the keys.",
            FewestDescriptionLines,
            mostCharacters: 20000,
            MostDescriptionLines,
            isNameBeside: true);
        Screen.Hint("Everything else about your game. Enter begins a new line.");
        isChanged |= Screen.TextField("Author *", ref author, "Your name", mostCharacters: 60);
        Screen.Hint("The name that players see as the maker.");
        isChanged |= Screen.TextField("Version *", ref version, FirstVersion, mostCharacters: 20);
        Screen.Hint("The version of your game, as three or four numbers.");

        if (isChanged)
        {
            agentMessage = "";
        }
    }

    private void ShowResources()
    {
        OwnControl drop = Screen.AddNamedOwnControl("Resources", DropHeight);
        Screen.Hint("Files for the game, such as pictures and sounds. They are copied into its folder, and the prompt lists them.");
        PaintDropBox(drop);

        if (drop.WasClicked)
        {
            window!.AskForFile(resourceQuestion);
        }

        GameResource? removed = null;

        for (int index = 0; index < resources.Files.Count; index++)
        {
            Screen.BeginNames(index);
            removed = ShowResource(resources.Files[index]) ? resources.Files[index] : removed;
            Screen.EndNames();
        }

        if (removed is not null)
        {
            resources.Remove(removed);
            agentMessage = "";
        }

        if (resourceProblem.Length > 0)
        {
            Screen.Note(resourceProblem);
        }

        Screen.Note(ResourceLimits);
    }

    /// <returns>True when the player wants the file removed.</returns>
    private bool ShowResource(GameResource file)
    {
        bool isChanged = Screen.Choice(file.PurposeControl, GameResources.PurposeNames, ref file.Purpose);
        Screen.Hint("What the AI agent is to do with this file.");
        Screen.LeaveRoomRight(BesideWidth);
        isChanged |= Screen.TextField(file.NoteControl, ref file.Note, "Such as: the main character", mostCharacters: 300);
        Screen.Hint("Anything that the AI agent should know about this file.");
        Screen.SameLine();
        Screen.SetNextWidth(BesideWidth);
        bool isRemoved = Screen.Button(file.RemoveControl);
        Screen.Hint("Takes the file off the list. The file itself stays where it is.");
        string warning = file.FindWarning();

        if (warning.Length > 0)
        {
            Screen.Note(warning);
        }

        if (isChanged)
        {
            agentMessage = "";
        }

        return isRemoved;
    }

    private void PaintDropBox(in OwnControl drop)
    {
        PanelColors colors = Screen.Style.Colors;
        Screen.PaintBox(drop.Area, drop.IsHovered ? colors.Text : colors.Line, hasRoundCorners: true);
        float line = MathF.Max(1f, MathF.Round(Screen.Scale));
        Screen.PaintBox(drop.Area.Shrink(line), drop.IsHovered ? colors.Hovered : colors.Field, hasRoundCorners: true);
        var size = Screen.MeasureText(DropText);
        Screen.PaintText(
            DropText,
            new(MathF.Round(drop.Area.Center.X - (size.X / 2f)), MathF.Round(drop.Area.Center.Y - (size.Y / 2f))),
            colors.FaintText);
    }

    /// <summary>The box for the short intro only shows while the intro is wanted.</summary>
    private void ShowIntroChoice()
    {
        if (!services.OffersEngineIntro)
        {
            return;
        }

        Screen.CheckBox("Include engine intro", ref includesIntro);
        Screen.Hint("The game shows the engine's intro video when it starts. Any key skips it.");

        if (!includesIntro)
        {
            return;
        }

        Screen.Text("      ");
        Screen.SameLine();
        Screen.CheckBox("Use short intro", ref usesShortIntro);
        Screen.Hint("Shows the shorter video in place of the full one.");
    }

    private void AddResource(string path)
    {
        resourceProblem = resources.Add(path);
        agentMessage = "";
    }
}
