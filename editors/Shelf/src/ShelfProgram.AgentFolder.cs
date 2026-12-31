// 261230_code
// 261230_documentation
using System.Text.Json;
using Shvlchck.Core;

namespace Shvlchck.Editors.Shelf;

/// <content>The part of the page about AI agents that makes the game's folder, opens it and copies the prompt.</content>
internal sealed partial class ShelfProgram
{
    private const string CreateButton = "Create";
    private const string OpenButton = "Open";
    private const string CopyButton = "Copy game generation prompt";
    private const string FolderButton = "Choose a folder";
    private const float CreateWidth = 90f;
    private const float OpenWidth = 80f;

    private readonly FileQuestion agentFolderQuestion = new("agent-folder", FileQuestionKind.ChooseFolder);
    private string agentFileName = "";
    private string agentLocation = "";
    private string agentMessage = "";

    /// <summary>Why "Create" did nothing, or an empty text.</summary>
    private string createProblem = "";

    /// <summary>What the game's letters cannot show of the title, from the making of the game.</summary>
    private string lettersMissing = "";

    /// <summary>What keeps the location from being used, or an empty text.</summary>
    private string locationProblem = "";

    /// <summary>What keeps a new game from being made in the folder, or an empty text.</summary>
    private string agentProblem = "";

    /// <summary>The folder that "Open" shows, or an empty text while there is none.</summary>
    private string folderToOpen = "";

    /// <summary>Whether the game's folder has a game of the engine, so that a prompt can be copied for it.</summary>
    private bool isGameThere;

    public string CreateProblem => createProblem;

    public string AgentFileName => agentFileName;

    public string AgentLocation => agentLocation;

    /// <summary>Gets the whole path of the folder that "Create" makes, or an empty text while there is none.</summary>
    public string AgentGameFolder => GameMaker.FindGameFolder(agentFileName, agentLocation) ?? "";

    private bool IsMadeHere => maker.GameFolder == AgentGameFolder && AgentGameFolder.Length > 0;

    /// <summary>Looks at the folder again. Only when something changed, so that not every step reads the disk.</summary>
    private void UpdateAgentForm()
    {
        locationProblem = maker.FindLocationProblem(agentLocation) ?? "";
        agentProblem = maker.FindProblem(agentFileName, agentLocation) ?? "";
        string folder = locationProblem.Length == 0 ? AgentGameFolder : "";
        isGameThere = folder.Length > 0
            && File.Exists(Path.Combine(folder, "engine-folder.txt"))
            && !(maker.State == MakingState.NotMade && IsMadeHere);
        folderToOpen = FindFolderToOpen(folder);
    }

    private string FindFolderToOpen(string gameFolder)
    {
        if (locationProblem.Length > 0)
        {
            return "";
        }

        if (gameFolder.Length > 0 && Directory.Exists(gameFolder))
        {
            return gameFolder;
        }

        return Directory.Exists(agentLocation.Trim()) ? agentLocation.Trim() : "";
    }

    /// <summary>The filename or the location is another one now, so what was said about the last game no longer fits.</summary>
    private void ChangeAgentForm()
    {
        maker.Forget();
        agentMessage = "";
        createProblem = "";
        lettersMissing = "";
        UpdateAgentForm();
    }

    private void ShowFileName()
    {
        Screen.LeaveRoomRight(BesideWidth);
        Screen.SetNextNameWidth(NameWidth);
        bool isChanged = Screen.TextField("Filename *", ref agentFileName, "MyGreatGame", mostCharacters: 40);
        Screen.Hint("The name of the game's folder and program: a capital letter first, then only letters and digits.");
        Screen.SameLine();
        Screen.SetNextWidth(BesideWidth);
        Screen.BeginDisabled(title.Trim().Length == 0);

        if (Screen.Button("From title"))
        {
            agentFileName = GameFileName.FromTitle(title);
            isChanged = true;
        }

        Screen.Hint("Makes the filename from the title.");
        Screen.EndDisabled();

        if (isChanged)
        {
            ChangeAgentForm();
        }
    }

    private void ShowLocation()
    {
        float side = Screen.Style.Sizes.ControlHeight;
        Screen.LeaveRoomRight(side + CreateWidth + OpenWidth + (2 * Screen.Style.Sizes.Spacing));
        Screen.SetNextNameWidth(NameWidth);
        bool isChanged = Screen.TextField("Location *", ref agentLocation, GameMaker.ExampleFolder, mostCharacters: 200);
        Screen.Hint("The folder that your game's own folder goes into.");
        Screen.SameLine();

        if (ShowFolderButton(FolderButton, side, "Chooses the location in a window of your system."))
        {
            window!.AskForFile(agentFolderQuestion with { StartPath = Directory.Exists(agentLocation) ? agentLocation : null });
        }

        if (isChanged)
        {
            ChangeAgentForm();
        }

        ShowCreateButton();
        ShowOpenButton();
        ShowFolderState();

        if (createProblem.Length > 0)
        {
            Screen.Note(createProblem);
        }
    }

