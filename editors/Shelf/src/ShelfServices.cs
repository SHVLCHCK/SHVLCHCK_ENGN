// 261230_code
// 261230_documentation
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Shvlchck.Editors.Shelf;

/// <summary>A <c>dotnet</c> command that was started.</summary>
internal interface IRunningProgram
{
    /// <summary>Gets whether it ended and all of its output arrived.</summary>
    bool HasEnded { get; }

    /// <summary>Gets the exit code. It is only right when <see cref="HasEnded"/> is true.</summary>
    int ExitCode { get; }

    /// <summary>Gets the last lines that it wrote, normal ones and errors.</summary>
    string Output { get; }
}

/// <summary>Starts <c>dotnet</c> commands.</summary>
internal interface IProgramStarter
{
    /// <exception cref="Win32Exception">The command could not be started.</exception>
    IRunningProgram Start(IReadOnlyList<string> arguments, string workingFolder);
}

/// <summary>What the shelf does outside of its own window.</summary>
/// <param name="Programs">Starts the commands.</param>
/// <param name="Open">Opens a folder or a file with the program that the system uses for it, and says whether that worked.</param>
/// <param name="EngineFolder">The folder with Shvlchck.slnx.</param>
/// <param name="DocumentsFolder">Where a new game goes unless the player chooses another folder.</param>
internal sealed record ShelfServices(IProgramStarter Programs, Func<string, bool> Open, string EngineFolder, string DocumentsFolder)
{
    /// <summary>
    /// Gets whether the page about AI agents offers the engine's intro. It stays off until games can play it, because a box that does
    /// nothing would mislead people.
    /// </summary>
    public bool OffersEngineIntro { get; init; }

    /// <summary>Gets the folder with the pictures of the cartridges and the wood, which is that of the program.</summary>
    public string PicturesFolder { get; init; } = AppContext.BaseDirectory;

    private const string SolutionName = "Shvlchck.slnx";

    public static ShelfServices ForThisComputer()
    {
        return new ShelfServices(
            new DotnetStarter(),
            OpenWithSystem,
            FindEngineFolder(AppContext.BaseDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
    }

    /// <summary>Looks in the starting folder and then in each folder above it.</summary>
    public static string FindEngineFolder(string startingFolder)
    {
        for (DirectoryInfo? folder = new(startingFolder); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionName)))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException(
            $"The shelf needs the engine's source, but there is no {SolutionName} in '{startingFolder}' or above it. Start it with "
                + "start/Windows/Shelf.cmd, or start/MacOS/Shelf.command on a Mac, in the engine's folder.");
    }

    private static bool OpenWithSystem(string path)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or FileNotFoundException)
        {
            return false;
        }
    }
}

/// <summary>Starts real <c>dotnet</c> commands without a console window.</summary>
internal sealed class DotnetStarter : IProgramStarter
{
    public IRunningProgram Start(IReadOnlyList<string> arguments, string workingFolder)
    {
        ProcessStartInfo startInfo = new("dotnet", arguments)
        {
            WorkingDirectory = workingFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        // Build servers that stay running would keep the pipes open, so the command would never seem to end.
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        startInfo.Environment["UseSharedCompilation"] = "false";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";
        return new RunningProgram(startInfo);
    }

    private sealed class RunningProgram : IRunningProgram
    {
        /// <summary>Enough to see what went wrong, without keeping everything a long run writes.</summary>
        private const int MostLines = 300;

        private readonly Queue<string> lines = new();
        private readonly Process process;
        private readonly Task ended;

        public RunningProgram(ProcessStartInfo startInfo)
        {
            process = new Process { StartInfo = startInfo };
            process.OutputDataReceived += (_, data) => Keep(data.Data);
            process.ErrorDataReceived += (_, data) => Keep(data.Data);
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            ended = process.WaitForExitAsync();
        }

        public bool HasEnded => ended.IsCompleted;

        public int ExitCode => process.ExitCode;

        public string Output
        {
            get
            {
                lock (lines)
                {
                    return string.Join('\n', lines);
                }
            }
        }

        private void Keep(string? line)
        {
            if (line is null)
            {
                return;
            }

            lock (lines)
            {
                lines.Enqueue(line);

                if (lines.Count > MostLines)
                {
                    lines.Dequeue();
                }
            }
        }
    }
}
