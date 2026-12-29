// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core.Input;

namespace Shvlchck.Core.Tests.Input;

/// <summary>Typed text, the mouse wheel and chosen files, in scripts and in recordings.</summary>
public sealed class ToolInputTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AScriptTypesEveryLetterAndEachInstructionIsAStep()
    {
        InputRecording recording = Read(
            """
            type "Größe für Zoë # 7 \"ok\" 🙂"   # the rest is a comment
            paste "zwei\nZeilen"
            press key enter
            press key left with shift and control
            press key z with control
            press key z with control and shift
            """);

        Assert.Equal(6, recording.StepCount);
        Assert.Equal(
            [
                Keystroke.ForText("Größe für Zoë # 7 \"ok\" 🙂"),
                Keystroke.ForPaste("zwei\nZeilen"),
                Keystroke.ForKey(EditingKey.Enter),
                Keystroke.ForKey(EditingKey.Left, hasShift: true, hasControl: true),
                Keystroke.ForShortcut('z'),
                Keystroke.ForShortcut('z', hasShift: true),
            ],
            recording.Play().Select(input => Assert.Single(input.Keystrokes)));
    }

    [Fact]
    public void TheWheelCountsForOneStep()
    {
        InputRecording recording = Read("turn wheel up 1\nturn wheel down 2.5\nwait 1 step");

        Assert.Equal(
            [new Vector2(0f, 1f), new Vector2(0f, -2.5f), Vector2.Zero],
            recording.Play().Select(input => input.WheelTurn));
    }

    [Fact]
    public void AScriptPressesAKeyWhileTheGameWaitsForOne()
    {
        InputRecording recording = Read("press control keyJ\nwait 1 step\npress control gamepadSouth");

        Assert.Equal(
            [InputControl.KeyJ, null, InputControl.GamepadSouth],
            recording.Play().Select(input => input.PressedControl).ToArray());

        string path = folder.PathTo("chosen.json");
        recording.Save(path);
        Assert.Equal(
            [InputControl.KeyJ, null, InputControl.GamepadSouth],
            InputRecording.Load(path).Play().Select(input => input.PressedControl).ToArray());
    }

    [Fact]
    public void AMisspelledKeyIsExplained()
    {
        Assert.Contains("keyJ", Assert.Throws<ShvlchckException>(() => Read("press control keJ")).Message);
        Assert.Throws<ShvlchckException>(() => Read("press control"));
    }

    [Fact]
    public void ARecordingWithoutAChosenKeySaysNothingAboutIt()
    {
        string path = folder.PathTo("plain.json");
        Read("press key enter\nwait 1 step").Save(path);

        Assert.DoesNotContain("pressedControl", File.ReadAllText(path));
    }

    [Fact]
    public void AnswersAndClosingArriveInTheNextStepOnly()
    {
        InputRecording recording = Read("answer open-song with my songs/a  b.song\ncancel save-song\nask to close\nwait 2 steps");
        List<(string[] Answers, bool IsClosing)> steps = [.. recording.Play().Select(
            input => (input.FileAnswers.Select(answer => $"{answer.Question}: {answer.Name}").ToArray(), input.WasCloseRequested))];

        Assert.Equal(["open-song: a  b.song", "save-song: "], steps[0].Answers);
        Assert.True(steps[0].IsClosing);
        Assert.Empty(steps[1].Answers);
        Assert.False(steps[1].IsClosing);
    }

    [Theory]
    [InlineData("type hello", "hello is not text in quotes.")]
    [InlineData("type \"\"", "is not text in quotes.")]
    [InlineData("type \"a\" \"b\"", "is not text in quotes.")]
    [InlineData("press key entr", "Did you mean 'enter'?")]
    [InlineData("press key q", "A letter or digit needs 'with control'.")]
    [InlineData("press key left with alt", "'with alt' is not clear.")]
    [InlineData("turn wheel up 0", "'0' is not a number of notches.")]
    [InlineData("turn wheel left 1", "is not an instruction.")]
    [InlineData("cancel open", "A question is answered after the last step")]
    [InlineData("ask to close", "The window is asked to close after the last step")]
    public void MistakesAreExplained(string script, string expected)
    {
        Assert.Contains(expected, Assert.Throws<ShvlchckException>(() => Read(script)).Message);
    }

    [Fact]
    public void ASavedRecordingKeepsEverything()
    {
        string path = folder.PathTo("typed.json");
        InputRecording written = Read(
            """
            type "ä é ß"
            paste "a\tb"
            press key pageUp with shift
            press key 7 with control
            turn wheel down 3
            answer open with song.txt
            cancel save
            ask to close
            wait 2 steps
            """);

        written.Save(path);

        Assert.Equal(Describe(written), Describe(InputRecording.Load(path)));
    }

    [Fact]
    public void TheSizeOfTheSystemsTextsIsRecorded()
    {
        InputState input = new([]);
        InputRecorder recorder = new([], stepsPerSecond: 60, seed: 0);

        foreach (float scale in new[] { 1f, 1.5f, 1.5f, 2f })
        {
            input.Advance([], null, new ScreenSize(640, 480) { DisplayScale = scale });
            recorder.Add(input);
        }

        string path = folder.PathTo("scale.json");
        recorder.Finish().Save(path);

        Assert.Equal([1f, 1.5f, 1.5f, 2f], InputRecording.Load(path).Play().Select(step => step.ScreenSize.DisplayScale));
    }

    /// <summary>Otherwise every recording of a game would change, although nobody typed.</summary>
    [Fact]
    public void ARecordingWithoutTypingSaysNothingAboutIt()
    {
        InputState input = new(["jump"]);
        InputRecorder recorder = new(input.ActionNames, stepsPerSecond: 60, seed: 0);
        input.Advance([1f], new Vector2(1f, 2f), new ScreenSize(640, 480));
        recorder.Add(input);
        string path = folder.PathTo("plain.json");

        recorder.Finish().Save(path);

        string json = File.ReadAllText(path);
        Assert.DoesNotContain("keystrokes", json);
        Assert.DoesNotContain("wheel", json);
        Assert.DoesNotContain("displayScale", json);
        Assert.DoesNotContain("closeRequested", json);
    }

    [Theory]
    [InlineData("""{ "text": "a", "key": "enter" }""")]
    [InlineData("""{ "shift": true }""")]
    [InlineData("""{ "shortcut": "Z" }""")]
    public void AnUnclearKeystrokeInARecordingIsAMistake(string keystroke)
    {
        string path = folder.PathTo("wrong.json");
        File.WriteAllText(path, $$"""
            { "formatVersion": 1, "stepsPerSecond": 60, "stepCount": 1, "actions": [],
              "changes": [ { "step": 0, "keystrokes": [ {{keystroke}} ] } ] }
            """);

        Assert.Throws<ShvlchckException>(() => InputRecording.Load(path));
    }

    [Fact]
    public void AChosenFileIsReadAndWrittenOnDisk()
    {
        string path = folder.PathTo("Lied für Zoë.txt");
        FileAnswer answer = new("save", path, null, ChosenFiles.OnDisk());

        answer.WriteBytes([1, 2, 3]);

        Assert.Equal([1, 2, 3], File.ReadAllBytes(path));
        Assert.Equal([1, 2, 3], answer.ReadBytes());
        Assert.Equal("Lied für Zoë.txt", answer.Name);
    }

    [Fact]
    public void ARecordingNeverChangesARealFile()
    {
        string path = folder.PathTo("song.txt");
        File.WriteAllBytes(path, [7]);
        ChosenFiles files = ChosenFiles.InMemory();
        FileAnswer answer = new("save", path, null, files);

        Assert.Equal([7], answer.ReadBytes());
        answer.WriteBytes([8, 9]);

        Assert.Equal([7], File.ReadAllBytes(path));
        Assert.Equal([8, 9], answer.ReadBytes());
        Assert.Equal([8, 9], files.Written[path]);
    }

    [Fact]
    public void AFileThatCannotBeUsedIsExplained()
    {
        FileAnswer missing = new("open", folder.PathTo("missing.txt"), null, ChosenFiles.OnDisk());
        FileAnswer unreachable = new("save", folder.PathTo("no-folder", "a.txt"), null, ChosenFiles.OnDisk());
        FileAnswer nothing = new("open", null, null, ChosenFiles.OnDisk());

        Assert.Equal("SHV4005", Assert.Throws<ShvlchckException>(missing.ReadBytes).Code);
        Assert.Equal("SHV4005", Assert.Throws<ShvlchckException>(() => new FileAnswer("open", folder.FullPath, null, ChosenFiles.OnDisk()).ReadBytes()).Code);
        Assert.Equal("SHV4005", Assert.Throws<ShvlchckException>(() => unreachable.WriteBytes([1])).Code);
        Assert.Throws<InvalidOperationException>(nothing.ReadBytes);
    }

    private static List<string> Describe(InputRecording recording)
    {
        return [.. recording.Play().Select(input => string.Join(
            "; ",
            string.Join(",", input.Keystrokes),
            input.WheelTurn,
            string.Join(",", input.FileAnswers.Select(answer => $"{answer.Question}={answer.Path}")),
            input.WasCloseRequested))];
    }

    private InputRecording Read(string script)
    {
        return InputScript.Read(script, "test.txt", [], stepsPerSecond: 60, seed: 0, folder.FullPath);
    }
}
