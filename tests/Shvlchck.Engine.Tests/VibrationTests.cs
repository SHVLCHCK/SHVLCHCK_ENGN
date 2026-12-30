// 261228_code
// 261228_documentation
using System.Text.Json.Nodes;
using Shvlchck.Core;

namespace Shvlchck.Engine.Tests;

/// <summary>How what a game asks for reaches the motors, or a list when there are none. No real gamepad is involved.</summary>
[Collection(Platform.Tests.SdlTestControl.CollectionName)]
public sealed class VibrationTests : IDisposable
{
    private const float StepSeconds = 1f / 30f;

    private readonly TestGameData files = new();
    private readonly GamepadVibration vibration = new();
    private readonly List<(float Slow, float Quick)> sent = [];

    public void Dispose()
    {
        files.Dispose();
    }

    [Fact]
    public void TheMotorsAreToldInEveryStepAndOnceWhenItEnds()
    {
        VibrationSender sender = CreateSender();
        vibration.Vibrate(0.5f, 1f, 2f * StepSeconds);

        for (int step = 0; step < 5; step++)
        {
            sender.Step(StepSeconds, hasFocus: true);
        }

        Assert.Equal([(0.5f, 1f), (0.5f, 1f), (0f, 0f)], sent);
    }

    [Fact]
    public void WithoutTheFocusEverythingEnds()
    {
        VibrationSender sender = CreateSender();
        vibration.Vibrate(1f, 1f, 10f);
        sender.Step(StepSeconds, hasFocus: true);
        sender.Step(StepSeconds, hasFocus: false);
        sender.Step(StepSeconds, hasFocus: true);

        Assert.Equal([(1f, 1f), (0f, 0f)], sent);
        Assert.False(vibration.IsVibrating);
    }

    [Fact]
    public void StoppingEndsItAtOnce()
    {
        VibrationSender sender = CreateSender();
        vibration.Vibrate(1f, 1f, 10f);
        sender.Step(StepSeconds, hasFocus: true);

        sender.Stop();
        sender.Stop();

        Assert.Equal([(1f, 1f), (0f, 0f)], sent);
    }

    /// <summary>This is how a recording is played in a window.</summary>
    [Fact]
    public void WithoutMotorsItIsOnlyCounted()
    {
        VibrationSender sender = new(vibration, motors: null);
        vibration.Vibrate(1f, 1f, StepSeconds);

        sender.Step(StepSeconds, hasFocus: true);
        sender.Stop();

        Assert.False(vibration.IsVibrating);
    }

    [Fact]
    public void ARunWithoutAWindowListsWhatWasAskedFor()
    {
        using HeadlessGame<BuzzingGame> game = HeadlessGame.Start(_ => new BuzzingGame(), data: files.Data);

        game.Play("press jump\nwait 3 steps\npress duck");

        Assert.Equal(
            [new PlayedVibration(1, 0.5f, 0.25f, 1f) { StoppedStep = 6 }],
            game.PlayedVibrations);
    }

    [Fact]
    public void WhatHasEndedAlreadyIsNotStopped()
    {
        using HeadlessGame<BuzzingGame> game = HeadlessGame.Start(_ => new BuzzingGame(), data: files.Data);

        game.Play("press jump\nwait 40 steps\npress duck");

        Assert.Null(Assert.Single(game.PlayedVibrations).StoppedStep);
    }

    [Fact]
    public void TheStateFileHasTheVibrationsOnlyWhenThereAreSome()
    {
        string quiet = Run("wait 2 steps", out string quietOutput);
        Assert.DoesNotContain("vibration", quiet);
        Assert.DoesNotContain("Vibration", quietOutput);

        string report = Run("press jump\nwait 1 step", out string output);
        Assert.Contains("Vibrations asked for: 1.", output);
        JsonNode vibration = Assert.Single(JsonNode.Parse(report)!["vibrations"]!.AsArray())!;
        Assert.Equal((1, 0.5f, 0.25f, 1f), ((int)vibration["step"]!, (float)vibration["slow"]!, (float)vibration["quick"]!, (float)vibration["seconds"]!));
    }

    private string Run(string script, out string output)
    {
        string input = files.WriteFile("input.txt", script);
        string folder = files.Folder.PathTo("results");
        StringWriter written = new();
        HeadlessArguments arguments = HeadlessArguments.ParseOptions(["--input", input, "--output", folder]);

        Assert.Equal(0, new HeadlessRun(arguments, files.Data, written, new StringWriter()).Run(_ => new BuzzingGame()));

        output = written.ToString();
        return File.ReadAllText(Path.Combine(folder, "state.json"));
    }

    private VibrationSender CreateSender()
    {
        return new VibrationSender(vibration, (slow, quick) => sent.Add((slow, quick)));
    }

    /// <summary>"jump" asks for a vibration of one second, and "duck" stops it.</summary>
    private sealed class BuzzingGame : Game
    {
        private GamepadVibration? buzzer;

        protected internal override void Load(GameDevices devices)
        {
            buzzer = devices.Vibration;
        }

        protected internal override void Update(StepTime time, InputState input)
        {
            if (input.WasPressed("jump"))
            {
                buzzer!.Vibrate(0.5f, 0.25f, 1f);
            }

            if (input.WasPressed("duck"))
            {
                buzzer!.Stop();
            }
        }

        protected internal override void Draw(Graphics.Frame frame)
        {
        }
    }
}