    private void ShowCreateButton()
    {
        Screen.SameLine();
        Screen.SetNextWidth(CreateWidth);
        Screen.BeginDisabled(locationProblem.Length > 0 || isGameThere);

        if (Screen.Button(CreateButton))
        {
            CreateGame();
        }

        Screen.Hint("Makes the game's folder with a small game that works, which takes about a minute. Nothing is written over.");
        Screen.EndDisabled();
    }

    private void ShowOpenButton()
    {
        Screen.SameLine();
        Screen.SetNextWidth(OpenWidth);
        Screen.BeginDisabled(folderToOpen.Length == 0);

        if (Screen.Button(OpenButton))
        {
            OpenPath(folderToOpen);
        }

        Screen.Hint(OperatingSystem.IsMacOS() ? "Shows the folder in Finder." : "Shows the folder in Explorer.");
        Screen.EndDisabled();
    }

    /// <summary>What happens to the game's folder, below the buttons that change it.</summary>
    private void ShowFolderState()
    {
        if (agentLocation.Trim().Length > 0 && locationProblem.Length > 0)
        {
            Screen.Note(locationProblem);
            return;
        }

        if (AgentGameFolder.Length > 0)
        {
            Screen.Note($"The game's folder: {AgentGameFolder}");
        }

        MakingState state = IsMadeHere ? maker.State : MakingState.Idle;

        switch (state)
        {
            case MakingState.Making:
                Screen.Text("Making your game. This takes about a minute" + Dots());
                break;

            case MakingState.Checking:
                Screen.Text("The game is made. Now it is built and played for a moment, to see that it runs" + Dots());
                break;

            case MakingState.Done:
                Screen.Text($"Your game is made and runs. {lettersMissing}".TrimEnd());
                break;

            case MakingState.CheckFailed:
                Screen.Text("The game is made, but it did not run. Copy the details and send them along when you ask for help.");
                ShowDetails(maker.Details);
                break;

            case MakingState.NotMade:
                Screen.Text("The game was not made. Copy the details and ask for help with them.");
                ShowDetails(maker.Details);
                break;

            default:
                if (isGameThere)
                {
                    Screen.Note("This folder has a game already. It stays as it is, and you can copy the prompt for it.");
                }

                break;
        }
    }

    private void ShowCopyButton()
    {
        string missing = FindMissing();
        Screen.BeginDisabled(maker.IsBusy || !isGameThere || missing.Length > 0);

        if (Screen.Button(CopyButton))
        {
            CopyPrompt();
        }

        Screen.Hint(FindCopyHint(missing));
        Screen.EndDisabled();

        if (agentMessage.Length > 0)
        {
            Screen.Note(agentMessage);
        }
    }

    /// <summary>A pale button says why it is pale.</summary>
    private string FindCopyHint(string missing)
    {
        if (missing.Length > 0)
        {
            return missing;
        }

        return isGameThere ? "Copies the text that you paste into your AI agent." : "Choose Create first, so that there is a game for the prompt.";
    }

    /// <summary>What still has to be filled in before the game can be made or the prompt copied, or an empty text.</summary>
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

        if (agentFileName.Length == 0)
        {
            return "Write a filename, or choose From title.";
        }

        if (locationProblem.Length > 0)
        {
            return locationProblem;
        }

        // A folder that already has this game is fine here, although a new game could not be made in it.
        return isGameThere ? "" : agentProblem;
    }

    private void CreateGame()
    {
        // The folder may have changed since the last look, such as by the AI agent.
        UpdateAgentForm();
        agentMessage = "";
        createProblem = FindMissing();
        lettersMissing = "";

        if (createProblem.Length > 0 || isGameThere)
        {
            return;
        }

        GameDetails details = Details;
        maker.Make(agentFileName, agentLocation, folder => lettersMissing = details.WriteInto(folder));
    }

    /// <summary>Puts the files and the details into the game's folder, and copies the prompt.</summary>
    private void CopyPrompt()
    {
        UpdateAgentForm();

        if (!isGameThere || FindMissing().Length > 0)
        {
            agentMessage = "The prompt was not copied. The game's folder has changed since you made it.";
            return;
        }

        try
        {
            IReadOnlyList<string> resourceLines = resources.CopyInto(AgentGameFolder);

            // A game from another day may have been changed since, so its files are left to the AI agent.
            string letters = IsMadeHere ? Details.WriteInto(AgentGameFolder) : "";
            window!.CopyText(guide!.Fill(CreatePromptValues(resourceLines)));
            agentMessage = $"Copied. Open the game's folder in your AI agent, and paste it there. {letters}".TrimEnd();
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
            EngineIntro = details.EngineIntro,
            Name = agentFileName,
            EngineFolder = services.EngineFolder,
            GameFolder = AgentGameFolder,
        };
    }
}
