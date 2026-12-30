// 261228_code
// 261228_documentation
using Shvlchck.Editors.Shelf;

namespace Shvlchck.Shelf.Tests;

public sealed class ProgramLauncherTests
{
    private readonly FakePrograms programs = new();
    private readonly ProgramLauncher launcher;

    public ProgramLauncherTests()
    {
        launcher = new ProgramLauncher(programs, "editors/SFXEDTR/src", "engine");
    }

    [Fact]
    public void TheProgramIsBuiltAndThenStarted()
    {
        Assert.True(launcher.Start());
        Assert.Equal(LaunchState.Building, launcher.State);
        Assert.Equal(["build", "editors/SFXEDTR/src"], programs.Last.Arguments);

        programs.Last.End();
        launcher.Step();

        Assert.Equal(LaunchState.Running, launcher.State);
        Assert.Equal(["run", "--no-build", "--project", "editors/SFXEDTR/src"], programs.Last.Arguments);

        programs.Last.End();
        launcher.Step();

        Assert.Equal(LaunchState.Stopped, launcher.State);
    }

    [Fact]
    public void ASecondClickDoesNotStartItTwice()
    {
        launcher.Start();
        Assert.False(launcher.Start());

        programs.Last.End();
        launcher.Step();

        Assert.False(launcher.Start());
        Assert.Equal(2, programs.Started.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnErrorKeepsTheDetailsAndItCanBeTriedAgain(bool isBuilt)
    {
        launcher.Start();

        if (isBuilt)
        {
            programs.Last.End();
            launcher.Step();
        }

        programs.Last.End(1, "error CS1002: ; expected");
        launcher.Step();

        Assert.Equal(LaunchState.Failed, launcher.State);
        Assert.Contains("CS1002", launcher.Details);
        Assert.True(launcher.Start());
        Assert.Equal("", launcher.Details);
    }
}
