// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <content>The page about AI agents: what is needed, and the form that the prompt is made from.</content>
internal sealed partial class ShelfProgram
{
    /// <summary>The width of a name beside the first box of a line, so that the boxes stand under each other.</summary>
    private const float NameWidth = 110f;

    /// <summary>The width of the name beside the second box of a line.</summary>
    private const float SecondNameWidth = 80f;

    /// <summary>The room above and below a line across the page.</summary>
    private const float BlankLine = 10f;

    private const float ExampleWidth = 130f;

    /// <summary>How far the box for the short intro stands to the right of the other one.</summary>
    private const float ShortIntroIndent = 24f;

    private const float DropHeight = 60f;

    /// <summary>The width of the button beside the filename, and of those that remove a file.</summary>
    private const float BesideWidth = 110f;

    private const int FewestDescriptionLines = 3;
    private const int MostDescriptionLines = 12;

    private const string AgentPageTitle = "SHVLCHCK: Create a new game";
    private const string PageHeading = "Create a new game";
    private const string LinkSentence = "You can read more about this process";
    private const string LinkWords = "here";
    private const string ResourcesName = "Resources";

    /// <summary>As many digits as the field of the version shows.</summary>
    private const string VersionSample = "000000000000000";

    private const string ResourceKinds =
        "• Design documents (.txt, .pdf)\n"
            + "• Items the engine can use directly (.png / .wav, .song)\n"
            + "• Items the engine can use as examples (.jpg, .gif, .bmp, .webp / .mp3, .ogg, .flac, .m4a, .mid)\n\n"
            + "Details can be specified via notes (e.g., \"The mood of the sky, for the last level\")";

    private const string FirstVersion = "1.0.0.0";
    private const string DropText = "Drop files here, or click to choose one";

    private const string PageAddress = "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/New-Game-Prompt.html";
    private const string SdkAddress = "https://dotnet.microsoft.com/en-us/download/dotnet/11.0";
    private const string ExportAddress = "https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/Exporting.html#what-you-need";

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
    private bool showsResourceKinds;

    /// <summary>The counter under "Resources", made only when the number of files changes.</summary>
    private string resourceCount = "";
    private int countedResources = -1;

    /// <summary>The example that waits for the player to say whether it may replace what was written.</summary>
    private PromptExample? askedExample;

    public GameResources Resources => resources;

    /// <summary>Gets the intro that the player chose for the game, or null for none.</summary>
    public EngineIntroLength? ChosenIntro =>
        includesIntro ? usesShortIntro ? EngineIntroLength.Short : EngineIntroLength.Full : null;

