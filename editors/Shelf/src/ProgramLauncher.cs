// 261228_code
// 261228_documentation
using System.ComponentModel;

namespace Shvlchck.Editors.Shelf;

/// <summary>Where a program that the shelf starts is.</summary>
internal enum LaunchState
{
    Stopped,
    Building,
    Running,
    Failed,
}

/// <summary>Builds a program from its source and then starts it, without ever starting it a second time.</summary>
/// <param name="programs">Starts the commands.</param>
/// <param name="projectPath">The folder of the program's project.</param>
/// <param name="workingFolder">The folder in which the commands run.</param>
internal sealed class ProgramLauncher(IProgramStarter programs, string projectPath, string workingFolder)
{
    private IRunningProgram? current;

    public LaunchState State { get; private set; }

    /// <summary>Gets what went wrong in full, for copying, or an empty text.</summary>
    public string Details { get; private set; } = "";

    /// <returns>False when it is being built or runs already.</returns>
    public bool Start()
    {
        if (State is LaunchState.Building or LaunchState.Running)
        {
            return false;
        }

        Details = "";
        State = LaunchState.Building;
        Run(["build", projectPath]);
        return true;
    }

    /// <summary>Looks whether the command ended. Call it in every step.</summary>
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
            State = LaunchState.Failed;
        }
        else if (State == LaunchState.Building)
        {
            State = LaunchState.Running;
            Run(["run", "--no-build", "--project", projectPath]);
        }
        else
        {
            State = LaunchState.Stopped;
        }
    }

    private void Run(IReadOnlyList<string> arguments)
    {
        try
        {
            current = programs.Start(arguments, workingFolder);
        }
        catch (Win32Exception exception)
        {
            Details = $"Could not start dotnet. {exception.Message}";
            State = LaunchState.Failed;
        }
    }
}
