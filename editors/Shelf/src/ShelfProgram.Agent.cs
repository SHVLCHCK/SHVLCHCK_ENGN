// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <content>The page about AI agents: the steps on the left, and on the right the form that the prompt is made from.</content>
internal sealed partial class ShelfProgram
{
    private const float StepsWidth = 620f;
    private const float DropHeight = 60f;

    /// <summary>The width of the buttons beside a field, and of those that remove a file.</summary>
    private const float BesideWidth = 110f;

    private const int FewestDescriptionLines = 3;
    private const int MostDescriptionLines = 12;

    private const string FirstVersion = "1.0.0.0";
    private const string CopyButton = "Copy game generation prompt";
    private const string DropText = "Drop files here, or click to choose one";

    private const string ResourceLimits =
        "AI agents match an art style only roughly, and most cannot listen to music, so say in a note what it is like. A game takes PNG "
            + "pictures, WAV sounds and .song files of the Soundtrack Editor. A JPG is fine as an example, but MP3 and OGG do not play. "
            + "Only add files that you are allowed to use.";

    private readonly FileQuestion resourceQuestion = new("resource-file", FileQuestionKind.OpenFile);
    private readonly GameResources resources = new();
    private AgentGuide? guide;
    private string guideProblem = "";
    private IReadOnlyList<string> stepTexts = [];
    private string title = "";
    private string subtitle = "";
    private string summary = "";
    private string author = "";
    private string version = FirstVersion;
    private string description = "";
    private string resourceProblem = "";
    private string agentMessage = "";

    /// <summary>Whether the prompt is copied as soon as the game is made.</summary>
    private bool isPromptWaiting;

    /// <summary>The example that waits for the player to say whether it may replace what was written.</summary>
    private PromptExample? askedExample;

    public GameResources Resources => resources;

    private GameDetails Details => new(title.Trim(), subtitle.Trim(), author.Trim(), version.Trim());

    private void OpenAgentPage()
    {
        Page = ShelfPage.Agent;
        agentMessage = "";

        // Read again every time, so that what the document says now is what the page shows.
        try
        {
            guide = AgentGuide.Read(File.ReadAllText(Path.Combine(services.EngineFolder, AgentGuide.RelativePath)));
            stepTexts = [.. guide.Steps.Select((step, index) => $"{index + 1}. {step}")];
            guideProblem = "";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            guide = null;
            stepTexts = [];
            guideProblem = $"The page cannot be shown. {exception.Message}";
        }
    }

    private void ShowAgent()
    {
        ShowSteps();
        Screen.BeginArea("prompt", AreaSide.Rest);
        ShowPromptForm();
        Screen.EndArea();
        AskBeforeReplacing();
    }

    private void ShowSteps()
    {
        Screen.BeginArea("steps", AreaSide.Left, StepsWidth);
        Screen.Heading("Make it with an AI agent");

        if (Screen.Button("Back to the shelf"))
        {
            Page = ShelfPage.Cartridges;
        }

        if (guideProblem.Length > 0)
        {
            Screen.Text(guideProblem);
        }

        foreach (string step in stepTexts)
        {
            Screen.Text(step);
        }

        if (Screen.Button("Open the whole page"))
        {
            OpenPath(Path.Combine(services.EngineFolder, AgentGuide.RelativePath));
        }

        Screen.EndArea();
    }

    private void ShowPromptForm()
    {
        Screen.Heading("Your game");
        Screen.AlignsNamesRight = true;
        Screen.BeginDisabled(isPromptWaiting);
        ShowExampleButtons();
        ShowAboutTheGame();
        ShowResources();
        ShowFileNameAndLocation();
        Screen.EndDisabled();
        Screen.AlignsNamesRight = false;
        ShowCopyButton();
    }

