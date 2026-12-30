// 261230_code
// 261228_documentation
using System.ComponentModel;
using System.Text.Json;
using Shvlchck.Cli.New;

namespace Shvlchck.Editors.Shelf;

/// <summary>Where the making of a new game is.</summary>
internal enum MakingState
{
    Idle,
    Making,
    Checking,
    Done,
    NotMade,
    CheckFailed,
}

/// <summary>
/// Makes a new game with the new command of tools/Shvlchck.Cli, so that both always do the same, and then builds it and plays a few
/// steps without a window.
/// </summary>
internal sealed class GameMaker(IProgramStarter programs, string engineFolder)
{
    /// <summary>One second of play, at 60 steps a second.</summary>
    private const int CheckedSteps = 60;

    /// <summary>Characters that no part of a path can have on Windows.</summary>
    private static readonly char[] ForbiddenCharacters = ['<', '>', ':', '"', '|', '?', '*'];

    private IRunningProgram? current;

    /// <summary>What happens to a game after it was made and before it is played.</summary>
    private Action<string>? whenMade;

    /// <summary>Gets an example of a whole path on this computer.</summary>
    public static string ExampleFolder => FindExampleFolder(OperatingSystem.IsWindows());

    public MakingState State { get; private set; }

    public bool IsBusy => State is MakingState.Making or MakingState.Checking;

    /// <summary>Gets the folder of the game that was made last, or null.</summary>
    public string? GameFolder { get; private set; }

    /// <summary>Gets what went wrong in full, for copying, or an empty text.</summary>
    public string Details { get; private set; } = "";

    internal static string FindExampleFolder(bool isWindows)
    {
        return isWindows ? @"C:\Games" : "/Users/you/Games";
    }

    /// <summary>The full path of the game's folder.</summary>
    /// <param name="name">The name of the game.</param>
    /// <param name="parentFolder">The folder in which the game's own folder goes.</param>
    /// <returns>The path, or null when one of the two is missing or cannot be used.</returns>
    public static string? FindGameFolder(string name, string parentFolder)
    {
        if (name.Length == 0 || !IsUsablePath(parentFolder.Trim()) || !IsName(name))
        {
            return null;
        }

        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(parentFolder.Trim(), name)));
    }

    /// <summary>Finds what keeps a game from being made.</summary>
    /// <returns>A sentence that says what to change, or null when the game can be made.</returns>
    public string? FindProblem(string name, string parentFolder)
    {
        if (name.Length == 0)
        {
            return "Give the game a name, such as StarCatch.";
        }

        try
        {
            GameName gameName = new(name);
            if (FindLocationProblem(parentFolder) is string locationProblem)
            {
                return locationProblem;
            }

            string gameFolder = FindGameFolder(name, parentFolder)!;

            if (FindFileOnTheWay(gameFolder) is string file)
            {
                return $"'{file}' is a file and not a folder. Choose another folder.";
            }

            NewGameFolder.ThrowIfUnusable(engineFolder, gameFolder, gameName);
            return null;
        }
        catch (NewGameException exception)
        {
            return exception.Message;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return $"This folder cannot be used. {exception.Message}";
        }
    }

    /// <summary>Finds what keeps a folder from holding a game's folder, whatever the game's name is.</summary>
    /// <returns>A sentence that says what to change, or null when the folder can be used.</returns>
    public string? FindLocationProblem(string parentFolder)
    {
        string parent = parentFolder.Trim();

        if (parent.Length == 0)
        {
            return "Choose the folder in which the game's own folder goes.";
        }

        if (!IsUsablePath(parent))
        {
            return $"Write the whole path, such as {ExampleFolder}. It cannot have the characters < > \" | ? *.";
        }

        try
        {
            string folder = Path.GetFullPath(parent);

            if (NewGameFolder.IsInside(engineFolder, folder))
            {
                return "That is in the engine's folder. Choose a folder somewhere else.";
            }

            return FindFileOnTheWay(folder) is string file ? $"'{file}' is a file and not a folder. Choose another folder." : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return $"This folder cannot be used. {exception.Message}";
        }
    }

    /// <summary>Forgets how the last game went, unless one is being made.</summary>
    public void Forget()
    {
        if (!IsBusy)
        {
            State = MakingState.Idle;
        }
    }

    /// <summary>Starts making the game. Call <see cref="Step"/> in every step until it is no longer busy.</summary>
    /// <param name="name">The name of the game.</param>
    /// <param name="parentFolder">The folder in which the game's own folder goes.</param>
    /// <param name="prepare">
    /// What changes the new game's files, given its folder. It runs before the game is played, so that the check sees what it did.
    /// </param>
    /// <returns>False when something keeps it from being made.</returns>
    public bool Make(string name, string parentFolder, Action<string>? prepare = null)
    {
        if (IsBusy || FindProblem(name, parentFolder) is not null)
        {
            return false;
        }

        GameFolder = FindGameFolder(name, parentFolder);
        Details = "";
        whenMade = prepare;
        State = MakingState.Making;
        string tool = Path.Combine(engineFolder, "tools", "Shvlchck.Cli");
        Run(["run", "--project", tool, "--", "new", name, GameFolder!], engineFolder);
        return true;
    }

    public void Step()
    {
        if (current is null || !current.HasEnded)
        {
            return;
        }

        IRunningProgram ended = current;
        current = null;

        if (ended.ExitCode != 0)
        {
            Details = ended.Output;
            State = State == MakingState.Making ? MakingState.NotMade : MakingState.CheckFailed;
        }
        else if (State == MakingState.Making)
        {
            State = MakingState.Checking;

            if (Prepare())
            {
                Run(["run", "--project", "engine", "--", "run", ".", "--steps", $"{CheckedSteps}"], GameFolder!);
            }
        }
        else
        {
            State = MakingState.Done;
        }
    }

    private bool Prepare()
    {
        try
        {
            whenMade?.Invoke(GameFolder!);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Details = exception.Message;
            State = MakingState.CheckFailed;
            return false;
        }
    }

    private void Run(IReadOnlyList<string> arguments, string workingFolder)
    {
        try
        {
            current = programs.Start(arguments, workingFolder);
        }
        catch (Win32Exception exception)
        {
            Details = $"Could not start dotnet. {exception.Message}";
            State = State == MakingState.Making ? MakingState.NotMade : MakingState.CheckFailed;
        }
    }

    private static bool IsName(string name)
    {
        try
        {
            _ = new GameName(name);
            return true;
        }
        catch (NewGameException)
        {
            return false;
        }
    }

    private static bool IsUsablePath(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return false;
        }

        // The colon after the drive letter is the only one that may be there.
        return path[Path.GetPathRoot(path)!.Length..].IndexOfAny(ForbiddenCharacters) < 0;
    }

    private static string? FindFileOnTheWay(string folder)
    {
        for (DirectoryInfo? part = new(folder); part is not null; part = part.Parent)
        {
            if (File.Exists(part.FullName))
            {
                return part.FullName;
            }
        }

        return null;
    }
}
