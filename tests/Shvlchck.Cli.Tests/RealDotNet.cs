// 261230_code
// 261230_documentation
using System.Diagnostics;

namespace Shvlchck.Cli.Tests;

/// <summary>Runs the real dotnet command in the folder of a game, as a person would.</summary>
internal static class RealDotNet
{
    /// <summary>Checks that a command works and says what is expected.</summary>
    public static async Task AssertWorksAsync(string folder, string expectedOutput, params string[] arguments)
    {
        (int exitCode, string output) = await RunAsync(folder, arguments);

        Assert.True(exitCode == 0, $"dotnet {string.Join(' ', arguments)} ended with {exitCode}:\n{output}");
        Assert.Contains(expectedOutput, output);
    }

    public static async Task<(int ExitCode, string Output)> RunAsync(string folder, params string[] arguments)
    {
        ProcessStartInfo startInfo = new("dotnet", arguments)
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // Without these, helpers of the compiler stay behind and keep files open, so that the folders cannot be deleted.
        startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        startInfo.Environment["UseSharedCompilation"] = "false";
        using Process process = Process.Start(startInfo)!;
        Task<string> errorOutput = process.StandardError.ReadToEndAsync();
        string output = await process.StandardOutput.ReadToEndAsync() + await errorOutput;
        await process.WaitForExitAsync();
        return (process.ExitCode, output);
    }
}