    private void ShowExampleButtons()
    {
        foreach (PromptExample example in guide?.Examples ?? [])
        {
            if (!Screen.Button($"Fill in an example: {example.Label}"))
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
            (gameName, example.Name),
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
        gameName = example.Name;
        ChangeForm();
    }

    /// <summary>The fields about the game itself. A star marks those that have to be filled in.</summary>
    private void ShowAboutTheGame()
    {
        bool isChanged = Screen.TextField("Game title *", ref title, "My Great Game!", mostCharacters: 40);
        isChanged |= Screen.TextField("Game subtitle", ref subtitle, "A line under the title", mostCharacters: 60);
        isChanged |= Screen.TextField("Game summary", ref summary, "Catch falling stars with a basket", mostCharacters: 200);
        isChanged |= Screen.TextField("Author *", ref author, "Your name", mostCharacters: 60);
        Screen.Hint("The name that players see as the maker.");
        isChanged |= Screen.TextField("Version *", ref version, FirstVersion, mostCharacters: 20);
        isChanged |= Screen.TextArea(
            "Game description",
            ref description,
            "What happens, how you win or lose, how it looks, and the keys.",
            FewestDescriptionLines,
            mostCharacters: 20000,
            MostDescriptionLines,
            isNameBeside: true);

        if (isChanged)
        {
            agentMessage = "";
        }
    }

    private void ShowResources()
    {
        OwnControl drop = Screen.AddNamedOwnControl("Game resources", DropHeight);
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
        Screen.LeaveRoomRight(BesideWidth);
        isChanged |= Screen.TextField(file.NoteControl, ref file.Note, "Such as: the main character", mostCharacters: 300);
        Screen.SameLine();
        Screen.SetNextWidth(BesideWidth);
        bool isRemoved = Screen.Button(file.RemoveControl);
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

    private void ShowFileNameAndLocation()
    {
        Screen.LeaveRoomRight(BesideWidth);
        bool isChanged = Screen.TextField("Filename *", ref gameName, "MyGreatGame", mostCharacters: 40);
        Screen.Hint("The name of the game's folder and program.");
        Screen.SameLine();
        Screen.SetNextWidth(BesideWidth);
        Screen.BeginDisabled(title.Trim().Length == 0);

        if (Screen.Button("From title"))
        {
            gameName = GameFileName.FromTitle(title);
            isChanged = true;
        }

        Screen.EndDisabled();
        Screen.LeaveRoomRight(BesideWidth);
        isChanged |= Screen.TextField("Location *", ref parentFolder, GameMaker.ExampleFolder, mostCharacters: 200);
        Screen.Hint("The game gets a folder of its own inside this one.");
        Screen.SameLine();
        Screen.SetNextWidth(BesideWidth);

        if (Screen.Button("Choose"))
        {
            AskForParentFolder();
        }

        if (isChanged)
        {
            ChangeForm();
        }
    }

    private void ShowCopyButton()
    {
        if (pathLine.Length > 0)
        {
            Screen.Text(pathLine);
        }

        Screen.Note("Fields with * have to be filled in.");
        string missing = isPromptWaiting ? "" : FindMissing();
        Screen.BeginDisabled(isPromptWaiting || missing.Length > 0);

        if (Screen.Button(CopyButton))
        {
            GeneratePrompt();
        }

        Screen.EndDisabled();

        if (missing.Length > 0)
        {
            Screen.Note(missing);
        }

        ShowPromptProgress();
    }

    private void ShowPromptProgress()
    {
        if (isPromptWaiting)
        {
            Screen.Text("Making your game first. The prompt is copied when it is ready, after about a minute" + Dots());
            return;
        }

        if (agentMessage.Length > 0)
        {
            Screen.Note(agentMessage);
        }

        if (maker.State is MakingState.NotMade or MakingState.CheckFailed)
        {
            ShowDetails(maker.Details);
        }

        if (isExistingGame && Screen.Button("Open the game's folder"))
        {
            OpenPath(GameFolder);
        }
    }

    /// <summary>What still has to be filled in before the prompt can be copied, or an empty text.</summary>
    private string FindMissing()
    {
        if (guide is null)
        {
            return guideProblem;
        }

        if (title.Trim().Length == 0)
        {
            return "Give your game a title.";
        }

        if (author.Trim().Length == 0)
        {
            return "Write who the author is.";
        }

        if (!GameDetails.IsAuthor(author.Trim()))
        {
            return "The author can have up to 60 letters, digits, spaces and . , & ' -, with a letter or digit at each end.";
        }

        if (!GameDetails.IsVersion(version.Trim()))
        {
            return $"Write the version as three or four numbers, such as {FirstVersion}.";
        }

        if (gameName.Length == 0)
        {
            return "Write a filename, or choose From title.";
        }

        // A folder that already has this game is fine here, although a new game could not be made in it.
        return isExistingGame ? "" : problem;
    }

    /// <summary>Makes the game first when there is none, because the files and the AI agent need its folder.</summary>
    private void GeneratePrompt()
    {
        agentMessage = "";

        // The folder may have changed since the last look, such as by the AI agent.
        UpdateForm();

        if (isExistingGame)
        {
            // A game from another day may have been changed since, so its files are left to the AI agent.
            FinishPrompt(isNewGame: maker.GameFolder == GameFolder);
            return;
        }

        GameDetails details = Details;
        isPromptWaiting = maker.Make(gameName, parentFolder, folder => details.WriteInto(folder));
    }

    /// <summary>Copies the prompt once the game that it waits for is made.</summary>
    private void StepPrompt()
    {
        if (!isPromptWaiting || maker.IsBusy)
        {
            return;
        }

        isPromptWaiting = false;

        if (maker.State == MakingState.NotMade)
        {
            agentMessage = "The game was not made. Copy the details and ask for help with them.";
            return;
        }

        FinishPrompt(isNewGame: true);

        if (maker.State == MakingState.CheckFailed)
        {
            agentMessage += " The new game did not run, so send the details along when you ask for help.";
        }
    }

    /// <summary>Puts the files and the details into the game's folder, and copies the prompt.</summary>
    /// <param name="isNewGame">Whether this shelf made the game, so that it may change its title and version.</param>
    private void FinishPrompt(bool isNewGame)
    {
        try
        {
            IReadOnlyList<string> resourceLines = resources.CopyInto(GameFolder);
            string lettersMissing = isNewGame ? Details.WriteInto(GameFolder) : "";
            window!.CopyText(guide!.Fill(CreatePromptValues(resourceLines)));
            agentMessage = $"Copied. Open the game's folder in your AI agent, and paste it there. {lettersMissing}".TrimEnd();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            agentMessage = $"The prompt was not copied. {exception.Message}";
        }
    }

    private PromptValues CreatePromptValues(IReadOnlyList<string> resourceLines)
    {
        GameDetails details = Details;
        return new PromptValues
        {
            Title = details.Title,
            Subtitle = details.Subtitle,
            Summary = summary,
            Description = description,
            Resources = resourceLines,
            Author = details.Author,
            Version = details.Version,
            Name = gameName,
            EngineFolder = services.EngineFolder,
            GameFolder = GameFolder,
        };
    }

    private void AddResource(string path)
    {
        resourceProblem = resources.Add(path);
        agentMessage = "";
    }
}