    private GameDetails Details =>
        new(title.Trim(), subtitle.Trim(), author.Trim(), version.Trim()) { EngineIntro = ChosenIntro };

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
        Screen.BeginArea("prompt", AreaSide.Rest);
        ShowTop();
        ShowLine();
        ShowRequirements();
        ShowLine();
        ShowGameForm();
        Screen.EndArea();
        AskBeforeReplacing();
        ShowResourceKinds();
    }

    /// <summary>A line across the page with a blank line above and below it.</summary>
    private void ShowLine()
    {
        Screen.Space(BlankLine);
        Screen.Separator();
        Screen.Space(BlankLine);
    }

    private void ShowTop()
    {
        if (Screen.Button("Back to the shelf"))
        {
            Page = ShelfPage.Cartridges;
        }

        Screen.Hint("Returns to the cartridges. What you wrote stays. Escape does the same.");
        float room = Screen.GetFreeWidth();
        Screen.Indent((room - (Screen.MeasureHeading(PageHeading).X / Screen.Scale)) / 2f);
        Screen.Heading(PageHeading);
        float sentence = (Screen.MeasureText(LinkSentence).X + Screen.MeasureText(LinkWords).X) / Screen.Scale;
        Screen.Indent((room - sentence - Screen.Style.Sizes.Spacing) / 2f);
        ShowTextWithLink(LinkSentence, LinkWords, PageAddress, "Opens the page about AI agents in your browser.");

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
        float room = Screen.GetFreeWidth();
        Screen.BeginDisabled(maker.IsBusy);
        ShowGameHeading(room);
        Screen.AlignsNamesRight = true;
        ShowAboutTheGame(room);
        ShowFileName();
        ShowLocation();
        ShowResources();
        ShowIntroChoice();
        Screen.EndDisabled();
        Screen.AlignsNamesRight = false;
        ShowCopyButton();
    }

    /// <summary>The heading, with the button for the example at the far right of its line.</summary>
    private void ShowGameHeading(float room)
    {
        Screen.Heading("Game");

        if (guide?.Examples is not [PromptExample example, ..])
        {
            return;
        }

        float headingWidth = Screen.MeasureHeading("Game").X / Screen.Scale;
        Screen.SameLine();
        Screen.Indent(room - headingWidth - ExampleWidth - Screen.Style.Sizes.Spacing);
        Screen.SetNextWidth(ExampleWidth);
        bool isPressed = Screen.Button("Example game");
        Screen.Hint("Writes a finished idea, a mini golf game, into the form. It asks before it writes over what you wrote.");

        if (!isPressed)
        {
            return;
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
    private void ShowAboutTheGame(float room)
    {
        bool isChanged = ShowTitleAndSubtitle(room);
        Screen.SetNextNameWidth(NameWidth);
        isChanged |= Screen.TextField("Summary", ref summary, "Catch falling stars with a basket", mostCharacters: 200);
        Screen.Hint("What the player does, in a sentence or two.");
        Screen.SetNextNameWidth(NameWidth);
        isChanged |= Screen.TextArea(
            "Description",
            ref description,
            "What happens, how you win or lose, how it looks, and the keys.",
            FewestDescriptionLines,
            mostCharacters: 20000,
            MostDescriptionLines,
            isNameBeside: true);
        Screen.Hint("Everything else about your game. Enter begins a new line.");
        isChanged |= ShowAuthorAndVersion(room);

        if (isChanged)
        {
            agentMessage = "";
            createProblem = "";
        }
    }

    /// <summary>The two boxes are always equally wide.</summary>
    private bool ShowTitleAndSubtitle(float room)
    {
        float box = MathF.Max(1f, (room - NameWidth - SecondNameWidth - Screen.Style.Sizes.Spacing) / 2f);
        Screen.SetNextWidth(NameWidth + box);
        Screen.SetNextNameWidth(NameWidth);
        bool isChanged = Screen.TextField("Title *", ref title, "My Great Game!", mostCharacters: 40);
        Screen.Hint("The name that players see.");
        Screen.SameLine();
        Screen.SetNextWidth(SecondNameWidth + box);
        Screen.SetNextNameWidth(SecondNameWidth);
        isChanged |= Screen.TextField("Subtitle", ref subtitle, "A line under the title", mostCharacters: 60);
        Screen.Hint("A line below the title on the title screen. It may stay empty.");
        return isChanged;
    }

    /// <summary>The box of the version shows 15 characters, and the author gets the rest of the line.</summary>
    private bool ShowAuthorAndVersion(float room)
    {
        float versionWidth = SecondNameWidth + (Screen.MeasureText(VersionSample).X / Screen.Scale)
            + (2 * Screen.Style.Sizes.ControlPadding);
        Screen.SetNextWidth(MathF.Max(1f, room - versionWidth - Screen.Style.Sizes.Spacing));
        Screen.SetNextNameWidth(NameWidth);
        bool isChanged = Screen.TextField("Author *", ref author, "Your name", mostCharacters: 60);
        Screen.Hint("The name that players see as the maker.");
        Screen.SameLine();
        Screen.SetNextWidth(versionWidth);
        Screen.SetNextNameWidth(SecondNameWidth);
        isChanged |= Screen.TextField("Version *", ref version, FirstVersion, mostCharacters: 20);
        Screen.Hint("The version of your game, as three or four numbers.");
        return isChanged;
    }

    private void ShowResources()
    {
        Screen.LeaveRoomRight(Screen.Style.Sizes.ControlHeight);
        Screen.SetNextNameWidth(NameWidth);
        OwnControl drop = Screen.AddNamedOwnControl(ResourcesName, DropHeight);
        Screen.Hint("Files for the game, such as pictures and sounds. They are copied into its folder, and the prompt lists them.");
        PaintDropBox(drop);
        PaintResourceCount(drop);

        if (drop.WasClicked)
        {
            window!.AskForFile(resourceQuestion);
        }

        Screen.SameLine();

        if (Screen.InfoButton("About resources"))
        {
            showsResourceKinds = true;
        }

        Screen.Hint("Which files you can attach.");
        ShowResourceList();

        if (resourceProblem.Length > 0)
        {
            Screen.Note(resourceProblem);
        }
    }

    private void ShowResourceList()
    {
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
    }

    /// <summary>How many files are attached and how many fit, in the middle under the word "Resources".</summary>
    private void PaintResourceCount(in OwnControl drop)
    {
        if (countedResources != resources.Files.Count)
        {
            countedResources = resources.Files.Count;
            resourceCount = $"{countedResources}/{GameResources.MostFiles}";
        }

        float scale = Screen.Scale;
        float nameWidth = Screen.MeasureText(ResourcesName).X;
        float middle = drop.Area.Left - (Screen.Style.Sizes.Spacing * scale) - (nameWidth / 2f);
        float left = middle - (Screen.MeasureText(resourceCount).X / 2f);
        float top = drop.Area.Top + (Screen.Style.Sizes.ControlHeight * scale);
        Screen.PaintText(resourceCount, new(MathF.Round(left), MathF.Round(top)), Screen.Style.Colors.FaintText);
    }

    private void ShowResourceKinds()
    {
        if (!showsResourceKinds)
        {
            return;
        }

        if (Screen.Question("resource-kinds", "Types of resources you can attach:", ResourceKinds, ["Close"]) is not null)
        {
            showsResourceKinds = false;
        }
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
        Screen.Indent(NameWidth);
        bool isChanged = Screen.CheckBox("Include engine intro", ref includesIntro);
        Screen.Hint("The game shows the engine's intro video when it starts. Any key skips it.");

        if (includesIntro)
        {
            Screen.Indent(NameWidth + ShortIntroIndent);
            isChanged |= Screen.CheckBox("Use short intro", ref usesShortIntro);
            Screen.Hint("Shows the shorter video in place of the full one.");
        }

        if (isChanged)
        {
            agentMessage = "";
        }
    }

    private void AddResource(string path)
    {
        resourceProblem = resources.Add(path);
        agentMessage = "";
    }
}
