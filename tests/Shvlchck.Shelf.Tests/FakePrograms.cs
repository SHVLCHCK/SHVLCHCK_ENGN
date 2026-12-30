// 261228_code
// 261228_documentation
using Shvlchck.Editors.Shelf;

namespace Shvlchck.Shelf.Tests;

/// <summary>A command that ends when a test says so.</summary>
internal sealed class FakeProgram : IRunningProgram
{
    public required IReadOnlyList<string> Arguments { get; init; }

    public required string WorkingFolder { get; init; }

    public bool HasEnded { get; private set; }

    public int ExitCode { get; private set; }

    public string Output { get; private set; } = "";

    public void End(int exitCode = 0, string output = "")
    {
        ExitCode = exitCode;
        Output = output;
        HasEnded = true;
    }
}

/// <summary>Remembers the commands instead of starting them.</summary>
internal sealed class FakePrograms : IProgramStarter
{
    public List<FakeProgram> Started { get; } = [];

    public FakeProgram Last => Started[^1];

    public IRunningProgram Start(IReadOnlyList<string> arguments, string workingFolder)
    {
        FakeProgram program = new() { Arguments = arguments, WorkingFolder = workingFolder };
        Started.Add(program);
        return program;
    }
}
