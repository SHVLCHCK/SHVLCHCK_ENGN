// 261229_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The editor lets a gamepad vibrate with the effect that it plays.</summary>
public sealed class VibrationTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor;

    public VibrationTests()
    {
        editor = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1600, 900));
        editor.Play("wait 2 steps");
    }

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void AHitVibratesWhenItPlaysAndNotWhenItIsOnlySkippedOver()
    {
        Open("effects/hits/heavy-hit.json");
        int before = editor.PlayedVibrations.Count;

        // Skipping to the moment that shows the effect best is not playing it.
        editor.Game.EffectPage.Stage.GoToStill();
        Assert.Equal(before, editor.PlayedVibrations.Count);

        editor.Play("wait 200 steps");
        Assert.True(editor.PlayedVibrations.Count > before);
    }

    [Fact]
    public void SomebodyCanSwitchItOff()
    {
        EditorHand hand = new(editor);
        Open("effects/hits/heavy-hit.json");
        hand.Click("Vibration");
        int before = editor.PlayedVibrations.Count;

        editor.Play("wait 400 steps");

        Assert.Equal(before, editor.PlayedVibrations.Count);
    }

    [Fact]
    public void WhatAnEarlierVersionRememberedStaysAndVibrationIsOn()
    {
        using TemporaryFolderOfPlayer folder = new();
        folder.Write(
            "library.json",
            """{"formatVersion": 1, "favorites": ["mine"], "own": [], "gameFolders": [], "isCalm": false, "hasSound": true}""");

        using HeadlessGame<EffectsEditor> earlier = HeadlessGame.Start(
            start => new EffectsEditor(start), playerFiles: folder.Files);

        Assert.Equal(["mine"], earlier.Game.Library.Memory.Favorites);
        Assert.True(earlier.Game.Library.Memory.Vibrates);
    }

    private void Open(string path)
    {
        editor.Game.Open(editor.Game.Library.Find(path)!);
        editor.Play("wait 2 steps");
    }
}
